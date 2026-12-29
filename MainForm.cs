using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Text.Json;

namespace NetPilot;

internal sealed class MainForm : Form
{
    private static readonly HttpClient DnsHttp = new() { Timeout = TimeSpan.FromSeconds(5) };
    private readonly Button start = new() { Text = "Включить обход", AutoSize = true };
    private readonly Button stop = new() { Text = "Остановить", AutoSize = true, Enabled = false };
    private readonly Button dnsCheck = new() { Text = "Проверить DNS CDN", AutoSize = true };
    private readonly Button chatgptCheck = new() { Text = "Проверить ChatGPT + VPN", AutoSize = true };
    private readonly Label status = new() { Text = "Готов к запуску", AutoSize = true, Padding = new Padding(12, 8, 8, 0) };
    private readonly TextBox log = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, WordWrap = false, Font = new Font("Consolas", 9) };
    private readonly ComboBox profile = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
    private readonly TextBox cdnHost = new() { Width = 390, PlaceholderText = "Необязательно: rrX---sn-....googlevideo.com" };
    private Process? engine;

    internal MainForm()
    {
        Text = "NetPilot 1.2.11 — ChatGPT + YouTube";
        Width = 1020; Height = 700; MinimumSize = new Size(780, 500);

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10), WrapContents = true };
        bar.Controls.Add(new Label { Text = "Профиль:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
        profile.Items.Add("Googlevideo: Window Size (текущий режим)");
        profile.Items.Add("Googlevideo: облегчённый TLS (меньше перехвата)");
        profile.SelectedIndex = 0;
        bar.Controls.Add(profile); bar.Controls.Add(start); bar.Controls.Add(stop); bar.Controls.Add(chatgptCheck); bar.Controls.Add(status);

        var dnsBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10, 0, 10, 10), WrapContents = true };
        dnsBar.Controls.Add(new Label { Text = "CDN hostname:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
        dnsBar.Controls.Add(cdnHost);
        dnsBar.Controls.Add(dnsCheck);

        Controls.Add(log);
        Controls.Add(dnsBar);
        Controls.Add(bar);

        start.Click += async (_, _) => await StartEngineAsync();
        stop.Click += (_, _) => StopEngine();
        dnsCheck.Click += async (_, _) => await RunDnsDiagnosticsAsync();
        chatgptCheck.Click += async (_, _) => await RunChatGptRouteDiagnosticsAsync();
        FormClosing += (_, _) => StopEngine();

        Append("NetPilot использует upstream-движок zapret2 / winws2.");
        Append("Добавлены отдельные TCP/TLS и QUIC правила для ChatGPT/OpenAI; WebSocket ws.chatgpt.com проходит через TCP 443.");
        Append("Правила ChatGPT отделены от Googlevideo и общего TLS/QUIC, чтобы стратегии не накладывались.");
        Append("Googlevideo Window Size и Light TLS режимы сохранены без изменения.");
        Append("DNS-диагностика независима от DPI-движка и не меняет DNS Windows, маршруты или настройки игр.");
        Append("Введите точный CDN hostname из ERR_NAME_NOT_RESOLVED; если поле пустое, проверяется googlevideo.com.");
        Append("Проверка сравнивает системный DNS с Google и Cloudflare DNS-over-HTTPS.");
        Append("Игровые процессы не входят в allowlist обхода. ChatGPT/OpenAI правила применяются только к браузерам из allowlist.");
        Append("Проверка ChatGPT использует системное разрешение имён (включая hosts) и обычную таблицу маршрутизации Windows; принудительные Cloudflare IP не подставляются.");
        Append("При старте, если chatgpt.com фактически идёт через VPNUS, специальные OpenAI DPI-правила автоматически пропускаются.");
        Append("Это DPI-обход, не VPN; географические и IP-ограничения он не снимает.");
    }


    private async Task RunChatGptRouteDiagnosticsAsync()
    {
        chatgptCheck.Enabled = false;
        Append("=== Проверка ChatGPT через системный DNS/hosts и текущий маршрут Windows ===");
        try
        {
            var route = await GetChatGptRouteAsync();
            if (route.Adapter != null)
            {
                Append($"МАРШРУТ: {route.Adapter.Name} ({route.Adapter.Description}), состояние: {route.Adapter.OperationalStatus}, исходный IP: {route.LocalAddress}, адрес назначения: {route.RemoteAddress}");
                if (string.Equals(route.Adapter.Name, "VPNUS", StringComparison.OrdinalIgnoreCase) &&
                    route.Adapter.OperationalStatus == OperationalStatus.Up)
                    Append("VPNUS: подтверждён как фактически выбранный интерфейс для TCP/443.");
                else
                    Append("ВНИМАНИЕ: TCP/443 к chatgpt.com пошёл не через активный интерфейс VPNUS.");
            }
            else
            {
                Append("МАРШРУТ: не удалось определить интерфейс для chatgpt.com.");
            }

            using var handler = new SocketsHttpHandler
            {
                UseProxy = false,
                AllowAutoRedirect = false,
                ConnectTimeout = TimeSpan.FromSeconds(10)
            };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
            using var response = await client.GetAsync("https://chatgpt.com/", HttpCompletionOption.ResponseHeadersRead);
            Append($"CHATGPT HTTPS GET: HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
            if ((int)response.StatusCode is >= 200 and < 300)
                Append("CHATGPT: базовая HTTPS-страница доступна через текущий системный маршрут.");
            else if ((int)response.StatusCode == 403)
                Append("CHATGPT: сервер отказал в HTTP-запросе. Это не ошибка DNS/TCP; проверьте доступ через тот же VPN-маршрут в браузере.");
            else if ((int)response.StatusCode is >= 300 and < 400)
                Append($"CHATGPT: получен редирект на {response.Headers.Location}; автоматический переход отключён для диагностики.");
        }
        catch (TimeoutException)
        {
            Append("CHATGPT: тайм-аут системного DNS или TCP-маршрута.");
        }
        catch (SocketException ex)
        {
            Append($"CHATGPT: сетевая ошибка — {ex.SocketErrorCode}: {ex.Message}");
        }
        catch (HttpRequestException ex)
        {
            Append($"CHATGPT HTTPS: ошибка запроса — {ex.Message}");
        }
        catch (TaskCanceledException)
        {
            Append("CHATGPT HTTPS: тайм-аут запроса после 15 секунд.");
        }
        catch (Exception ex)
        {
            Append($"CHATGPT: ошибка диагностики — {ex.Message}");
        }
        finally
        {
            Append("=== Проверка завершена. DNS, hosts, маршруты, VPN и настройки DPI не изменялись. ===");
            chatgptCheck.Enabled = true;
        }
    }

    private async Task RunDnsDiagnosticsAsync()
    {
        string host = cdnHost.Text.Trim().TrimEnd('.');
        if (string.IsNullOrWhiteSpace(host)) host = "googlevideo.com";
        if (Uri.CheckHostName(host) != UriHostNameType.Dns || host.Length > 253)
        {
            MessageBox.Show(this, "Введи только hostname, без https://, пути и параметров URL.", "Некорректный hostname", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        dnsCheck.Enabled = false;
        Append($"=== DNS диагностика: {host} ===");
        try
        {
            await CheckSystemDnsAsync(host);
            await CheckDohAsync("Google DoH", "https://dns.google/resolve?name={0}&type=A", host);
            await CheckDohAsync("Cloudflare DoH", "https://cloudflare-dns.com/dns-query?name={0}&type=A", host);
            Append("=== Диагностика завершена. Никакие сетевые настройки не изменялись. ===");
        }
        finally
        {
            dnsCheck.Enabled = true;
        }
    }

    private async Task CheckSystemDnsAsync(string host)
    {
        try
        {
            IPAddress[] addresses = await Dns.GetHostAddressesAsync(host).WaitAsync(TimeSpan.FromSeconds(5));
            string result = addresses.Length == 0 ? "пустой ответ" : string.Join(", ", addresses.Select(x => x.ToString()));
            Append($"SYSTEM DNS: OK — {result}");
        }
        catch (SocketException ex)
        {
            Append($"SYSTEM DNS: ошибка — {ex.SocketErrorCode}: {ex.Message}");
        }
        catch (TimeoutException)
        {
            Append("SYSTEM DNS: тайм-аут после 5 секунд");
        }
        catch (Exception ex)
        {
            Append($"SYSTEM DNS: ошибка — {ex.Message}");
        }
    }

    private async Task CheckDohAsync(string label, string endpoint, string host)
    {
        try
        {
            string url = string.Format(endpoint, Uri.EscapeDataString(host));
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Accept.ParseAdd("application/dns-json");
            using HttpResponseMessage response = await DnsHttp.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                Append($"{label}: HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
                return;
            }

            using JsonDocument json = JsonDocument.Parse(body);
            int dnsStatus = json.RootElement.TryGetProperty("Status", out JsonElement statusElement) ? statusElement.GetInt32() : -1;
            string description = dnsStatus switch
            {
                0 => "NOERROR",
                3 => "NXDOMAIN — имя не существует",
                2 => "SERVFAIL — DNS-сервер не смог обработать запрос",
                _ => $"DNS status {dnsStatus}"
            };

            var answers = new List<string>();
            if (json.RootElement.TryGetProperty("Answer", out JsonElement answerArray) && answerArray.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement answer in answerArray.EnumerateArray())
                {
                    if (answer.TryGetProperty("data", out JsonElement data)) answers.Add(data.GetString() ?? data.ToString());
                }
            }

            Append(answers.Count > 0
                ? $"{label}: {description} — {string.Join(", ", answers)}"
                : $"{label}: {description} — записей A нет");
        }
        catch (TaskCanceledException)
        {
            Append($"{label}: тайм-аут или запрос отменён");
        }
        catch (HttpRequestException ex)
        {
            Append($"{label}: сетевая ошибка — {ex.Message}");
        }
        catch (Exception ex)
        {
            Append($"{label}: ошибка ответа — {ex.Message}");
        }
    }


    private static async Task<(NetworkInterface? Adapter, IPAddress? LocalAddress, IPAddress? RemoteAddress)> GetChatGptRouteAsync()
    {
        IPAddress[] addresses = await Dns.GetHostAddressesAsync("chatgpt.com").WaitAsync(TimeSpan.FromSeconds(8));
        IPAddress[] ordered = addresses.OrderBy(x => x.AddressFamily == AddressFamily.InterNetwork ? 0 : 1).ToArray();
        for (int i = 0; i < ordered.Length; i++)
        {
            IPAddress address = ordered[i];
            using var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                await socket.ConnectAsync(new IPEndPoint(address, 443)).WaitAsync(TimeSpan.FromSeconds(8));
                IPAddress? local = (socket.LocalEndPoint as IPEndPoint)?.Address;
                NetworkInterface? adapter = local == null ? null : NetworkInterface.GetAllNetworkInterfaces()
                    .FirstOrDefault(n => n.GetIPProperties().UnicastAddresses.Any(u => u.Address.Equals(local)));
                return (adapter, local, address);
            }
            catch (Exception) when (i < ordered.Length - 1)
            {
                // Try the next system-resolved address.
            }
        }
        return (null, null, null);
    }

    private async Task StartEngineAsync()
    {
        if (engine is { HasExited: false }) return;
        string root = AppContext.BaseDirectory;
        string exe = Path.Combine(root, "engine", "winws2.exe");
        string configName = profile.SelectedIndex == 1 ? "web-light.conf" : "web-default.conf";
        string config = Path.Combine(root, "profiles", configName);
        if (!File.Exists(exe) || !File.Exists(config))
        {
            MessageBox.Show(this, "Не найдены файлы движка или профиль. Переустановите пакет NetPilot.", "NetPilot", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var psi = new ProcessStartInfo(exe)
        {
            WorkingDirectory = Path.GetDirectoryName(exe)!,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        bool chatGptViaVpnUs = false;
        try
        {
            var route = await GetChatGptRouteAsync();
            chatGptViaVpnUs = string.Equals(route.Adapter?.Name, "VPNUS", StringComparison.OrdinalIgnoreCase) &&
                              route.Adapter?.OperationalStatus == OperationalStatus.Up;
            if (chatGptViaVpnUs)
                Append($"ChatGPT маршрут: VPNUS / WireGuard ({route.LocalAddress} → {route.RemoteAddress}). Специальные OpenAI DPI-правила отключены только для этого запуска; YouTube и общие правила сохранены.");
            else
                Append($"ChatGPT маршрут: {route.Adapter?.Name ?? "не определён"} ({route.LocalAddress} → {route.RemoteAddress}). Специальные OpenAI DPI-правила оставлены включёнными.");
        }
        catch (Exception ex)
        {
            Append($"Не удалось определить маршрут ChatGPT ({ex.Message}); профиль запускается без изменений.");
        }

        try
        {
            var sections = new List<List<string>>();
            var currentSection = new List<string>();
            foreach (string raw in File.ReadAllLines(config))
            {
                string argument = raw.Trim();
                if (argument.Length == 0 || argument.StartsWith('#')) continue;
                if (!argument.StartsWith("--", StringComparison.Ordinal))
                    throw new InvalidDataException($"Некорректная строка профиля: {argument}");
                if (argument == "--new")
                {
                    if (currentSection.Count > 0) sections.Add(currentSection);
                    currentSection = new List<string> { argument };
                }
                else
                {
                    currentSection.Add(argument);
                }
            }
            if (currentSection.Count > 0) sections.Add(currentSection);

            foreach (List<string> section in sections)
            {
                bool isOpenAiSection = section.Any(x =>
                    x.Equals("--name=openai-chatgpt-tls", StringComparison.OrdinalIgnoreCase) ||
                    x.Equals("--name=openai-chatgpt-quic", StringComparison.OrdinalIgnoreCase));
                if (chatGptViaVpnUs && isOpenAiSection) continue;
                foreach (string argument in section) psi.ArgumentList.Add(argument);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Не удалось прочитать профиль: " + ex.Message, "NetPilot", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        engine = new Process { StartInfo = psi, EnableRaisingEvents = true };
        engine.OutputDataReceived += (_, e) => { if (e.Data != null) SafeAppend(e.Data); };
        engine.ErrorDataReceived += (_, e) => { if (e.Data != null) SafeAppend(e.Data); };
        engine.Exited += (_, _) => { try { BeginInvoke(() => { status.Text = "Движок завершился"; start.Enabled = true; stop.Enabled = false; profile.Enabled = true; }); } catch { } };
        try
        {
            if (!engine.Start()) throw new InvalidOperationException("winws2 не запустился.");
            engine.BeginOutputReadLine();
            engine.BeginErrorReadLine();
            start.Enabled = false;
            stop.Enabled = true;
            profile.Enabled = false;
            status.Text = "Проверка запуска…";
            await Task.Delay(1200);
            if (engine == null || engine.HasExited)
            {
                int code = engine?.ExitCode ?? -1;
                status.Text = "Ошибка запуска";
                start.Enabled = true;
                stop.Enabled = false;
                profile.Enabled = true;
                Append($"winws2 завершился сразу после запуска (код {code}). Обход не активен. Проверьте сообщения выше.");
                engine?.Dispose();
                engine = null;
                return;
            }
            status.Text = "Обход активен";
            Append($"Запущен профиль: {(profile.SelectedIndex == 1 ? "облегчённый TLS" : "Window Size")}.");
            Append("winws2 работает. Для остановки нажмите «Остановить».");
        }
        catch (Exception ex)
        {
            engine?.Dispose();
            engine = null;
            start.Enabled = true;
            stop.Enabled = false;
            profile.Enabled = true;
            status.Text = "Ошибка запуска";
            MessageBox.Show(this, ex.Message, "Ошибка запуска", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void StopEngine()
    {
        try
        {
            if (engine is { HasExited: false }) { engine.Kill(true); engine.WaitForExit(3000); }
        }
        catch (Exception ex) { Append("Ошибка остановки: " + ex.Message); }
        finally
        {
            engine?.Dispose(); engine = null;
            if (!IsDisposed) { start.Enabled = true; stop.Enabled = false; profile.Enabled = true; status.Text = "Остановлено"; }
        }
    }

    private void SafeAppend(string line)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try { BeginInvoke(() => Append(line)); } catch { }
    }
    private void Append(string line)
    {
        if (log.TextLength > 120000) log.Clear();
        log.AppendText($"[{DateTime.Now:HH:mm:ss}] {line}{Environment.NewLine}");
    }
}