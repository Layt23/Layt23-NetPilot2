using System.Diagnostics;
using System.Net.Http;
using System.Text.RegularExpressions;

namespace NetPilot;

internal sealed class WarpController
{
    private const string InstallRelativePath = "warp\\WarpInstaller.msi";
    private static readonly string InstallDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        "Cloudflare", "Cloudflare WARP");
    private bool connected;

    internal bool IsConnected => connected;

    internal async Task ConnectAsync(Action<string> log)
    {
        string? cli = FindCli();
        if (cli is null)
        {
            string installer = Path.Combine(AppContext.BaseDirectory, InstallRelativePath);
            if (!File.Exists(installer))
                throw new FileNotFoundException("В архиве NetPilot не найден официальный MSI-установщик Cloudflare WARP: " + installer);

            log("Cloudflare WARP не найден. Запускаю MSI-установщик через Windows Installer…");
            using (var setup = Process.Start(new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "msiexec.exe"),
                Arguments = "/i \"" + installer + "\" /passive /norestart",
                UseShellExecute = true,
                Verb = "runas"
            }) ?? throw new InvalidOperationException("Не удалось запустить Windows Installer для WARP."))
            {
                await setup.WaitForExitAsync();
            }

            cli = await WaitForCliAsync(TimeSpan.FromSeconds(90));
            if (cli is null)
            {
                LaunchGui();
                throw new InvalidOperationException(
                    "Установка WARP не завершилась или клиент ещё не появился. Проверь окно установки Windows Installer и снова нажми «Обход GPT + Claude».");
            }
            log("Cloudflare WARP установлен.");
        }

        TryStartService();
        LaunchGui();
        string connectOutput = await RunCliAsync(cli, "connect", TimeSpan.FromSeconds(20));
        if (!string.IsNullOrWhiteSpace(connectOutput))
            log("warp-cli: " + connectOutput.Trim());

        var deadline = DateTime.UtcNow.AddSeconds(55);
        string lastStatus = "";
        while (DateTime.UtcNow < deadline)
        {
            lastStatus = await RunCliAsync(cli, "status", TimeSpan.FromSeconds(8));
            if (LooksConnected(lastStatus) && await IsCloudflareTunnelActiveAsync())
            {
                connected = true;
                log("Проверка пройдена: Cloudflare сообщает warp=on.");
                return;
            }
            await Task.Delay(2000);
        }

        string detail = string.IsNullOrWhiteSpace(lastStatus) ? "warp-cli status не вернул состояние." : lastStatus.Trim();
        throw new InvalidOperationException(
            "WARP не подтвердил подключение за 55 секунд. Состояние клиента: " + detail +
            Environment.NewLine + "Если это первый запуск, открой Cloudflare WARP, прими условия и включи WARP, затем повтори попытку.");
    }

    internal async Task DisconnectAsync(Action<string> log)
    {
        string? cli = FindCli();
        if (cli is null)
            throw new InvalidOperationException("Cloudflare WARP не установлен.");
        string output = await RunCliAsync(cli, "disconnect", TimeSpan.FromSeconds(20));
        if (!string.IsNullOrWhiteSpace(output)) log("warp-cli: " + output.Trim());
        connected = false;
    }

    internal async Task<bool> CheckConnectedAsync()
    {
        string? cli = FindCli();
        if (cli is null) { connected = false; return false; }
        string status = await RunCliAsync(cli, "status", TimeSpan.FromSeconds(8));
        connected = LooksConnected(status) && await IsCloudflareTunnelActiveAsync();
        return connected;
    }

    private static bool LooksConnected(string output) =>
        Regex.IsMatch(output ?? "", @"(?i)\bconnected\b") &&
        !Regex.IsMatch(output ?? "", @"(?i)\b(disconnected|not connected)\b");

    private static string? FindCli()
    {
        string[] candidates =
        {
            Path.Combine(InstallDirectory, "warp-cli.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Cloudflare", "Cloudflare WARP", "warp-cli.exe")
        };
        foreach (string candidate in candidates)
            if (File.Exists(candidate)) return candidate;

        string? path = Environment.GetEnvironmentVariable("PATH");
        foreach (string folder in (path ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            string candidate = Path.Combine(folder.Trim('"'), "warp-cli.exe");
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }

    private static async Task<string?> WaitForCliAsync(TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            string? cli = FindCli();
            if (cli is not null) return cli;
            await Task.Delay(1500);
        }
        return null;
    }

    private static void LaunchGui()
    {
        string gui = Path.Combine(InstallDirectory, "Cloudflare WARP.exe");
        if (File.Exists(gui))
        {
            try { Process.Start(new ProcessStartInfo { FileName = gui, UseShellExecute = true }); }
            catch { }
        }
    }

    private static void TryStartService()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "sc.exe"),
                Arguments = "start CloudflareWARP",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            process?.WaitForExit(8000);
        }
        catch { }
    }

    private static async Task<string> RunCliAsync(string cli, string argument, TimeSpan timeout)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = cli,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };
        process.StartInfo.ArgumentList.Add(argument);
        process.Start();
        Task<string> stdout = process.StandardOutput.ReadToEndAsync();
        Task<string> stderr = process.StandardError.ReadToEndAsync();
        using var cancellation = new CancellationTokenSource(timeout);
        try { await process.WaitForExitAsync(cancellation.Token); }
        catch (OperationCanceledException)
        {
            try { process.Kill(true); } catch { }
            throw new TimeoutException("Команда warp-cli " + argument + " превысила время ожидания.");
        }
        string output = (await stdout) + Environment.NewLine + (await stderr);
        if (process.ExitCode != 0)
            throw new InvalidOperationException("warp-cli " + argument + " завершился с кодом " + process.ExitCode + ": " + output.Trim());
        return output.Trim();
    }

    private static async Task<bool> IsCloudflareTunnelActiveAsync()
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(7) };
            string response = await client.GetStringAsync("https://www.cloudflare.com/cdn-cgi/trace");
            return Regex.IsMatch(response, @"(?m)^warp=on\s*$");
        }
        catch { return false; }
    }
}
