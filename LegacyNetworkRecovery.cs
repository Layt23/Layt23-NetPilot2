using System.Diagnostics;
using System.Text;

namespace NetPilot;

internal static class LegacyNetworkRecovery
{
    private const string RestoreDnsScript = """
$ErrorActionPreference = 'Stop'
$root = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'NetPilot'
$backupPath = Join-Path $root 'dns-backup.json'
if (Test-Path -LiteralPath $backupPath) {
    $backup = Get-Content -LiteralPath $backupPath -Raw | ConvertFrom-Json
    foreach ($entry in @($backup)) {
        $adapter = Get-NetAdapter -IncludeHidden | Where-Object { $_.ifIndex -eq [int]$entry.InterfaceIndex } | Select-Object -First 1
        if (-not $adapter) { continue }
        $current = @(Get-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -ErrorAction Stop | ForEach-Object { $_.ServerAddresses })
        $usesLoopback = ($current -contains '127.0.0.1') -or ($current -contains '::1')
        if (-not $usesLoopback) { continue }
        $addresses = @($entry.ServerAddresses)
        if ($addresses.Count -eq 0) {
            Set-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -ResetServerAddresses -ErrorAction Stop
        } else {
            Set-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -ServerAddresses $addresses -ErrorAction Stop
        }
    }
    Clear-DnsClientCache
    Remove-Item -LiteralPath $backupPath -Force
    Get-CimInstance Win32_Process | Where-Object {
        $_.Name -ieq 'dnsproxy.exe' -and
        $_.CommandLine -match 'cloudflare-dns\.com/dns-query' -and
        $_.CommandLine -match '127\.0\.0\.1'
    } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Write-Output 'Восстановлены прежние DNS-настройки NetPilot; локальный DNS-прокси остановлен.'
}
""";

    private const string RestoreProxyScript = """
$ErrorActionPreference = 'Stop'
$root = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'NetPilot'
$backupPath = Join-Path $root 'proxy-backup.json'
$pacPath = Join-Path $root 'ai-split.pac'
if (Test-Path -LiteralPath $backupPath) {
    $backup = Get-Content -LiteralPath $backupPath -Raw | ConvertFrom-Json
    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('Software\Microsoft\Windows\CurrentVersion\Internet Settings')
    $current = [string]$key.GetValue('AutoConfigURL', '')
    if ($current -match '^http://127\.0\.0\.1:\d+/ai\.pac$') {
        if ($null -eq $backup.AutoConfigUrl) { $key.DeleteValue('AutoConfigURL', $false) } else { $key.SetValue('AutoConfigURL', [string]$backup.AutoConfigUrl, [Microsoft.Win32.RegistryValueKind]::String) }
        if ($null -eq $backup.AutoDetect) { $key.DeleteValue('AutoDetect', $false) } else { $key.SetValue('AutoDetect', [int]$backup.AutoDetect, [Microsoft.Win32.RegistryValueKind]::DWord) }
        if ($null -eq $backup.ProxyEnable) { $key.DeleteValue('ProxyEnable', $false) } else { $key.SetValue('ProxyEnable', [int]$backup.ProxyEnable, [Microsoft.Win32.RegistryValueKind]::DWord) }
        if ($null -eq $backup.ProxyServer) { $key.DeleteValue('ProxyServer', $false) } else { $key.SetValue('ProxyServer', [string]$backup.ProxyServer, [Microsoft.Win32.RegistryValueKind]::String) }
        if ($null -eq $backup.ProxyOverride) { $key.DeleteValue('ProxyOverride', $false) } else { $key.SetValue('ProxyOverride', [string]$backup.ProxyOverride, [Microsoft.Win32.RegistryValueKind]::String) }
        Add-Type -TypeDefinition 'using System; using System.Runtime.InteropServices; public static class NetPilotWinInet { [DllImport("wininet.dll", SetLastError=true)] public static extern bool InternetSetOption(IntPtr h, int o, IntPtr b, int l); }'
        [NetPilotWinInet]::InternetSetOption([IntPtr]::Zero, 39, [IntPtr]::Zero, 0) | Out-Null
        [NetPilotWinInet]::InternetSetOption([IntPtr]::Zero, 37, [IntPtr]::Zero, 0) | Out-Null
        Write-Output 'Восстановлены прежние системные настройки прокси Windows.'
    } else {
        Write-Output 'Системный прокси уже изменён пользователем или другой программой; текущие настройки не затронуты.'
    }
    $key.Dispose()
    Remove-Item -LiteralPath $backupPath -Force
    if (Test-Path -LiteralPath $pacPath) { Remove-Item -LiteralPath $pacPath -Force }
}
""";

    internal static IReadOnlyList<string> Restore()
    {
        var messages = new List<string>();
        try
        {
            string dns = RunPowerShell(RestoreDnsScript);
            if (!string.IsNullOrWhiteSpace(dns)) messages.Add(dns.Trim());
        }
        catch (Exception ex)
        {
            messages.Add("Не удалось автоматически восстановить DNS предыдущей версии NetPilot: " + ex.Message);
        }

        try
        {
            string proxy = RunPowerShell(RestoreProxyScript);
            if (!string.IsNullOrWhiteSpace(proxy)) messages.Add(proxy.Trim());
        }
        catch (Exception ex)
        {
            messages.Add("Не удалось автоматически восстановить прокси предыдущей версии NetPilot: " + ex.Message);
        }

        messages.Add("WARP, PAC-маршрутизация и принудительный DoH в этой версии отсутствуют.");
        return messages;
    }

    private static string RunPowerShell(string script)
    {
        string temp = Path.Combine(Path.GetTempPath(), "NetPilot-Recovery-" + Guid.NewGuid().ToString("N") + ".ps1");
        try
        {
            File.WriteAllText(temp, script, new UTF8Encoding(true));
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
            foreach (string arg in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", temp })
                process.StartInfo.ArgumentList.Add(arg);
            process.Start();
            string stdout = process.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            if (!process.WaitForExit(20000))
            {
                process.Kill(true);
                throw new TimeoutException("Восстановление сетевых настроек превысило 20 секунд.");
            }
            if (process.ExitCode != 0) throw new InvalidOperationException((stdout + Environment.NewLine + stderr).Trim());
            return stdout.Trim();
        }
        finally
        {
            try { File.Delete(temp); } catch { }
        }
    }
}
