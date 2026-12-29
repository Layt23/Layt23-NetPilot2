using System.Diagnostics;

namespace NetPilot;

internal sealed class MainForm : Form
{
    private readonly Button start = new() { Text = "Включить обход", AutoSize = true };
    private readonly Button stop = new() { Text = "Остановить", AutoSize = true, Enabled = false };
    private readonly Label status = new() { Text = "Готов к запуску", AutoSize = true, Padding = new Padding(12, 8, 8, 0) };
    private readonly TextBox log = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, WordWrap = false, Font = new Font("Consolas", 9) };
    private readonly ComboBox profile = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
    private Process? engine;

    internal MainForm()
    {
        Text = "NetPilot 1.2.6 — YouTube CDN";
        Width = 1020; Height = 670; MinimumSize = new Size(780, 480);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10), WrapContents = true };
        bar.Controls.Add(new Label { Text = "Профиль:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
        profile.Items.Add("Googlevideo: Window Size (текущий режим)");
        profile.Items.Add("Googlevideo: облегчённый TLS (меньше перехвата)");
        profile.SelectedIndex = 0;
        bar.Controls.Add(profile); bar.Controls.Add(start); bar.Controls.Add(stop); bar.Controls.Add(status);
        Controls.Add(log); Controls.Add(bar);
        start.Click += async (_, _) => await StartEngineAsync();
        stop.Click += (_, _) => StopEngine();
        FormClosing += (_, _) => StopEngine();
        Append("NetPilot использует upstream-движок zapret2 / winws2.");
        Append("Доступны два режима Googlevideo: Window Size (wssize_fixer) и облегчённый TLS без wssize_fixer.");
        Append("Облегчённый режим предназначен для сравнения стабильности и снижения системного capture overhead.");
        Append("В режиме Window Size включён перехват пустых TCP ACK. В облегчённом режиме он отключён.");
        Append("Общий TLS-профиль исключает googlevideo.com, чтобы стратегии не накладывались.");
        Append("QUIC использует fake_default_quic с двумя повторами. Игровые процессы не входят в allowlist.");
        Append("Это целевая стратегия для проверки, а не гарантия обхода для каждого провайдера.");
        Append("Это DPI-обход, не VPN. Географические и IP-ограничения он не снимает.");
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

        try
        {
            foreach (string raw in File.ReadAllLines(config))
            {
                string argument = raw.Trim();
                if (argument.Length == 0 || argument.StartsWith('#')) continue;
                if (!argument.StartsWith("--", StringComparison.Ordinal))
                    throw new InvalidDataException($"Некорректная строка профиля: {argument}");
                psi.ArgumentList.Add(argument);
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
        engine.Exited += (_, _) => { try { BeginInvoke(() => { status.Text = "Движок завершился"; start.Enabled = true; stop.Enabled = false; }); } catch { } };
        try
        {
            if (!engine.Start()) throw new InvalidOperationException("winws2 не запустился.");
            engine.BeginOutputReadLine();
            engine.BeginErrorReadLine();
            start.Enabled = false;
            stop.Enabled = true;
            status.Text = "Проверка запуска…";
            await Task.Delay(1200);
            if (engine == null || engine.HasExited)
            {
                int code = engine?.ExitCode ?? -1;
                status.Text = "Ошибка запуска";
                start.Enabled = true;
                stop.Enabled = false;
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
            if (!IsDisposed) { start.Enabled = true; stop.Enabled = false; status.Text = "Остановлено"; }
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
