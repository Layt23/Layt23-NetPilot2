using System.Diagnostics;

namespace NetPilot;

internal static class SelectiveDnsRouting
{
    private const string CleanupScript = @"
$ErrorActionPreference = 'Stop'
$comment = 'NetPilot-Selective-DoH-1.2.28'
$stateDir = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'NetPilot'
$stateFile = Join-Path $stateDir 'selective-doh-state.json'
Import-Module DnsClient -ErrorAction Stop
$rules = @(Get-DnsClientNrptRule -ErrorAction SilentlyContinue | Where-Object { $_.Comment -eq $comment })
foreach ($rule in $rules) {
    Remove-DnsClientNrptRule -Name $rule.Name -Force -ErrorAction Stop
}
if (Test-Path $stateFile) {
    $saved = @(Get-Content -Raw $stateFile | ConvertFrom-Json)
    foreach ($entry in $saved) {
        if ($entry.WasPresent) {
            Set-DnsClientDohServerAddress -ServerAddress $entry.ServerAddress -DohTemplate $entry.DohTemplate -AllowFallbackToUdp ([bool]$entry.AllowFallbackToUdp) -AutoUpgrade ([bool]$entry.AutoUpgrade) -ErrorAction Stop
        } else {
            Remove-DnsClientDohServerAddress -ServerAddress $entry.ServerAddress -ErrorAction SilentlyContinue
        }
    }
    Remove-Item $stateFile -Force
}
Clear-DnsClientCache -ErrorAction SilentlyContinue
Write-Output 'Старые выборочные DNS-правила NetPilot удалены; прежние DoH-настройки восстановлены.'
";

    private const string EnableScript = @"
$ErrorActionPreference = 'Stop'
Import-Module DnsClient -ErrorAction Stop
$stateDir = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'NetPilot'
$stateFile = Join-Path $stateDir 'selective-doh-state.json'
New-Item -ItemType Directory -Path $stateDir -Force | Out-Null
if (Test-Path $stateFile) { throw 'Найден файл незавершённой DNS-сессии. Перезапустите NetPilot для автоматического восстановления.' }

$servers = @(
    @{ Address = '1.1.1.1'; Template = 'https://cloudflare-dns.com/dns-query' },
    @{ Address = '8.8.8.8'; Template = 'https://dns.google/dns-query' }
)
$saved = @()
foreach ($server in $servers) {
    $existing = @(Get-DnsClientDohServerAddress -ServerAddress $server.Address -ErrorAction SilentlyContinue)
    if ($existing.Count -gt 0) {
        $old = $existing[0]
        $saved += [pscustomobject]@{
            ServerAddress = $server.Address
            WasPresent = $true
            DohTemplate = [string]$old.DohTemplate
            AllowFallbackToUdp = [bool]$old.AllowFallbackToUdp
            AutoUpgrade = [bool]$old.AutoUpgrade
        }
    } else {
        $saved += [pscustomobject]@{
            ServerAddress = $server.Address
            WasPresent = $false
            DohTemplate = ''
            AllowFallbackToUdp = $false
            AutoUpgrade = $false
        }
    }
}
$saved | ConvertTo-Json -Depth 4 | Set-Content -Path $stateFile -Encoding UTF8
try {
    foreach ($server in $servers) {
        $existing = @(Get-DnsClientDohServerAddress -ServerAddress $server.Address -ErrorAction SilentlyContinue)
        if ($existing.Count -gt 0) {
            Set-DnsClientDohServerAddress -ServerAddress $server.Address -DohTemplate $server.Template -AllowFallbackToUdp $false -AutoUpgrade $true -ErrorAction Stop
        } else {
            Add-DnsClientDohServerAddress -ServerAddress $server.Address -DohTemplate $server.Template -AllowFallbackToUdp $false -AutoUpgrade $true -ErrorAction Stop
        }
    }
    $namespaces = @(
        'chatgpt.com','openai.com','oaistatic.com','oaiusercontent.com','oaistatsig.com',
        'api.openai.com','auth.openai.com','ws.chatgpt.com','chat.openai.com','desktop.chat.openai.com',
        'cdn.openaimerge.com','cdn.platform.openai.com','workos.com','workoscdn.com','workos.imgix.net',
        'challenges.cloudflare.com','claude.ai','claude.com','anthropic.com','api.anthropic.com',
        'claudeusercontent.com','claudemcpcontent.com','gemini.google.com','geminiweb-pa.clients6.google.com',
        'geminiweb-pa.clients.google.com','generativelanguage.googleapis.com','cloudaicompanion.googleapis.com',
        'alkalimakersuite-pa.clients6.google.com','telegram.org','telegram.me','t.me','telegra.ph','web.telegram.org','api.telegram.org','core.telegram.org','telegram-cdn.org','tcdn.me','x.com','twitter.com','t.co','twimg.com','video.twimg.com','abs.twimg.com','pbs.twimg.com','api.twitter.com','upload.twitter.com','discord.com','discord.gg','discordapp.com',
        'discordapp.net','discord.media','discordcdn.com','discordstatus.com','discord.new','discord.gift'
    )
    Add-DnsClientNrptRule -Namespace $namespaces -NameServers @('1.1.1.1','8.8.8.8') -Comment 'NetPilot-Selective-DoH-1.2.28' -DisplayName 'NetPilot selective DoH for AI, Discord, Telegram and X' -PassThru -ErrorAction Stop | Out-Null
    Clear-DnsClientCache -ErrorAction SilentlyContinue
    Write-Output 'Для доменов ChatGPT, Claude, Gemini, Discord, Telegram и X включён DNS-over-HTTPS через Cloudflare и Google.'
    Write-Output 'DNS остальных доменов, DNS-серверы сетевых адаптеров и маршруты Windows не изменялись.'
} catch {
    $failure = $_
    $rules = @(Get-DnsClientNrptRule -ErrorAction SilentlyContinue | Where-Object { $_.Comment -eq 'NetPilot-Selective-DoH-1.2.28' })
    foreach ($rule in $rules) { Remove-DnsClientNrptRule -Name $rule.Name -Force -ErrorAction SilentlyContinue }
    $saved = @(Get-Content -Raw $stateFile | ConvertFrom-Json)
    foreach ($entry in $saved) {
        if ($entry.WasPresent) {
            Set-DnsClientDohServerAddress -ServerAddress $entry.ServerAddress -DohTemplate $entry.DohTemplate -AllowFallbackToUdp ([bool]$entry.AllowFallbackToUdp) -AutoUpgrade ([bool]$entry.AutoUpgrade) -ErrorAction SilentlyContinue
        } else {
            Remove-DnsClientDohServerAddress -ServerAddress $entry.ServerAddress -ErrorAction SilentlyContinue
        }
    }
    Remove-Item $stateFile -Force -ErrorAction SilentlyContinue
    throw $failure
}
";

    internal static IReadOnlyList<string> Recover() => Run(CleanupScript);
    internal static IReadOnlyList<string> Enable()
    {
        var messages = new List<string>();
        messages.AddRange(Run(CleanupScript));
        messages.AddRange(Run(EnableScript));
        return messages;
    }
    internal static IReadOnlyList<string> Disable() => Run(CleanupScript);

    private static IReadOnlyList<string> Run(string script)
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
        if (!process.WaitForExit(20000))
        {
            process.Kill(true);
            throw new TimeoutException("Настройка выборочного DNS не завершилась за 20 секунд.");
        }
        if (process.ExitCode != 0)
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(stderr) ? stdout : stderr.Trim());
        return stdout.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
    }
}
