using System.Diagnostics;
using System.Text;

namespace NetPilot;

internal sealed class DnsOverHttps
{
    private readonly string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NetPilot");
    private string BackupPath => Path.Combine(root, "dns-backup.json");
    private bool active;

    private const string EnableScript = """
$ErrorActionPreference = 'Stop'
Import-Module DnsClient -ErrorAction Stop
$adapters = @(Get-NetAdapter -Physical | Where-Object { $_.Status -eq 'Up' })
if ($adapters.Count -eq 0) { throw 'No active physical adapter.' }
if (!(Test-Path -LiteralPath $BackupPath)) {
    $backup = @()
    foreach ($adapter in $adapters) {
        foreach ($family in @('IPv4','IPv6')) {
            $entry = Get-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -AddressFamily $family -ErrorAction Stop
            $backup += [pscustomobject]@{ InterfaceIndex=[int]$adapter.ifIndex; InterfaceAlias=[string]$adapter.Name; AddressFamily=[string]$family; ServerAddresses=@($entry.ServerAddresses) }
        }
    }
    $backup | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $BackupPath -Encoding UTF8
    
}
$servers = @(
    @{ IP='1.1.1.1'; Template='https://cloudflare-dns.com/dns-query' },
    @{ IP='1.0.0.1'; Template='https://cloudflare-dns.com/dns-query' },
    @{ IP='8.8.8.8'; Template='https://dns.google/dns-query' },
    @{ IP='8.8.4.4'; Template='https://dns.google/dns-query' },
    @{ IP='2606:4700:4700::1111'; Template='https://cloudflare-dns.com/dns-query' },
    @{ IP='2606:4700:4700::1001'; Template='https://cloudflare-dns.com/dns-query' },
    @{ IP='2001:4860:4860::8888'; Template='https://dns.google/dns-query' },
    @{ IP='2001:4860:4860::8844'; Template='https://dns.google/dns-query' }
)
foreach ($server in $servers) {
    $known = Get-DnsClientDohServerAddress -ErrorAction SilentlyContinue | Where-Object { $_.ServerAddress -eq $server.IP }
    if ($known) {
        Set-DnsClientDohServerAddress -ServerAddress $server.IP -DohTemplate $server.Template -AutoUpgrade $true -AllowFallbackToUdp $false -ErrorAction Stop
    } else {
        Add-DnsClientDohServerAddress -ServerAddress $server.IP -DohTemplate $server.Template -AutoUpgrade $true -AllowFallbackToUdp $false -ErrorAction Stop
    }
}
foreach ($adapter in $adapters) {
    Set-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -AddressFamily IPv4 -ServerAddresses @('1.1.1.1','8.8.8.8') -ErrorAction Stop
    Set-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -AddressFamily IPv6 -ServerAddresses @('2606:4700:4700::1111','2001:4860:4860::8888') -ErrorAction Stop
}
Clear-DnsClientCache
Start-Sleep -Seconds 2
$resolved = $false
foreach ($domain in @('chatgpt.com','cloudflare-dns.com','google.com')) {
    try { Resolve-DnsName -Name $domain -DnsOnly -ErrorAction Stop | Out-Null; $resolved = $true } catch {}
}
if (-not $resolved) { throw 'DNS preflight failed.' }
""";

    private const string RestoreScript = """
$ErrorActionPreference = 'Stop'
Import-Module DnsClient -ErrorAction Stop
if (!(Test-Path -LiteralPath $BackupPath)) { exit 0 }
$backup = Get-Content -LiteralPath $BackupPath -Raw | ConvertFrom-Json
foreach ($entry in @($backup)) {
    $adapter = Get-NetAdapter -IncludeHidden | Where-Object { $_.ifIndex -eq [int]$entry.InterfaceIndex }
    if (-not $adapter) { $adapter = Get-NetAdapter -IncludeHidden | Where-Object { $_.Name -eq [string]$entry.InterfaceAlias } }
    if (-not $adapter) { Write-Warning "Adapter missing; skipping."; continue }
    $addresses = @($entry.ServerAddresses)
    if ($addresses.Count -eq 0) {
        Set-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -AddressFamily $entry.AddressFamily -ResetServerAddresses -ErrorAction Stop
    } else {
        Set-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -AddressFamily $entry.AddressFamily -ServerAddresses $addresses -ErrorAction Stop
    }
}
Clear-DnsClientCache
Remove-Item -LiteralPath $BackupPath -Force
""";

    internal void Enable(Action<string> log)
    {
        if (active) return;
        Directory.CreateDirectory(root);
        try { RunPowerShell(EnableScript, BackupPath); }
        catch
        {
            if (File.Exists(BackupPath)) { try { RunPowerShell(RestoreScript, BackupPath); } catch { } }
            throw;
        }
        active = true;
        log("DNS switched to DoH: Cloudflare + Google over IPv4/IPv6; plaintext UDP fallback disabled.");
    }

    internal void Disable(Action<string> log)
    {
        if (!File.Exists(BackupPath)) { active = false; return; }
        RunPowerShell(RestoreScript, BackupPath);
        active = false;
        log("Original DNS servers restored.");
    }

    private static void RunPowerShell(string script, string backupPath)
    {
        string temp = Path.Combine(Path.GetTempPath(), "NetPilot-Dns-" + Guid.NewGuid().ToString("N") + ".ps1");
        try
        {
            File.WriteAllText(temp, "$BackupPath = '" + backupPath.Replace("'", "''") + "'" + Environment.NewLine + script, new UTF8Encoding(true));
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"),
                    UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true
                }
            };
            foreach (string arg in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", temp })
                process.StartInfo.ArgumentList.Add(arg);
            process.Start();
            string stdout = process.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            if (!process.WaitForExit(30000)) { process.Kill(true); throw new TimeoutException("DNS configuration timed out."); }
            if (process.ExitCode != 0) throw new InvalidOperationException((stdout + Environment.NewLine + stderr).Trim());
        }
        finally { try { File.Delete(temp); } catch { } }
    }
}