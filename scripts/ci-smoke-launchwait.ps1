# TA4b (F-7): the published gate (SunshineHelper.LaunchWait) against a Playnite of pretend, on the CI runner.
# Replaces steps 1, 3, 4 and 5 of the manual script f7-porteiro-reabre-playnite (docs/testes).
#   1. Switch on, Playnite open, no game, no desktop mode: the gate asks it to quit, starts it again, and ends
#      (exit 0) when it closes.
#   2. A game still running: nothing is closed ("GameRunning"). Desktop Playnite open: "DesktopOpen".
#   3. Switch off: "SwitchOff" and the behavior of before.
# What stays for the tablet: the real Playnite saving its data on --shutdown and showing again on the screen.
# It writes under %LOCALAPPDATA%\SunshineHelper: only run it on a disposable machine (the CI runner).
param(
    [string]$GateExe,
    [string]$FakePlayniteExe,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
if (-not $env:CI -and -not $Force) { throw 'Only on the CI runner (it writes the app data). Use -Force on a throwaway machine.' }

$data = Join-Path $env:LOCALAPPDATA 'SunshineHelper'
$appLog = Join-Path $data 'logs\app.log'
$settingsPath = Join-Path $data 'settings.json'
$recordPath = Join-Path $data 'playnite-game.json'
$tempRoot = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { $env:TEMP }
$work = Join-Path $tempRoot ('launchwait-' + [guid]::NewGuid().ToString('n'))
$fullscreenFolder = Join-Path $work 'fullscreen'
$desktopFolder = Join-Path $work 'desktop'
$fullscreen = Join-Path $fullscreenFolder 'Playnite.FullscreenApp.exe'
$name = "'Playnite.FullscreenApp.exe'"

function Assert-That([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
    Write-Host "ok: $Message"
}

function Set-Switch([bool]$On) {
    New-Item -ItemType Directory -Path $data -Force | Out-Null
    # The window-mode switch is on by default: written off here, so "desktop Playnite open" means nothing is closed.
    $flags = @{ 'launcher.restartOpenPlaynite' = $On; 'launcher.restartDesktopPlaynite' = $false }
    $json = @{ schemaVersion = 2; features = @{ flags = $flags } } | ConvertTo-Json -Depth 5
    Set-Content $settingsPath $json -Encoding utf8
}

# The log is written in batches: wait for the line, looking only at what came after $Mark.
function Get-LogSince([int]$Mark) {
    if (-not (Test-Path $appLog)) { return '' }
    $text = [IO.File]::ReadAllText($appLog)
    if ($text.Length -le $Mark) { return '' }
    return $text.Substring($Mark)
}

function Get-LogMark { if (Test-Path $appLog) { ([IO.File]::ReadAllText($appLog)).Length } else { 0 } }

function Wait-LogLine([int]$Mark, [string]$Text, [int]$Seconds = 40) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        if ((Get-LogSince $Mark).Contains($Text)) { return $true }
        Start-Sleep -Milliseconds 300
    }
    return $false
}

function Get-StartCount { $file = Join-Path $fullscreenFolder 'started.log'; if (Test-Path $file) { @(Get-Content $file).Count } else { 0 } }

function Wait-Until([scriptblock]$Condition, [int]$Seconds = 30) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) { if (& $Condition) { return $true }; Start-Sleep -Milliseconds 200 }
    return $false
}

# Only the pretend programs of this run (never a real Playnite on a machine that is not disposable).
function Stop-Ours { Get-Process -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($work, [StringComparison]::OrdinalIgnoreCase) } | Stop-Process -Force }

function Start-Gate { $p = Start-Process $GateExe -ArgumentList "`"$fullscreen`"" -PassThru; $null = $p.Handle; $p }

# Closes the pretend Playnite(s) the way the real one is closed, until the gate is over.
function Stop-AllUntilGateEnds($Gate, [string]$Exe) {
    $deadline = (Get-Date).AddSeconds(40)
    while (-not $Gate.HasExited -and (Get-Date) -lt $deadline) {
        & $Exe --shutdown
        Start-Sleep -Milliseconds 700
    }
    if (-not $Gate.HasExited) { $Gate.Kill(); throw 'The gate did not end after Playnite was closed.' }
    # The last --shutdown may have found nobody to answer it: it must not close the next Playnite on arrival.
    Remove-Item (Join-Path $fullscreenFolder 'shutdown.flag') -ErrorAction SilentlyContinue
}

$backup = if (Test-Path $settingsPath) { Get-Content $settingsPath -Raw } else { $null }
$helper = $null
try {
    New-Item -ItemType Directory -Path $fullscreenFolder, $desktopFolder -Force | Out-Null
    Copy-Item (Join-Path (Split-Path $FakePlayniteExe) '*') $fullscreenFolder -Recurse -Force
    # Desktop Playnite only has to exist as a process with that name: a copy of cmd.exe waiting on ping.
    Copy-Item "$env:SystemRoot\System32\cmd.exe" (Join-Path $desktopFolder 'Playnite.DesktopApp.exe')
    Remove-Item $recordPath -ErrorAction SilentlyContinue

    # --- 1. Switch on, Playnite open: it is closed, started again, and the gate ends when it closes -------
    Set-Switch $true
    $first = Start-Process $fullscreen -PassThru
    $null = $first.Handle
    Assert-That (Wait-Until { (Get-StartCount) -eq 1 }) 'the pretend Playnite is open'
    $mark = Get-LogMark
    $gate = Start-Gate
    Assert-That (Wait-LogLine $mark "an instance was already open: no") 'the gate started Playnite again'
    $log = Get-LogSince $mark
    Assert-That ($log.Contains("reopening ${name}: it closed in")) 'the log says it asked Playnite to quit and it closed'
    Assert-That ($first.WaitForExit(10000)) 'the first Playnite is gone'
    # The second start is written a moment after the first one is gone: wait for it instead of counting at once.
    Assert-That (Wait-Until { (Get-StartCount) -eq 2 } 10) 'Playnite was started a second time'
    Assert-That (-not $gate.HasExited) 'the gate keeps waiting while Playnite is open'
    Stop-AllUntilGateEnds $gate $fullscreen
    Assert-That ($gate.ExitCode -eq 0) 'closing Playnite ends the gate, which exits 0 (the stream would end)'
    Assert-That (Wait-LogLine $mark "ending (${name}): closed") 'the log says the gate ended because Playnite closed'

    # --- 2a. A game still running: nothing is closed ------------------------------------------------------
    $helper = Start-Process cmd.exe -ArgumentList '/c ping -n 100 127.0.0.1' -PassThru -WindowStyle Hidden
    $null = $helper.Handle
    $record = @{ schemaVersion = 1; name = 'Fake Game'; processId = $helper.Id; installDirectory = $work; startedAt = (Get-Date).ToUniversalTime().ToString('o') } | ConvertTo-Json
    Set-Content $recordPath $record -Encoding utf8
    $before = Start-Process $fullscreen -PassThru
    $null = $before.Handle
    $startsBefore = Get-StartCount
    $mark = Get-LogMark
    $gate = Start-Gate
    Assert-That (Wait-LogLine $mark "not reopening ${name}: GameRunning") 'with a game running, Playnite is not closed'
    Assert-That (-not $before.HasExited) 'the Playnite that was open is still open'
    Stop-AllUntilGateEnds $gate $fullscreen
    Remove-Item $recordPath -ErrorAction SilentlyContinue
    $helper.Kill(); $helper = $null
    Stop-Ours

    # --- 2b. Desktop Playnite open: nothing is closed ------------------------------------------------------
    $desktop = Start-Process (Join-Path $desktopFolder 'Playnite.DesktopApp.exe') -ArgumentList '/c ping -n 100 127.0.0.1' -PassThru -WindowStyle Hidden
    $null = $desktop.Handle
    $other = Start-Process $fullscreen -PassThru
    $null = $other.Handle
    Start-Sleep -Seconds 1
    $mark = Get-LogMark
    $gate = Start-Gate
    Assert-That (Wait-LogLine $mark "not reopening ${name}: DesktopOpen") 'with the desktop Playnite open, nothing is closed'
    Assert-That (-not $other.HasExited) 'the fullscreen Playnite that was open is still open'
    Stop-AllUntilGateEnds $gate $fullscreen
    $desktop.Kill()
    Stop-Ours

    # --- 3. Switch off: the behavior of before ---------------------------------------------------------------
    Set-Switch $false
    $off = Start-Process $fullscreen -PassThru
    $null = $off.Handle
    Start-Sleep -Seconds 1
    $mark = Get-LogMark
    $gate = Start-Gate
    Assert-That (Wait-LogLine $mark "not reopening ${name}: SwitchOff") 'with the switch off, Playnite is not closed'
    Assert-That (-not $off.HasExited) 'with the switch off, the Playnite that was open is untouched'
    Stop-AllUntilGateEnds $gate $fullscreen
}
finally {
    if ($helper -and -not $helper.HasExited) { $helper.Kill() }
    Stop-Ours
    Get-Process 'SunshineHelper.LaunchWait' -ErrorAction SilentlyContinue | Where-Object { $_.Id -eq $gate.Id } | Stop-Process -Force
    Remove-Item $recordPath -ErrorAction SilentlyContinue
    if ($null -ne $backup) { Set-Content $settingsPath $backup -Encoding utf8 -NoNewline } else { Remove-Item $settingsPath -ErrorAction SilentlyContinue }
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
exit 0
