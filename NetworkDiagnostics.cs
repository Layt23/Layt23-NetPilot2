using System.Diagnostics;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace NetPilot;

internal sealed class NetworkDiagnostics : IDisposable
{
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 2500 };
    private readonly HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim gate = new(3, 3);
    private readonly string logPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NetPilot", "diagnostics.log");
    private bool firstScan = true;
    private int checkedHosts;
    private bool limitNoticeWritten;

    internal event Action<string>? Message;
    internal string LogPath => logPath;

    internal NetworkDiagnostics()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
        timer.Tick += async (_, _) => await ScanDnsCacheAsync();
    }

    internal void StopMonitoring() => timer.Stop();

    internal void Start()
    {
        Write("=== Мониторинг DNS запущен. Новые домены из системного DNS-кэша будут проверяться автоматически. ===");
        timer.Start();
        _ = ScanDnsCacheAsync();
    }

    internal async Task CheckAddressAsync(string address)
    {
        string host;
        if (!Uri.TryCreate(address.Contains("://", StringComparison.Ordinal) ? address : "https://" + address,
                UriKind.Absolute, out var uri) || string.IsNullOrWhiteSpace(uri.Host))
        {
            Write($"[ВВОД] Некорректный адрес: {address}");
            return;
        }
        host = uri.IdnHost;
        await CheckHostAsync(host, uri.Scheme, uri.Port);
    }

    private async Task ScanDnsCacheAsync()
    {
        try
        {
            using var p = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = Path.Combine(Environment.SystemDirectory, "ipconfig.exe"),
                    Arguments = "/displaydns",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };
            p.Start();
            string output = await p.StandardOutput.ReadToEndAsync();
            if (!await WaitForExitAsync(p, 3500)) { p.Kill(true); return; }

            var hosts = Regex.Matches(output, @"(?im)^\s*(?:Record Name|Имя записи)\s*[:.]\s*(?<host>[^\r\n]+)")
                .Select(m => m.Groups["host"].Value.Trim().TrimEnd('.'))
                .Where(IsPublicHostname)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (firstScan)
            {
                firstScan = false;
                foreach (string cachedHost in hosts) seen.Add(cachedHost);
                Write($"[МОНИТОРИНГ] DNS-кэш прочитан: {hosts.Length} старых записей учтены. Дальше проверяются новые домены, появляющиеся при открытии сайтов.");
            }

            foreach (string host in hosts)
            {
                if (!seen.Add(host)) continue;
                if (Interlocked.Increment(ref checkedHosts) > 1000)
                {
                    if (!limitNoticeWritten)
                    {
                        limitNoticeWritten = true;
                        Write("[МОНИТОРИНГ] Достигнут лимит 1000 автоматических проверок за запуск. Ручная проверка URL остаётся доступна.");
                    }
                    continue;
                }
                _ = CheckHostAsync(host, "https", 443);
            }
        }
        catch (Exception ex) { Write("[МОНИТОРИНГ] Не удалось прочитать DNS-кэш: " + ex.Message); }
    }

    private static bool IsPublicHostname(string host)
    {
        if (host.Length < 4 || host.Length > 253 || !host.Contains('.') ||
            IPAddress.TryParse(host, out _) ||
            host.EndsWith(".local", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".arpa", StringComparison.OrdinalIgnoreCase) ||
            host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) return false;
        return Regex.IsMatch(host, @"^(?=.{1,253}$)(?:[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?\.)+[a-zA-Z]{2,63}$");
    }

    private async Task CheckHostAsync(string host, string scheme, int port)
    {
        await gate.WaitAsync();
        try
        {
            var total = Stopwatch.StartNew();
            Write($"[ПРОВЕРКА] {host}:{port} — проверяю DNS → TCP → TLS → HTTP.");
            IPAddress[] addresses;
            try
            {
                addresses = await Dns.GetHostAddressesAsync(host).WaitAsync(TimeSpan.FromSeconds(6));
                if (addresses.Length == 0) throw new SocketException((int)SocketError.HostNotFound);
                Write($"[DNS OK] {host}: {string.Join(", ", addresses.Take(4).Select(a => a.ToString()))}");
            }
            catch (Exception ex)
            {
                Write($"[ОШИБКА DNS] {host}: {Describe(ex)}. Возможные причины: DNS-фильтрация, недоступный DNS-сервер или неверное имя.");
                return;
            }

            using var tcp = new TcpClient();
            try
            {
                Exception? lastError = null;
                bool connected = false;
                foreach (var address in addresses)
                {
                    try
                    {
                        await tcp.ConnectAsync(address, port).WaitAsync(TimeSpan.FromSeconds(7));
                        connected = true;
                        break;
                    }
                    catch (Exception ex) { lastError = ex; }
                }
                if (!connected) throw lastError ?? new SocketException((int)SocketError.HostUnreachable);
                Write($"[TCP OK] {host}:{port} — соединение установлено.");
            }
            catch (Exception ex)
            {
                Write($"[ОШИБКА TCP] {host}:{port}: {Describe(ex)}. DNS работает, но TCP-соединение блокируется/сбрасывается либо сервер недоступен.");
                return;
            }

            if (scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    using var ssl = new SslStream(tcp.GetStream(), false);
                    await ssl.AuthenticateAsClientAsync(host).WaitAsync(TimeSpan.FromSeconds(8));
                    Write($"[TLS OK] {host}: сертификат и TLS handshake прошли ({ssl.SslProtocol}).");
                }
                catch (Exception ex)
                {
                    Write($"[ОШИБКА TLS] {host}: {Describe(ex)}. TCP доступен, сбой происходит на TLS/SNI/сертификате или при DPI-фильтрации.");
                    return;
                }
            }

            try
            {
                using var handler = new HttpClientHandler { AllowAutoRedirect = true };
                using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(8) };
                using var request = new HttpRequestMessage(HttpMethod.Get, new UriBuilder(scheme, host, port).Uri);
                request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(0, 0);
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                Write($"[HTTP {(int)response.StatusCode}] {host}: {response.StatusCode}; итоговый URL: {response.RequestMessage?.RequestUri?.Host ?? host}.");
            }
            catch (Exception ex)
            {
                Write($"[ОШИБКА HTTP] {host}: {Describe(ex)}. DNS/TCP/TLS проверены отдельно; сбой на HTTP/редиректе/ответе сервера.");
            }
            finally { Write($"[ИТОГ] {host}: проверка завершена за {total.ElapsedMilliseconds} мс."); }
        }
        finally { gate.Release(); }
    }

    private static string Describe(Exception ex)
    {
        while (ex is AggregateException aggregate && aggregate.InnerExceptions.Count == 1) ex = aggregate.InnerExceptions[0];
        return $"{ex.GetType().Name}: {ex.Message}";
    }

    private static async Task<bool> WaitForExitAsync(Process process, int milliseconds)
    {
        try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromMilliseconds(milliseconds)); return true; }
        catch (TimeoutException) { return false; }
    }

    private void Write(string line)
    {
        string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {line}";
        try { File.AppendAllText(logPath, entry + Environment.NewLine); } catch { }
        Message?.Invoke(entry);
    }

    public void Dispose()
    {
        timer.Stop();
        timer.Dispose();
        gate.Dispose();
    }
}
