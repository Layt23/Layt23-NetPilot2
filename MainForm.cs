using System.Diagnostics;
namespace NetPilot;
internal sealed class MainForm : Form
{
    private readonly Button start = new() { Text = "Включить обход", AutoSize = true };
    private readonly Button stop = new() { Text = "Остановить обход", AutoSize = true, Enabled = false };
    private readonly Button closeAll = new() { Text = "Полностью закрыть", AutoSize = true };
    private readonly Button emergency = new() { Text = "ЭКСТРЕННО выгрузить WinDivert", AutoSize = true };
    private readonly Label status = new() { Text = "Готов к запуску", AutoSize = true, Padding = new Padding(12, 8, 8, 0) };
    private readonly TextBox log = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, WordWrap = false, Font = new Font("Consolas", 9) };
    private readonly ComboBox profile = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
    private Process? engine;
    internal MainForm()
    {
        Text = "NetPilot 1.2.30 — ChatGPT + Telegram + X + Discord";
        Width = 980; Height = 650; MinimumSize = new Size(760, 460);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10), WrapContents = true };
        bar.Controls.Add(new Label { Text = "Профиль:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
        profile.Items.Add("Googlevideo: Window Size");
        profile.Items.Add("Googlevideo: облегчённый TLS");
        profile.SelectedIndex = 0;
        bar.Controls.Add(profile); bar.Controls.Add(start); bar.Controls.Add(stop); bar.Controls.Add(closeAll); bar.Controls.Add(emergency); bar.Controls.Add(status);
        bar.SetFlowBreak(status, true);
        Controls.Add(log); Controls.Add(bar);
        start.Click += async (_, _) => await StartEngineAsync();
        stop.Click += (_, _) => StopEngine();
        closeAll.Click += (_, _) => CloseApplication();
        emergency.Click += (_, _) => EmergencyUnload();
        FormClosing += (_, e) => { if (!StopEngine()) e.Cancel = true; };
        Append("NetPilot использует zapret2 / winws2.");
        Append("Экстренная выгрузка останавливает все найденные службы WinDivert и процессы winws/winws2.");
        Append("ChatGPT, Claude, Gemini, Discord, Telegram и X обрабатываются отдельными правилами TLS и QUIC.");
        Append("Добавлены домены авторизации, WebSocket, API и Cloudflare challenge для AI-сервисов.");
        Append("Для Discord добавлены отдельные правила TLS и QUIC по доменам Discord.");
        Append("Googlevideo: доступны режимы Window Size и облегчённый TLS.");
        Append("DPI-обработка ограничена доменами ChatGPT, Claude, Gemini, Discord, Telegram, X и googlevideo.com; общие правила для всех сайтов отключены.");
        Append("Остальной трафик, включая игровые серверы на других доменах и портах, не перенаправляется и не подвергается десинхронизации.");
        Append("DNS для доменов ChatGPT, Claude, Gemini, Discord, Telegram и X направляется через выборочный NRPT + DoH Cloudflare/Google; DNS остальных доменов и сетевые маршруты не меняются.");
        Append("Голосовой UDP Discord на портах вне 443 не туннелируется и этим профилем не обходится.");
        foreach (string recoveryMessage in LegacyNetworkRecovery.Restore()) Append(recoveryMessage);
        foreach (string dnsMessage in SelectiveDnsRouting.Recover()) Append(dnsMessage);
    }
    private async Task StartEngineAsync()
    {
        if (engine is { HasExited: false }) return;
        string root = AppContext.BaseDirectory;
        string exe = Path.Combine(root, "engine", "winws2.exe");
        string config = Path.Combine(root, "profiles", profile.SelectedIndex == 1 ? "web-light.conf" : "web-default.conf");
        if (!File.Exists(exe) || !File.Exists(config))
        {
            MessageBox.Show(this, "Не найдены файлы движка или профиль. Распакуйте ZIP полностью и запустите NetPilot.exe из папки.", "NetPilot", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        try
        {
            foreach (string dnsMessage in SelectiveDnsRouting.Enable()) Append(dnsMessage);
        }
        catch (Exception ex)
        {
            Append("Не удалось включить выборочный DNS-over-HTTPS: " + ex.Message);
            MessageBox.Show(this, "Не удалось настроить выборочный DNS для AI-сервисов. Существующие DNS- и сетевые настройки не должны измениться. Подробности — в журнале.\n\n" + ex.Message, "NetPilot — DNS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        var psi = new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe)!, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        try
        {
            foreach (string raw in File.ReadAllLines(config))
            {
                string argument = raw.Trim();
                if (argument.Length == 0 || argument.StartsWith('#')) continue;
                if (!argument.StartsWith("--", StringComparison.Ordinal)) throw new InvalidDataException($"Некорректная строка профиля: {argument}");
                psi.ArgumentList.Add(argument);
            }
        }
        catch (Exception ex) { MessageBox.Show(this, "Не удалось прочитать профиль: " + ex.Message, "NetPilot", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
        engine = new Process { StartInfo = psi, EnableRaisingEvents = true };
        engine.OutputDataReceived += (_, e) => { if (e.Data != null) SafeAppend(e.Data); };
        engine.ErrorDataReceived += (_, e) => { if (e.Data != null) SafeAppend(e.Data); };
        engine.Exited += (_, _) => { try { BeginInvoke(new Action(() => { status.Text = "Движок завершился"; start.Enabled = true; stop.Enabled = false; profile.Enabled = true; try { foreach (string dnsMessage in SelectiveDnsRouting.Disable()) Append(dnsMessage); } catch (Exception dnsEx) { Append("Не удалось восстановить DNS после завершения движка: " + dnsEx.Message); } })); } catch { } };
        try
        {
            if (!engine.Start()) throw new InvalidOperationException("winws2 не запустился.");
            engine.BeginOutputReadLine(); engine.BeginErrorReadLine();
            start.Enabled = false; stop.Enabled = true; profile.Enabled = false; status.Text = "Проверка запуска…";
            await Task.Delay(1200);
            if (engine == null || engine.HasExited)
            {
                int code = engine?.ExitCode ?? -1; status.Text = "Ошибка запуска"; start.Enabled = true; stop.Enabled = false; profile.Enabled = true;
                Append($"winws2 завершился сразу после запуска (код {code}). Обход не активен. Проверьте сообщения выше.");
                engine?.Dispose(); engine = null;
                foreach (string dnsMessage in SelectiveDnsRouting.Disable()) Append(dnsMessage);
                return;
            }
            status.Text = "Обход активен";
            Append($"Запущен профиль: {(profile.SelectedIndex == 1 ? "облегчённый TLS" : "Window Size")}.");
            Append("Активны системные правила ChatGPT, Claude, Gemini, Discord, Telegram, X и Googlevideo. Перезапустите браузер/приложение, если оно было открыто до запуска обхода.");
        }
        catch (Exception ex)
        {
            engine?.Dispose(); engine = null; start.Enabled = true; stop.Enabled = false; profile.Enabled = true; status.Text = "Ошибка запуска";
            try { foreach (string dnsMessage in SelectiveDnsRouting.Disable()) Append(dnsMessage); }
            catch (Exception dnsEx) { Append("Не удалось восстановить DNS после ошибки запуска: " + dnsEx.Message); }
            MessageBox.Show(this, ex.Message, "Ошибка запуска", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
    private bool StopEngine()
    {
        try
        {
            if (engine is { HasExited: false })
            {
                Append("Останавливаю winws2 и все его дочерние процессы…");
                engine.Kill(true);
                if (!engine.WaitForExit(7000))
                {
                    Append("winws2 не завершился за 7 секунд. Программа останется открытой, чтобы не оставить обход работающим.");
                    status.Text = "Не удалось остановить движок";
                    return false;
                }
            }

            engine?.Dispose();
            engine = null;
            if (!IsDisposed)
            {
                start.Enabled = true;
                stop.Enabled = false;
                profile.Enabled = true;
                status.Text = "Остановлено";
            }
            foreach (string dnsMessage in SelectiveDnsRouting.Disable()) Append(dnsMessage);
            Append("Выборочные DNS-правила удалены; исходные DoH-настройки восстановлены.");
            Append("winws2 завершён. Закрываю службу драйвера WinDivert…");
            if (!StopWinDivertDriver())
            {
                status.Text = "Драйвер WinDivert ещё загружен";
                return false;
            }
            Append("Служба WinDivert остановлена (или уже не была загружена).");
            return true;
        }
        catch (Exception ex)
        {
            Append("Ошибка остановки: " + ex.Message);
            status.Text = "Ошибка остановки";
            return false;
        }
    }

    private bool StopWinDivertDriver()
    {
        try
        {
            // Discover the actual SCM service name from the loaded driver's image path.
            // WinDivert 2.2 commonly registers as "WinDivert", not "WinDivert2.2".
            const string script = "$ErrorActionPreference='SilentlyContinue'; " +
                "$d=Get-CimInstance Win32_SystemDriver | Where-Object { $_.PathName -match '(?i)WinDivert64\\.sys' -or $_.Name -match '(?i)WinDivert' -or $_.DisplayName -match '(?i)WinDivert' }; " +
                "$d | ForEach-Object { $_.Name };";
            string discovered = RunPowerShell(script);
            var serviceNames = discovered.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim()).Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            // Standard upstream WinDivert service name fallback.
            if (!serviceNames.Contains("WinDivert", StringComparer.OrdinalIgnoreCase))
                serviceNames.Add("WinDivert");

            bool found = false;
            foreach (string serviceName in serviceNames)
            {
                string query = RunSc("query", serviceName);
                if (query.Contains("1060", StringComparison.OrdinalIgnoreCase))
                    continue;

                found = true;
                Append($"Обнаружена служба драйвера: {serviceName}");
                int state = ReadScState(query);
                if (state == 1)
                {
                    Append($"{serviceName}: уже остановлена.");
                    continue;
                }

                Append($"Экстренно останавливаю драйвер {serviceName}…");
                string stopOutput = RunSc("stop", serviceName);
                if (stopOutput.Contains("1062", StringComparison.OrdinalIgnoreCase))
                    Append($"{serviceName}: служба уже остановлена.");

                var deadline = DateTime.UtcNow.AddSeconds(12);
                bool stopped = false;
                while (DateTime.UtcNow < deadline)
                {
                    string current = RunSc("query", serviceName);
                    int currentState = ReadScState(current);
                    if (currentState == 1)
                    {
                        stopped = true;
                        break;
                    }
                    Thread.Sleep(400);
                }

                if (!stopped)
                {
                    Append($"{serviceName}: Windows не выгрузила драйвер. Его ещё удерживает другой процесс или служба.");
                    return false;
                }
                Append($"{serviceName}: драйвер выгружен.");
            }

            if (!found)
                Append("Служба WinDivert не найдена: драйвер уже выгружен либо не зарегистрирован.");
            return true;
        }
        catch (Exception ex)
        {
            Append("Ошибка экстренной выгрузки WinDivert: " + ex.Message);
            return false;
        }
    }

    private static int ReadScState(string output)
    {
        // sc.exe uses the same numeric SERVICE_* values on every Windows language.
        var match = System.Text.RegularExpressions.Regex.Match(
            output, @"(?im)^\s*(?:STATE|СОСТОЯНИЕ)\s*:\s*(\d+)\b");
        return match.Success && int.TryParse(match.Groups[1].Value, out int state) ? state : -1;
    }

    private static string RunSc(string command, string serviceName)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "sc.exe"),
                Arguments = $"{command} {serviceName}",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };
        process.Start();
        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        if (!process.WaitForExit(6000))
        {
            process.Kill(true);
            throw new TimeoutException($"sc.exe {command} {serviceName} timed out.");
        }
        return stdout + Environment.NewLine + stderr;
    }

    private static string RunPowerShell(string script)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };
        process.StartInfo.ArgumentList.Add("-NoProfile");
        process.StartInfo.ArgumentList.Add("-NonInteractive");
        process.StartInfo.ArgumentList.Add("-ExecutionPolicy");
        process.StartInfo.ArgumentList.Add("Bypass");
        process.StartInfo.ArgumentList.Add("-Command");
        process.StartInfo.ArgumentList.Add(script);
        process.Start();
        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        if (!process.WaitForExit(12000))
        {
            process.Kill(true);
            throw new TimeoutException("PowerShell driver discovery timed out.");
        }
        if (process.ExitCode != 0 && string.IsNullOrWhiteSpace(stdout))
            throw new InvalidOperationException(stderr);
        return stdout;
    }

    private void EmergencyUnload()
    {
        var answer = MessageBox.Show(this,
            "Это аварийная операция для всей системы. NetPilot завершит ВСЕ найденные процессы winws.exe и winws2.exe, затем остановит все обнаруженные службы драйвера WinDivert. Другие программы обхода на этом компьютере могут перестать работать. Продолжить?",
            "Экстренная выгрузка WinDivert", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes) return;

        emergency.Enabled = false;
        closeAll.Enabled = false;
        bool processesStopped = StopAllZapretProcesses();
        bool driverStopped = StopWinDivertDriver();
        bool dnsStopped = true;
        try { foreach (string dnsMessage in SelectiveDnsRouting.Disable()) Append(dnsMessage); }
        catch (Exception ex) { dnsStopped = false; Append("Не удалось восстановить DNS: " + ex.Message); }
        if (!processesStopped || !driverStopped || !dnsStopped)
        {
            emergency.Enabled = true;
            closeAll.Enabled = true;
            MessageBox.Show(this,
                "Полная выгрузка не подтверждена. Если драйвер всё ещё загружен, его удерживает другой процесс. Смотрите журнал NetPilot.",
                "WinDivert не выгружен", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Append("Экстренная остановка завершена: процессы winws и служба WinDivert остановлены.");
        Close();
    }

    private bool StopAllZapretProcesses()
    {
        bool success = true;
        foreach (string processName in new[] { "winws2", "winws" })
        {
            foreach (Process candidate in Process.GetProcessesByName(processName))
            {
                try
                {
                    if (candidate.Id == Environment.ProcessId) continue;
                    Append($"Завершаю {candidate.ProcessName}.exe (PID {candidate.Id})…");
                    candidate.Kill(true);
                    if (!candidate.WaitForExit(7000))
                    {
                        Append($"Не удалось завершить PID {candidate.Id}.");
                        success = false;
                    }
                    else Append($"PID {candidate.Id} завершён.");
                }
                catch (Exception ex)
                {
                    Append($"Не удалось завершить {processName} PID {candidate.Id}: {ex.Message}");
                    success = false;
                }
                finally { candidate.Dispose(); }
            }
        }
        if (engine != null)
        {
            engine.Dispose();
            engine = null;
        }
        start.Enabled = true;
        stop.Enabled = false;
        profile.Enabled = true;
        return success;
    }

    private void CloseApplication()
    {
        closeAll.Enabled = false;
        if (!StopEngine())
        {
            closeAll.Enabled = true;
            MessageBox.Show(this,
                "Не удалось подтвердить остановку движка. NetPilot оставлен открытым, чтобы не скрывать работающий обход.",
                "NetPilot", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Append("Обход остановлен. Закрываю NetPilot.");
        Close();
    }
    private void SafeAppend(string line) { if (IsDisposed || !IsHandleCreated) return; try { BeginInvoke(new Action(() => Append(line))); } catch { } }
    private void Append(string line) { if (log.TextLength > 120000) log.Clear(); log.AppendText($"[{DateTime.Now:HH:mm:ss}] {line}{Environment.NewLine}"); }
}