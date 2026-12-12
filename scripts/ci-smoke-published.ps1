# TA4 (E48): the published trigger and the diagnose command against the real app, on the CI runner.
# Replaces the manual scripts pr-7-canal-1, pr-7-canal-2, t9a, t9b and t9d (docs/testes).
#   1. The trigger (NativeAOT) exits 0 and is quick when the app is closed (P3, ADR 0002).
#   2. With the app open: "start" and "end" exit 0 inside the budget and the app answers both.
#   3. "--diagnose" on a sample Sunshine log: writes the package, hides user, PC and IP, stays small.
#   4. TA4b: with a Playnite folder of pretend, a Windows event and a frozen game record, the package has the
#      Playnite, state and Windows sections (replaces t9b and t9d). Needs an administrator for the event.
# It writes under %LOCALAPPDATA%\SunshineHelper: only run it on a disposable machine (the CI runner).
param(
    [string]$TriggerExe,
    [string]$AppExe,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
if (-not $env:CI -and -not $Force) { throw 'Only on the CI runner (it writes the app data). Use -Force on a throwaway machine.' }

$data = Join-Path $env:LOCALAPPDATA 'SunshineHelper'
$appLog = Join-Path $data 'logs\app.log'
$packages = Join-Path $data 'diagnosticos'
$settingsPath = Join-Path $data 'settings.json'
$budgetSeconds = 55

function Assert-That([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
    Write-Host "ok: $Message"
}

function Invoke-Trigger([string]$Verb, [hashtable]$Environment = @{}) {
    foreach ($name in $Environment.Keys) { Set-Item "env:$name" $Environment[$name] }
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    # A native program that ends: PowerShell waits for it and keeps its exit code.
    & $TriggerExe $Verb
    $code = $LASTEXITCODE
    $watch.Stop()
    foreach ($name in $Environment.Keys) { Remove-Item "env:$name" -ErrorAction SilentlyContinue }
    [pscustomobject]@{ Code = $code; Seconds = $watch.Elapsed.TotalSeconds }
}

function Get-AppLog { if (Test-Path $appLog) { Get-Content $appLog -Raw } else { '' } }

# Lists the pipe names without opening one: Test-Path on \\.\pipe\<name> connects to the app's listening
# instance and closes it, which can make the next trigger miss it (D-CI-START-SEM-RESPOSTA).
function Test-AppPipe { [System.IO.Directory]::GetFiles('\\.\pipe\') -contains '\\.\pipe\SunshineHelper.v1' }

# On a failure, the channel lines of the app log say whether the request arrived at all.
function Show-ChannelLog {
    Get-AppLog -split "`n" | Where-Object { $_ -match 'channel|pipe' } | Select-Object -Last 20 | ForEach-Object { Write-Host "app.log: $_" }
}

# --- 1. The app is closed: the trigger gives up fast and still exits 0 ---------------------------
foreach ($verb in 'start', 'end') {
    $run = Invoke-Trigger $verb
    Assert-That ($run.Code -eq 0) "trigger '$verb' with the app closed exits 0"
    Assert-That ($run.Seconds -lt 8) "trigger '$verb' with the app closed gives up fast ($([int]$run.Seconds) s, limit 8)"
}

# --- 2. The app is open --------------------------------------------------------------------------
# The log may already hold lines of earlier scenarios: only what this run writes counts (D-CI-START-SEM-RESPOSTA).
$logStart = "$(Get-AppLog)".Length
$app = Start-Process $AppExe -ArgumentList '--minimized' -PassThru
$null = $app.Handle
try {
    $deadline = (Get-Date).AddSeconds(40)
    while (-not (Test-AppPipe)) {
        if ((Get-Date) -gt $deadline) { throw 'The app never opened its pipe (SunshineHelper.v1).' }
        if ($app.HasExited) { throw "The app exited with code $($app.ExitCode) before opening its pipe." }
        Start-Sleep -Milliseconds 500
    }
    Write-Host 'ok: the app is listening'

    $clientEnv = @{ SUNSHINE_CLIENT_NAME = 'CI-Tablet'; SUNSHINE_CLIENT_WIDTH = '1920'; SUNSHINE_CLIENT_HEIGHT = '1080'; SUNSHINE_CLIENT_FPS = '60' }
    $start = Invoke-Trigger 'start' $clientEnv
    Assert-That ($start.Code -eq 0) "trigger 'start' exits 0 ($($start.Seconds.ToString('0.0')) s)"
    Assert-That ($start.Seconds -lt $budgetSeconds) "trigger 'start' is inside the ceiling of $budgetSeconds s (P3)"
    $end = Invoke-Trigger 'end'
    Assert-That ($end.Code -eq 0) "trigger 'end' exits 0 ($($end.Seconds.ToString('0.0')) s)"
    Assert-That ($end.Seconds -lt $budgetSeconds) "trigger 'end' is inside the ceiling of $budgetSeconds s (P3)"

    # The log is written in batches: give it a moment.
    $log = ''
    for ($i = 0; $i -lt 20; $i++) {
        $log = "$(Get-AppLog)"
        $log = $log.Substring([Math]::Min($logStart, $log.Length))
        if ($log.Contains("request answered: op 'session-start'") -and $log.Contains("request answered: op 'session-end'")) { break }
        Start-Sleep -Milliseconds 500
    }
    if (-not $log.Contains("request answered: op 'session-start'")) { Show-ChannelLog }
    Assert-That ($log.Contains("request answered: op 'session-start'")) "the app answered 'session-start'"
    Assert-That ($log.Contains("request answered: op 'session-end'")) "the app answered 'session-end'"

    # An unknown verb and no verb: nothing happens, still 0.
    foreach ($verb in 'nope', '') {
        & $TriggerExe $verb
        Assert-That ($LASTEXITCODE -eq 0) "trigger with verb '$verb' exits 0"
    }

    # --- 3. The diagnose command, while the app is still open (it is read-only) ------------------
    # A fresh machine has no settings.json yet (the app keeps defaults in memory): only schemaVersion is required.
    if (-not (Test-Path $settingsPath)) { New-Item -ItemType Directory -Path $data -Force | Out-Null; '{ "schemaVersion": 2 }' | Set-Content $settingsPath -Encoding utf8 }
    $user = $env:USERNAME
    $machine = $env:COMPUTERNAME
    $tempRoot = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { $env:TEMP }
    $sunshineFolder = Join-Path $tempRoot 'sunshine-sample\config'
    New-Item -ItemType Directory -Path $sunshineFolder -Force | Out-Null
    $stamp = (Get-Date).AddSeconds(-20).ToString('yyyy-MM-dd HH:mm:ss.fff')
    @(
        "[$stamp]: Info: CLIENT CONNECTED",
        "[$stamp]: Info: Executing Do Cmd: [C:\Users\$user\AppData\Local\SunshineHelper\SunshineHelper.Trigger.exe start]",
        "[$stamp]: Info: Client at 192.168.1.77:47998 asked for 1920x1080 on $machine",
        "[$stamp]: Info: Configuration: min_log_level = 2"
    ) | Set-Content (Join-Path $sunshineFolder 'sunshine.log') -Encoding utf8
    $settings = Get-Content $settingsPath -Raw | ConvertFrom-Json
    $settings | Add-Member -NotePropertyName sunshineLogPath -NotePropertyValue (Join-Path $sunshineFolder 'sunshine.log') -Force
    $settings | ConvertTo-Json -Depth 30 | Set-Content $settingsPath -Encoding utf8

    $printed = (& $AppExe --diagnose | Out-String).Trim()
    Assert-That ($LASTEXITCODE -eq 0) "'--diagnose' exits 0"
    Assert-That ($printed -match 'diagnosticos\\diagnostico-\d{8}-\d{4}\.md$') "'--diagnose' prints the package path ($printed)"
    Assert-That (Test-Path $printed) 'the package file exists'
    Assert-That (-not $app.HasExited) 'the app in the tray keeps running'

    $text = Get-Content $printed -Raw
    foreach ($section in '1 · Summary', '2 · ', '3 · Timeline', '5 · ', '6 · Collection warnings') {
        Assert-That ($text.Contains($section)) "the package has the section '$section'"
    }
    Assert-That $text.Contains('--diagnose (last session)') 'the header says it covers the last session'
    Assert-That ($text.Contains('· sunshine ·')) 'the timeline has Sunshine lines'
    Assert-That ($text.Contains('· app ·')) 'the timeline has app lines'
    Assert-That ((Get-Item $printed).Length -lt 200KB) 'the package is smaller than 200 KB'
    # Privacy (P11): none of the three survives, and the placeholders took their place.
    Assert-That (-not $text.Contains('192.168.1.77')) 'the IP of the phone is hidden'
    Assert-That (-not $text.Contains($user)) 'the Windows user name is hidden'
    Assert-That (-not $text.Contains($machine)) 'the PC name is hidden'
    Assert-That ($text.Contains('<ip>') -and $text.Contains('<user>') -and $text.Contains('<pc>')) 'the placeholders <ip>, <user> and <pc> are in the package'

    $hours = (& $AppExe --diagnose --horas 24 | Out-String).Trim()
    Assert-That ($hours -match 'diagnostico-\d{8}-\d{4}\.md$') "'--diagnose --horas 24' writes a package"
    Assert-That ((Get-Content $hours -Raw).Contains('--diagnose (--horas 24)')) 'the header names the --horas window'

    $count = @(Get-ChildItem $packages -Filter 'diagnostico-*.md').Count
    $bad = (& $AppExe --diagnose --horas 0 2>&1 | Out-String)
    Assert-That ($bad.Contains('--horas needs a whole number from 1 to')) "'--horas 0' says what is wrong"
    Assert-That (@(Get-ChildItem $packages -Filter 'diagnostico-*.md').Count -eq $count) "'--horas 0' creates no package"

    # --- 4. TA4b (T9b, T9d): Playnite, state and Windows events in the package -------------------------------
    # A Playnite data folder of pretend, a Windows Application event that names Playnite, and a frozen game.
    $playnite = Join-Path $tempRoot 'playnite-sample'
    New-Item -ItemType Directory -Path (Join-Path $playnite 'Extensions\FakeExt') -Force | Out-Null
    Copy-Item "$env:SystemRoot\System32\kernel32.dll" (Join-Path $playnite 'Playnite.dll') -Force
    '{ "StartInFullscreen": true, "Theme": "Nova_X_0a95b7a3-1111-2222-3333-444455556666" }' | Set-Content (Join-Path $playnite 'config.json') -Encoding utf8
    '{ "Theme": "Harmony_0a95b7a3-1111-2222-3333-444455556666" }' | Set-Content (Join-Path $playnite 'fullscreenConfig.json') -Encoding utf8
    "Name: FakeExt`nVersion: 1.2" | Set-Content (Join-Path $playnite 'Extensions\FakeExt\extension.yaml') -Encoding utf8
    $playniteTime = (Get-Date).AddSeconds(-30).ToString('dd-MM HH:mm:ss.fff', [cultureinfo]::InvariantCulture)
    @(
        "$playniteTime|INFO |App:started",
        "$playniteTime|WARN |Library:could not read C:\Users\$user\Games for someone@example.com",
        "$playniteTime|ERROR |Games:failed to start the fake library"
    ) | Set-Content (Join-Path $playnite 'playnite.log') -Encoding utf8
    '' | Set-Content (Join-Path $playnite 'extensions.log') -Encoding utf8
    $settings = Get-Content $settingsPath -Raw | ConvertFrom-Json
    $settings | Add-Member -NotePropertyName playnite -NotePropertyValue ([pscustomobject]@{ folder = $playnite }) -Force
    $settings | ConvertTo-Json -Depth 30 | Set-Content $settingsPath -Encoding utf8
    # Windows lets an administrator write to the Application log with a source that already exists.
    [System.Diagnostics.EventLog]::WriteEntry('Application Error', "Playnite.FullscreenApp.exe`nfake crash written by the CI", [System.Diagnostics.EventLogEntryType]::Error, 1000)

    $pausedPath = Join-Path $data 'state\paused.json'
    Remove-Item $pausedPath -ErrorAction SilentlyContinue
    $printed = (& $AppExe --diagnose | Out-String).Trim()
    $text = Get-Content $printed -Raw
    $summary = $text.Substring($text.IndexOf('## 1 '), $text.IndexOf('## 2 ') - $text.IndexOf('## 1 '))
    foreach ($source in '- app: ', '- sunshine: ', '- playnite: ') {
        Assert-That ($summary.Contains($source)) "the Summary lists '$source'"
    }
    Assert-That ($text.Contains('--diagnose (last session)')) 'the header covers the last session'
    Assert-That ($text.Contains('· playnite ·')) 'the timeline has Playnite lines'
    Assert-That ($text.Contains('failed to start the fake library')) 'the Playnite error reaches the timeline'
    Assert-That ($text -match 'playnite version: \d+\.\d+') 'section 2 has the Playnite version'
    Assert-That ($text.Contains('playnite starts in fullscreen: yes · desktop theme: Nova_X · fullscreen theme: Harmony')) 'section 2 has the mode and the themes (without their ids)'
    Assert-That ($text.Contains('FakeExt 1.2')) 'section 2 has the extensions'
    Assert-That ($text.Contains('session: nothing pending')) 'section 5 says nothing is pending'
    Assert-That ($text.Contains('pause: no frozen game')) 'section 5 says no game is frozen'
    Assert-That ($text -match 'Windows event logs: [1-9]\d* relevant events') 'section 2 counts the Windows events (the one the CI wrote)'
    # The system facts (t9b): the lines that are always there, and nothing the package failed to read.
    Assert-That ($text.Contains('XInput controllers connected now:')) 'section 2 has the controller line'
    Assert-That ($text.Contains('ViGEmBus driver:')) 'section 2 has the virtual gamepad driver line'
    Assert-That ($text.Contains('process: SunshineHelper (PID')) 'section 5 lists the app in the tray among the processes'
    Assert-That (-not ($text -match 'monitors could not be read|GPU could not be read|ViGEmBus driver could not be read|processes could not be read')) 'the system facts were all read'
    Assert-That ($text.Contains('Application Error 1000')) 'the Windows event reaches the timeline'
    Assert-That (-not ($text -match 'event log could not be read')) 'no Windows event log failed to be read'
    Assert-That (-not ($text -match 'Playnite folder not found|playnite\.log is missing|extensions\.log is missing')) 'no Playnite source is reported missing'
    foreach ($secret in 'someone@example.com', '192.168', $user, $machine) {
        Assert-That (-not $text.Contains($secret)) "the package hides a secret of $($secret.Length) characters"
    }
    Assert-That ((Get-Item $printed).Length -lt 200KB) 'the package with Playnite and events is smaller than 200 KB'

    # A frozen game: the record is there, so the package names it (and nothing is unfrozen by reading it).
    $paused = @{ processId = 4242; name = 'Fake Game'; startedAt = (Get-Date).AddMinutes(-5).ToString('o'); pausedAt = (Get-Date).AddMinutes(-1).ToString('o'); elevated = $false } | ConvertTo-Json
    New-Item -ItemType Directory -Path (Split-Path $pausedPath) -Force | Out-Null
    Set-Content $pausedPath $paused -Encoding utf8
    try {
        $printed = (& $AppExe --diagnose | Out-String).Trim()
        $frozen = Get-Content $printed -Raw
        if (-not $frozen.Contains('pause: Fake Game (PID 4242) frozen since')) {
            Write-Host ('paused.json still there: ' + (Test-Path $pausedPath))
            $frozen -split "`n" | Where-Object { $_ -match 'pause:|paused\.json' } | ForEach-Object { Write-Host "package: $_" }
        }
        Assert-That ($frozen.Contains('pause: Fake Game (PID 4242) frozen since')) 'with a frozen game, section 5 says its name and PID'
    }
    finally { Remove-Item $pausedPath -ErrorAction SilentlyContinue }
}
finally {
    if (-not $app.HasExited) { $app.Kill() }
}

# Every check above throws on failure; the last native command (--horas 0) leaves a non-zero code on purpose.
exit 0
