using System.Diagnostics;
using System.Text;

namespace NetPilot;

internal sealed class DnsOverHttps
{
    private readonly string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NetPilot");
    private string BackupPath => Path.Combine(root, "dns-backup.json");
    private Process? proxy;
    private bool active;

    private const string SaveAndSwitchScript = """
$ErrorActionPreference = 'Stop'
Import-Module DnsClient -ErrorAction Stop
$adapters = @(Get-NetAdapter -Physical -IncludeHidden | Where-Object { $_.Status -eq 'Up' })
if ($adapters.Count -eq 0) { throw 'Не найдено активных физических сетевых адаптеров.' }
$backup = @()
foreach ($adapter in $adapters) {
    $dns = @(Get-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -ErrorAction Stop |
        ForEach-Object { $_.ServerAddresses } | Where-Object { $_ })
    $backup += [pscustomobject]@{ InterfaceIndex=[int]$adapter.ifIndex; InterfaceAlias=[string]$adapter.Name; ServerAddresses=@($dns | Select-Object -Unique) }
}
$backup | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $BackupPath -Encoding UTF8
try {
    foreach ($adapter in $adapters) {
        Set-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -ServerAddresses @('127.0.0.1','::1') -ErrorAction Stop
    }
    Clear-DnsClientCache
} catch {
    $saved = Get-Content -LiteralPath $BackupPath -Raw | ConvertFrom-Json
    foreach ($entry in @($saved)) {
        if (Get-NetAdapter -IncludeHidden | Where-Object { $_.ifIndex -eq [int]$entry.InterfaceIndex }) {
            $addresses = @($entry.ServerAddresses)
            if ($addresses.Count -eq 0) {
                Set-DnsClientServerAddress -InterfaceIndex ([int]$entry.InterfaceIndex) -ResetServerAddresses -ErrorAction Continue
            } else {
                Set-DnsClientServerAddress -InterfaceIndex ([int]$entry.InterfaceIndex) -ServerAddresses $addresses -ErrorAction Continue
            }
        }
    }
    throw
}
""";

    private const string RestoreScript = """
$ErrorActionPreference = 'Stop'
Import-Module DnsClient -ErrorAction Stop
if (!(Test-Path -LiteralPath $BackupPath)) { exit 0 }
$backup = Get-Content -LiteralPath $BackupPath -Raw | ConvertFrom-Json
$missing = @()
foreach ($entry in @($backup)) {
    $adapter = Get-NetAdapter -IncludeHidden | Where-Object { $_.ifIndex -eq [int]$entry.InterfaceIndex } | Select-Object -First 1
    if (-not $adapter) { $adapter = Get-NetAdapter -IncludeHidden | Where-Object { $_.Name -eq [string]$entry.InterfaceAlias } | Select-Object -First 1 }
    if (-not $adapter) { $missing += [string]$entry.InterfaceAlias; continue }
    $addresses = @($entry.ServerAddresses)
    if ($addresses.Count -eq 0) {
        Set-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -ResetServerAddresses -ErrorAction Stop
    } else {
        Set-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -ServerAddresses $addresses -ErrorAction Stop
    }
}
Clear-DnsClientCache
if ($missing.Count -eq 0) { Remove-Item -LiteralPath $BackupPath -Force }
else { throw ('Не удалось восстановить DNS адаптеров: ' + ($missing -join ', ')) }
""";

    private const string PreflightScript = """
$ErrorActionPreference = 'Stop'
$ok4 = $false
$ok6 = $false
foreach ($i in 1..8) {
    try { if (Resolve-DnsName -Name 'chatgpt.com' -Server '127.0.0.1' -DnsOnly -ErrorAction Stop) { $ok4 = $true } } catch {}
    try { if (Resolve-DnsName -Name 'chatgpt.com' -Server '::1' -DnsOnly -ErrorAction Stop) { $ok6 = $true } } catch {}
    if ($ok4 -and $ok6) { break }
    Start-Sleep -Milliseconds 500
}
if (-not $ok4 -or -not $ok6) { throw "Локальный DoH DNS не прошёл проверку (IPv4=$ok4, IPv6=$ok6)." }
""";

    private const string VerifySystemDnsScript = """
$ErrorActionPreference = 'Stop'
Clear-DnsClientCache
$r = Resolve-DnsName -Name 'chatgpt.com' -DnsOnly -ErrorAction Stop
if (-not $r) { throw 'Системный DNS не вернул ответ после переключения на локальный DoH.' }
""";

    internal void Enable(Action<string> log)
    {
        if (active) return;
        Directory.CreateDirectory(root);
        string exe = Path.Combine(AppContext.BaseDirectory, "dns", "dnsproxy.exe");
        if (!File.Exists(exe)) throw new FileNotFoundException("В сборке отсутствует dns\\dnsproxy.exe. Распакуйте ZIP полностью.", exe);
        if (File.Exists(BackupPath))
        {
            log("Найдена резервная копия DNS от предыдущего запуска. Восстанавливаю прежние настройки…");
            RunPowerShell(RestoreScript, BackupPath);
        }

        proxy = new Process
        {
            StartInfo = new ProcessStartInfo { FileName=exe, WorkingDirectory=Path.GetDirectoryName(exe)!, UseShellExecute=false, RedirectStandardOutput=true, RedirectStandardError=true, CreateNoWindow=true },
            EnableRaisingEvents = true
        };
        proxy.OutputDataReceived += (_, _) => { };
        proxy.ErrorDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) log("dnsproxy: " + e.Data); };
        foreach (string arg in new[] { "-l","127.0.0.1","-l","::1","-p","53","-u","https://cloudflare-dns.com/dns-query","-b","1.1.1.1:53","-u","https://dns.google/dns-query","-b","8.8.8.8:53","--upstream-mode=parallel","--cache" })
            proxy.StartInfo.ArgumentList.Add(arg);

        try
        {
            proxy.Start();
            proxy.BeginOutputReadLine();
            proxy.BeginErrorReadLine();
            if (proxy.WaitForExit(700)) throw new InvalidOperationException("dnsproxy.exe завершился сразу после запуска. Возможно, порт 53 занят другим DNS-сервисом.");
            RunPowerShell(PreflightScript, BackupPath);
            RunPowerShell(SaveAndSwitchScript, BackupPath);
            RunPowerShell(VerifySystemDnsScript, BackupPath);
            active = true;
            log("Локальный DNS-прокси работает: Cloudflare + Google DoH, кэш включён. IPv4/IPv6 проверены; системный DNS переключён на loopback.");
        }
        catch
        {
            try { if (File.Exists(BackupPath)) RunPowerShell(RestoreScript, BackupPath); } catch { }
            StopProxy();
            throw;
        }
    }

    internal void Disable(Action<string> log)
    {
        Exception? restoreError = null;
        if (File.Exists(BackupPath))
        {
            try { RunPowerShell(RestoreScript, BackupPath); } catch (Exception ex) { restoreError = ex; }
        }
        StopProxy();
        active = false;
        if (restoreError != null) throw new InvalidOperationException("Не удалось восстановить исходные DNS-серверы. Резервная копия сохранена: " + BackupPath + ". " + restoreError.Message, restoreError);
        log("Исходные DNS-серверы восстановлены; локальный DNS-прокси остановлен.");
    }

    private void StopProxy()
    {
        try { if (proxy is { HasExited: false }) { proxy.Kill(true); proxy.WaitForExit(5000); } }
        catch { }
        finally { proxy?.Dispose(); proxy = null; }
    }

    private static void RunPowerShell(string script, string backupPath)
    {
        string temp = Path.Combine(Path.GetTempPath(), "NetPilot-Dns-" + Guid.NewGuid().ToString("N") + ".ps1");
        try
        {
            File.WriteAllText(temp, "$BackupPath = '" + backupPath.Replace("'", "''") + "'" + Environment.NewLine + script, new UTF8Encoding(true));
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo { FileName=Path.Combine(Environment.SystemDirectory,"WindowsPowerShell","v1.0","powershell.exe"), UseShellExecute=false, RedirectStandardOutput=true, RedirectStandardError=true, CreateNoWindow=true }
            };
            foreach (string arg in new[] { "-NoProfile","-NonInteractive","-ExecutionPolicy","Bypass","-File",temp }) process.StartInfo.ArgumentList.Add(arg);
            process.Start();
            string stdout = process.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            if (!process.WaitForExit(30000)) { process.Kill(true); throw new TimeoutException("Настройка DNS превысила лимит времени."); }
            if (process.ExitCode != 0) throw new InvalidOperationException((stdout + Environment.NewLine + stderr).Trim());
        }
        finally { try { File.Delete(temp); } catch { } }
    }
}
