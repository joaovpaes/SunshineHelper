# TA4 (E48): the published trigger and the diagnose command against the real app, on the CI runner.
# Replaces the manual scripts pr-7-canal-1, pr-7-canal-2, t9a, t9b and t9d (docs/testes).
#   1. The trigger (NativeAOT) exits 0 and is quick when the app is closed (P3, ADR 0002).
#   2. With the app open: "start" and "end" exit 0 inside the budget and the app answers both.
#   3. "--diagnose" on a sample Sunshine log: writes the package, hides user, PC and IP, stays small.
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

# --- 1. The app is closed: the trigger gives up fast and still exits 0 ---------------------------
foreach ($verb in 'start', 'end') {
    $run = Invoke-Trigger $verb
    Assert-That ($run.Code -eq 0) "trigger '$verb' with the app closed exits 0"
    Assert-That ($run.Seconds -lt 8) "trigger '$verb' with the app closed gives up fast ($([int]$run.Seconds) s, limit 8)"
}

# --- 2. The app is open --------------------------------------------------------------------------
$app = Start-Process $AppExe -ArgumentList '--minimized' -PassThru
$null = $app.Handle
try {
    $deadline = (Get-Date).AddSeconds(40)
    while (-not (Test-Path '\\.\pipe\SunshineHelper.v1')) {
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
        $log = Get-AppLog
        if ($log.Contains("request answered: op 'session-end'")) { break }
        Start-Sleep -Milliseconds 500
    }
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
}
finally {
    if (-not $app.HasExited) { $app.Kill() }
}

# Every check above throws on failure; the last native command (--horas 0) leaves a non-zero code on purpose.
exit 0
