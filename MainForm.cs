using System.Diagnostics;
namespace NetPilot;
internal sealed class MainForm : Form
{
    private readonly Button start = new() { Text = "Включить обход", AutoSize = true };
    private readonly Button stop = new() { Text = "Остановить обход", AutoSize = true, Enabled = false };
    private readonly Button closeAll = new() { Text = "Полностью закрыть", AutoSize = true };
    private readonly Label status = new() { Text = "Готов к запуску", AutoSize = true, Padding = new Padding(12, 8, 8, 0) };
    private readonly TextBox log = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, WordWrap = false, Font = new Font("Consolas", 9) };
    private readonly ComboBox profile = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
    private Process? engine;
    internal MainForm()
    {
        Text = "NetPilot 1.2.14 — ChatGPT + Claude + Gemini";
        Width = 980; Height = 650; MinimumSize = new Size(760, 460);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10), WrapContents = true };
        bar.Controls.Add(new Label { Text = "Профиль:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
        profile.Items.Add("Googlevideo: Window Size");
        profile.Items.Add("Googlevideo: облегчённый TLS");
        profile.SelectedIndex = 0;
        bar.Controls.Add(profile); bar.Controls.Add(start); bar.Controls.Add(stop); bar.Controls.Add(closeAll); bar.Controls.Add(status);
        Controls.Add(log); Controls.Add(bar);
        start.Click += async (_, _) => await StartEngineAsync();
        stop.Click += (_, _) => StopEngine();
        closeAll.Click += (_, _) => CloseApplication();
        FormClosing += (_, e) => { if (!StopEngine()) e.Cancel = true; };
        Append("NetPilot использует zapret2 / winws2.");
        Append("ChatGPT, Claude и Gemini обрабатываются отдельными правилами TLS и QUIC.");
        Append("AI-домены исключены из общих TLS/QUIC правил, чтобы стратегии не накладывались.");
        Append("Googlevideo: доступны режимы Window Size и облегчённый TLS.");
        Append("В обход включаются только браузеры из списка профиля; игровые процессы не затрагиваются.");
        Append("Это DPI-обход, не VPN. Он не снимает географические, IP- или аккаунтные ограничения.");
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
        engine.Exited += (_, _) => { try { BeginInvoke(new Action(() => { status.Text = "Движок завершился"; start.Enabled = true; stop.Enabled = false; profile.Enabled = true; })); } catch { } };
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
                engine?.Dispose(); engine = null; return;
            }
            status.Text = "Обход активен";
            Append($"Запущен профиль: {(profile.SelectedIndex == 1 ? "облегчённый TLS" : "Window Size")}.");
            Append("Активны правила ChatGPT, Claude, Gemini и Googlevideo. Для остановки нажмите «Остановить».");
        }
        catch (Exception ex)
        {
            engine?.Dispose(); engine = null; start.Enabled = true; stop.Enabled = false; profile.Enabled = true; status.Text = "Ошибка запуска";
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
        // zapret2 v1.0.9 uses WinDivert 2.2.x; older builds used the unversioned service.
        string[] serviceNames = { "WinDivert2.2", "WinDivert" };
        foreach (string serviceName in serviceNames)
        {
            try
            {
                string query = RunSc("query", serviceName);
                if (query.Contains("1060", StringComparison.OrdinalIgnoreCase))
                    continue;

                int state = ReadScState(query);
                if (state < 0)
                {
                    Append($"Не удалось определить состояние службы {serviceName}: {query.Trim()}");
                    return false;
                }

                if (state == 1) // SERVICE_STOPPED
                {
                    Append($"Служба {serviceName} уже остановлена.");
                    return true;
                }

                Append($"Отправляю команду остановки службы {serviceName}…");
                _ = RunSc("stop", serviceName);

                var deadline = DateTime.UtcNow.AddSeconds(10);
                while (DateTime.UtcNow < deadline)
                {
                    string current = RunSc("query", serviceName);
                    if (current.Contains("1060", StringComparison.OrdinalIgnoreCase))
                        return true;

                    int currentState = ReadScState(current);
                    if (currentState == 1)
                    {
                        Append($"Служба {serviceName} остановлена.");
                        return true;
                    }
                    if (currentState < 0)
                    {
                        Append($"Не удалось проверить состояние {serviceName}: {current.Trim()}");
                        return false;
                    }
                    Thread.Sleep(350);
                }

                Append($"Служба {serviceName} не остановилась за 10 секунд. Возможно, WinDivert ещё используют другие процессы.");
                return false;
            }
            catch (Exception ex)
            {
                Append($"Не удалось остановить {serviceName}: {ex.Message}");
                return false;
            }
        }

        Append("Служба WinDivert не найдена — драйвер уже выгружен или не был запущен.");
        return true;
    }

    private static int ReadScState(string output)
    {
        // The numeric SERVICE_* state is stable across Windows display languages.
        var match = System.Text.RegularExpressions.Regex.Match(
            output, @"(?im)^\\s*(?:STATE|СОСТОЯНИЕ)\\s*:\\s*(\\d+)\\b");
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
        if (!process.WaitForExit(5000))
        {
            process.Kill(true);
            throw new TimeoutException($"sc.exe {command} {serviceName} timed out.");
        }
        return stdout + Environment.NewLine + stderr;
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