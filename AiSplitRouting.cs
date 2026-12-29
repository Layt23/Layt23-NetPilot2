using Microsoft.Win32;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace NetPilot;

internal sealed class AiSplitRouting
{
    private const string InternetSettingsKey = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
    private const int InternetOptionSettingsChanged = 39;
    private const int InternetOptionRefresh = 37;
    private readonly string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NetPilot");
    private HttpListener? pacServer;
    private CancellationTokenSource? serverStop;
    private Task? serverTask;
    private string? pacUrl;
    private string PacPath => Path.Combine(root, "ai-split.pac");
    private string BackupPath => Path.Combine(root, "proxy-backup.json");

    [DllImport("wininet.dll", SetLastError = true)]
    private static extern bool InternetSetOption(IntPtr hInternet, int option, IntPtr buffer, int bufferLength);

    public AiSplitRouting() => RecoverExistingRoute();

    public bool IsActive
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(InternetSettingsKey, false);
            string? configured = key?.GetValue("AutoConfigURL") as string;
            return pacServer?.IsListening == true && string.Equals(configured, pacUrl, StringComparison.OrdinalIgnoreCase);
        }
    }

    public async Task EnableAsync(int proxyPort)
    {
        if (IsActive) return;
        if (proxyPort is < 1 or > 65535) throw new ArgumentOutOfRangeException(nameof(proxyPort));
        Directory.CreateDirectory(root);
        await VerifySocks5Async(proxyPort);

        using var key = Registry.CurrentUser.CreateSubKey(InternetSettingsKey, true)
            ?? throw new InvalidOperationException("Не удалось открыть настройки системного прокси Windows.");

        var backup = new ProxySettingsBackup
        {
            AutoConfigUrl = key.GetValue("AutoConfigURL") as string,
            AutoDetect = ReadDword(key, "AutoDetect"),
            ProxyEnable = ReadDword(key, "ProxyEnable"),
            ProxyServer = key.GetValue("ProxyServer") as string,
            ProxyOverride = key.GetValue("ProxyOverride") as string
        };
        File.WriteAllText(BackupPath, JsonSerializer.Serialize(backup));
        File.WriteAllText(PacPath, BuildPac(proxyPort), new UTF8Encoding(false));

        try
        {
            int localPort = GetFreeTcpPort();
            StartPacServer(localPort);
            pacUrl = $"http://127.0.0.1:{localPort}/ai.pac";
            key.SetValue("AutoConfigURL", pacUrl, RegistryValueKind.String);
            key.SetValue("AutoDetect", 0, RegistryValueKind.DWord);
            key.SetValue("ProxyEnable", 0, RegistryValueKind.DWord);
            RefreshProxySettings();
        }
        catch
        {
            StopPacServer();
            RestoreBackup(key, backup);
            RefreshProxySettings();
            throw;
        }
    }

    public void Disable()
    {
        if (!File.Exists(BackupPath))
        {
            if (IsActive)
                throw new InvalidOperationException("PAC NetPilot активен, но резервная копия старых настроек прокси не найдена. Настройки не изменены.");
            StopPacServer();
            return;
        }

        using var key = Registry.CurrentUser.CreateSubKey(InternetSettingsKey, true)
            ?? throw new InvalidOperationException("Не удалось открыть настройки системного прокси Windows.");

        if (!string.Equals(key.GetValue("AutoConfigURL") as string, pacUrl, StringComparison.OrdinalIgnoreCase))
        {
            StopPacServer();
            return; // Another application changed the proxy settings; never overwrite it.
        }

        var backup = JsonSerializer.Deserialize<ProxySettingsBackup>(File.ReadAllText(BackupPath))
            ?? throw new InvalidDataException("Резервная копия системного прокси повреждена.");
        RestoreBackup(key, backup);
        RefreshProxySettings();
        StopPacServer();
        File.Delete(BackupPath);
        if (File.Exists(PacPath)) File.Delete(PacPath);
    }

    private void RecoverExistingRoute()
    {
        try
        {
            if (!File.Exists(BackupPath) || !File.Exists(PacPath)) return;
            using var key = Registry.CurrentUser.OpenSubKey(InternetSettingsKey, false);
            string? configured = key?.GetValue("AutoConfigURL") as string;
            if (configured is null) return;
            var uri = new Uri(configured);
            if (uri.Scheme != Uri.UriSchemeHttp || !IPAddress.TryParse(uri.Host, out IPAddress? ip) ||
                !IPAddress.IsLoopback(ip) || uri.AbsolutePath != "/ai.pac") return;

            pacUrl = configured;
            StartPacServer(uri.Port);
            // The previous NetPilot process crashed or was closed forcibly. Re-host the PAC file
            // so the user's selected split route continues to work rather than leaving a dead URL.
        }
        catch
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(InternetSettingsKey, true);
                if (key is not null)
                {
                    var backup = JsonSerializer.Deserialize<ProxySettingsBackup>(File.ReadAllText(BackupPath));
                    if (backup is not null)
                    {
                        RestoreBackup(key, backup);
                        RefreshProxySettings();
                    }
                }
                File.Delete(BackupPath);
                if (File.Exists(PacPath)) File.Delete(PacPath);
            }
            catch { /* Leave the backup file in place for manual recovery if Windows rejects restoration. */ }
            StopPacServer();
        }
    }

    private void StartPacServer(int port)
    {
        var server = new HttpListener();
        server.Prefixes.Add($"http://127.0.0.1:{port}/");
        server.Start();
        pacServer = server;
        serverStop = new CancellationTokenSource();
        var token = serverStop.Token;
        serverTask = Task.Run(async () =>
        {
            while (!token.IsCancellationRequested && server.IsListening)
            {
                HttpListenerContext context;
                try { context = await server.GetContextAsync(); }
                catch (HttpListenerException) { break; }
                catch (ObjectDisposedException) { break; }

                try
                {
                    if (context.Request.HttpMethod == "GET" && context.Request.Url?.AbsolutePath == "/ai.pac")
                    {
                        byte[] bytes = await File.ReadAllBytesAsync(PacPath, token);
                        context.Response.StatusCode = 200;
                        context.Response.ContentType = "application/x-ns-proxy-autoconfig";
                        context.Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
                        context.Response.ContentLength64 = bytes.Length;
                        await context.Response.OutputStream.WriteAsync(bytes, token);
                    }
                    else context.Response.StatusCode = 404;
                }
                catch { context.Response.StatusCode = 500; }
                finally { try { context.Response.Close(); } catch { } }
            }
        }, token);
    }

    private void StopPacServer()
    {
        try { serverStop?.Cancel(); } catch { }
        try { pacServer?.Stop(); } catch { }
        try { pacServer?.Close(); } catch { }
        try { serverTask?.Wait(500); } catch { }
        serverStop?.Dispose();
        serverStop = null;
        pacServer = null;
        serverTask = null;
        pacUrl = null;
    }

    private static int GetFreeTcpPort()
    {
        using var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        return ((IPEndPoint)socket.LocalEndpoint).Port;
    }

    private static int? ReadDword(RegistryKey key, string name)
    {
        object? value = key.GetValue(name);
        return value is null ? null : Convert.ToInt32(value);
    }

    private static void RestoreBackup(RegistryKey key, ProxySettingsBackup backup)
    {
        RestoreString(key, "AutoConfigURL", backup.AutoConfigUrl);
        RestoreDword(key, "AutoDetect", backup.AutoDetect);
        RestoreDword(key, "ProxyEnable", backup.ProxyEnable);
        RestoreString(key, "ProxyServer", backup.ProxyServer);
        RestoreString(key, "ProxyOverride", backup.ProxyOverride);
    }

    private static void RestoreString(RegistryKey key, string name, string? value)
    {
        if (value is null) key.DeleteValue(name, false);
        else key.SetValue(name, value, RegistryValueKind.String);
    }

    private static void RestoreDword(RegistryKey key, string name, int? value)
    {
        if (value is null) key.DeleteValue(name, false);
        else key.SetValue(name, value.Value, RegistryValueKind.DWord);
    }

    private static void RefreshProxySettings()
    {
        InternetSetOption(IntPtr.Zero, InternetOptionSettingsChanged, IntPtr.Zero, 0);
        InternetSetOption(IntPtr.Zero, InternetOptionRefresh, IntPtr.Zero, 0);
    }

    private static string BuildPac(int port) => $$"""
function FindProxyForURL(url, host) {
    host = host.toLowerCase();
    var routedDomains = [
        "chatgpt.com",
        "openai.com",
        "oaistatic.com",
        "oaiusercontent.com",
        "oaistatsig.com",
        "openaimerge.com",
        "workos.com",
        "workoscdn.com",
        "workos.imgix.net",
        "challenges.cloudflare.com",
        "claude.ai",
        "claude.com",
        "anthropic.com",
        "claudeusercontent.com",
        "claudemcpcontent.com"
    ];
    for (var i = 0; i < routedDomains.length; i++) {
        var domain = routedDomains[i];
        if (host === domain || dnsDomainIs(host, "." + domain)) {
            // No DIRECT fallback: AI traffic must not silently bypass the selected proxy.
            return "SOCKS5 127.0.0.1:{{port}}";
        }
    }
    return "DIRECT";
}
""";

    private static async Task VerifySocks5Async(int port)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(4));
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync("127.0.0.1", port, timeout.Token);
            await using NetworkStream stream = client.GetStream();
            await stream.WriteAsync(new byte[] { 0x05, 0x01, 0x00 }, timeout.Token);
            byte[] greeting = new byte[2];
            await stream.ReadExactlyAsync(greeting, timeout.Token);
            if (greeting[0] != 0x05 || greeting[1] != 0x00)
                throw new InvalidOperationException("Локальный порт отвечает, но это не SOCKS5 без авторизации. В WARP выберите SOCKS5.");

            byte[] host = Encoding.ASCII.GetBytes("chatgpt.com");
            byte[] request = new byte[7 + host.Length];
            request[0] = 0x05; request[1] = 0x01; request[2] = 0x00; request[3] = 0x03;
            request[4] = (byte)host.Length;
            Buffer.BlockCopy(host, 0, request, 5, host.Length);
            request[^2] = 0x01; request[^1] = 0xBB;
            await stream.WriteAsync(request, timeout.Token);
            byte[] response = new byte[4];
            await stream.ReadExactlyAsync(response, timeout.Token);
            if (response[0] != 0x05 || response[1] != 0x00)
                throw new InvalidOperationException($"SOCKS5 не смог открыть соединение к chatgpt.com:443 (код {response[1]}). Проверьте подключение WARP.");
        }
        catch (OperationCanceledException)
        {
            throw new InvalidOperationException("Прокси WARP не ответил за 4 секунды. Включите WARP via Local Proxy и проверьте SOCKS5-порт.");
        }
        catch (SocketException)
        {
            throw new InvalidOperationException($"Не удалось подключиться к 127.0.0.1:{port}. Сначала включите Cloudflare WARP → Preferences → Advanced → Configure Proxy → SOCKS5.");
        }
    }

    private sealed class ProxySettingsBackup
    {
        public string? AutoConfigUrl { get; set; }
        public int? AutoDetect { get; set; }
        public int? ProxyEnable { get; set; }
        public string? ProxyServer { get; set; }
        public string? ProxyOverride { get; set; }
    }
}
