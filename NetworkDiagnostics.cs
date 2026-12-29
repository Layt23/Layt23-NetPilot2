using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Net.Sockets;
using System.Text.Json;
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
        if (!Uri.TryCreate(address.Contains("://", StringComparison.Ordinal) ? address : "https://" + address,
                UriKind.Absolute, out var uri) || string.IsNullOrWhiteSpace(uri.Host))
        {
            Write($"[ВВОД] Некорректный адрес: {address}");
            return;
        }
        await CheckHostAsync(uri.IdnHost, uri.Scheme, uri.Port);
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
                Write($"[МОНИТОРИНГ] DNS-кэш прочитан: {hosts.Length} доменов. Проверяю текущие записи, затем — новые домены, появляющиеся при открытии сайтов.");
                if (hosts.Length == 0)
                    Write("[МОНИТОРИНГ] Кэш Windows пока пуст. Это нормально до открытия сайтов; используйте ручную проверку URL или откройте нужный сайт.");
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
        catch (Exception ex) { Write("[МОНИТОРИНГ] Не удалось прочитать DNS-кэш: " + Describe(ex)); }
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
            Write($"[ПРОВЕРКА] {host}:{port} — проверяю системный DNS, независимый DoH, TCP, TLS и HTTP.");

            IPAddress[] systemAddresses;
            try
            {
                systemAddresses = await Dns.GetHostAddressesAsync(host).WaitAsync(TimeSpan.FromSeconds(6));
                if (systemAddresses.Length == 0) throw new SocketException((int)SocketError.HostNotFound);
                Write($"[DNS SYSTEM OK] {host}: {FormatAddresses(systemAddresses)}");
            }
            catch (Exception ex)
            {
                Write($"[ОШИБКА DNS SYSTEM] {host}: {Describe(ex)}. Системный резолвер не вернул адрес.");
                return;
            }

            var independent = await ResolveWithDohAsync(host);
            if (independent.Count > 0)
            {
                foreach (var resolver in independent)
                    Write($"[DNS DoH {resolver.Key}] {host}: {FormatAddresses(resolver.Value)}");

                var systemSet = systemAddresses.ToHashSet();
                bool overlaps = independent.Values.Any(list => list.Any(systemSet.Contains));
                if (!overlaps)
                {
                    Write($"[DNS MISMATCH] {host}: системный DNS вернул адреса, не совпадающие с ответами независимых DoH-резолверов. Это признак различающихся DNS-ответов, но само по себе ещё не доказывает подмену: возможны CDN, геораспределение или DNS-фильтрация.");
                    Write("[DNS ADVICE] Сравните ответы при включённом и выключенном NetPilot/VPN. Не добавляйте IP вручную и не считайте один адрес доказательством блокировки.");
                }
                else
                    Write($"[DNS CONSISTENT] {host}: системный ответ пересекается хотя бы с одним независимым DoH-ответом.");
            }
            else
            {
                Write($"[DNS DoH UNAVAILABLE] {host}: независимую проверку получить не удалось. Причина может быть в блокировке DoH, фильтрации или недоступности резолверов; вывод о подмене DNS не делается.");
            }

            bool tcpConnected = false;
            IPAddress? connectedAddress = null;
            var tcpErrors = new List<string>();
            foreach (var address in systemAddresses)
            {
                using var tcp = new TcpClient(address.AddressFamily);
                try
                {
                    await tcp.ConnectAsync(address, port).WaitAsync(TimeSpan.FromSeconds(5));
                    tcpConnected = true;
                    connectedAddress = address;
                    Write($"[TCP OK] {host}:{port} — соединение установлено с {address}.");
                    break;
                }
                catch (Exception ex)
                {
                    tcpErrors.Add($"{address}: {Describe(ex)}");
                    Write($"[TCP FAIL] {host}:{port} через {address}: {Describe(ex)}");
                }
            }

            if (!tcpConnected)
            {
                Write($"[ОШИБКА TCP] {host}:{port}: не удалось подключиться ни к одному системному DNS-адресу. Проверенные адреса: {FormatAddresses(systemAddresses)}. Ошибки: {string.Join(" | ", tcpErrors)}");
                Write("[TCP ADVICE] DNS уже разрешил имя, но TCP/порт недоступен. Возможны DPI/фаервол/маршрут/недоступность узла. Сравните результат с обходом включённым и выключенным.");
                return;
            }

            if (scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    using var socket = new TcpClient(connectedAddress!.AddressFamily);
                    await socket.ConnectAsync(connectedAddress, port).WaitAsync(TimeSpan.FromSeconds(5));
                    using var ssl = new SslStream(socket.GetStream(), false);
                    await ssl.AuthenticateAsClientAsync(host).WaitAsync(TimeSpan.FromSeconds(8));
                    Write($"[TLS OK] {host}: TLS handshake прошёл ({ssl.SslProtocol}).");
                }
                catch (Exception ex)
                {
                    Write($"[ОШИБКА TLS] {host}: {Describe(ex)}. TCP доступен, но TLS handshake не завершился. Возможны проблемы SNI, сертификата, DPI или TLS-посредника.");
                    return;
                }
            }

            try
            {
                using var handler = new HttpClientHandler { AllowAutoRedirect = true };
                using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };
                using var request = new HttpRequestMessage(HttpMethod.Get, new UriBuilder(scheme, host, port).Uri);
                request.Headers.Range = new RangeHeaderValue(0, 0);
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                Write($"[HTTP {(int)response.StatusCode}] {host}: {response.StatusCode}; итоговый URL: {response.RequestMessage?.RequestUri?.Host ?? host}.");
            }
            catch (Exception ex)
            {
                Write($"[ОШИБКА HTTP] {host}: {Describe(ex)}. TCP/TLS проверены отдельно; сбой на HTTP/редиректе/ответе сервера.");
            }
            finally { Write($"[ИТОГ] {host}: проверка завершена за {total.ElapsedMilliseconds} мс."); }
        }
        finally { gate.Release(); }
    }

    private static async Task<Dictionary<string, List<IPAddress>>> ResolveWithDohAsync(string host)
    {
        var results = new Dictionary<string, List<IPAddress>>(StringComparer.OrdinalIgnoreCase);
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        await Query("Cloudflare", $"https://cloudflare-dns.com/dns-query?name={Uri.EscapeDataString(host)}&type=A");
        await Query("Google", $"https://dns.google/resolve?name={Uri.EscapeDataString(host)}&type=A");
        return results;

        async Task Query(string name, string url)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                if (name == "Cloudflare") request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/dns-json"));
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                response.EnsureSuccessStatusCode();
                using var stream = await response.Content.ReadAsStreamAsync();
                using var json = await JsonDocument.ParseAsync(stream);
                var addresses = new List<IPAddress>();
                if (json.RootElement.TryGetProperty("Answer", out var answers) && answers.ValueKind == JsonValueKind.Array)
                {
                    foreach (var answer in answers.EnumerateArray())
                    {
                        if (answer.TryGetProperty("type", out var type) && type.GetInt32() == 1 &&
                            answer.TryGetProperty("data", out var data) &&
                            IPAddress.TryParse(data.GetString(), out var ip) && ip.AddressFamily == AddressFamily.InterNetwork)
                            addresses.Add(ip);
                    }
                }
                if (addresses.Count > 0) results[name] = addresses.Distinct().ToList();
            }
            catch { /* An unavailable independent resolver is reported without treating it as DNS poisoning. */ }
        }
    }

    private static string FormatAddresses(IEnumerable<IPAddress> addresses) =>
        string.Join(", ", addresses.Take(8).Select(a => a.ToString()));

    private static string Describe(Exception ex)
    {
        while (ex is AggregateException aggregate && aggregate.InnerExceptions.Count == 1) ex = aggregate.InnerExceptions[0];
        if (ex is SocketException socket)
            return $"{socket.GetType().Name} ({socket.SocketErrorCode}): {socket.Message}";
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