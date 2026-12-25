# TA4b (F-7): the published gate (SunshineHelper.LaunchWait) against a Playnite of pretend, on the CI runner.
# Replaces steps 1, 3, 4 and 5 of the manual script f7-porteiro-reabre-playnite (docs/testes).
#   1. Playnite open, no game, no desktop mode: the gate asks it to quit, starts it again, and ends (exit 0) when it
#      closes.
#   2. A game still running: nothing is closed ("GameRunning").
#   3. A program opened in the stream holds it (CE3): inside a group like Sunshine's, the gate lists it and leaves after it.
#   4. The same when Playnite closes by itself: the gate tells the app, and does what it answers.
# Since PV13d the gate reads no switch: the cases with desktop Playnite open are in LaunchWaitServiceTests.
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
$recordPath = Join-Path $data 'playnite-game.json'
$tempRoot = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { $env:TEMP }
$work = Join-Path $tempRoot ('launchwait-' + [guid]::NewGuid().ToString('n'))
$fullscreenFolder = Join-Path $work 'fullscreen'
$fullscreen = Join-Path $fullscreenFolder 'Playnite.FullscreenApp.exe'
$name = "'Playnite.FullscreenApp.exe'"

function Assert-That([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
    Write-Host "ok: $Message"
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

# Opens the gate inside a group like Sunshine's, next to a program that stays: $script:gate and $script:helper. Returns the log mark.
function Start-GateInGroup {
    $job = [Smoke.Job]::CreateJobObjectW([IntPtr]::Zero, [IntPtr]::Zero)
    # It waits 2 s, to be in the group before it opens anything, and is gone when the gate is asked.
    $opener = Join-Path $work 'open.cmd'
    Set-Content $opener "@ping -n 3 127.0.0.1 >nul`r`n@start `"`" /b ping -n 120 127.0.0.1 >nul`r`n@start `"`" `"$GateExe`" `"$fullscreen`"" -Encoding ascii
    $mark = Get-LogMark
    $cmd = Start-Process cmd.exe -ArgumentList "/c `"$opener`"" -PassThru -WindowStyle Hidden
    Assert-That ([Smoke.Job]::AssignProcessToJobObject($job, $cmd.Handle)) 'the group is ready'
    Assert-That (Wait-LogLine $mark "started ${name}") 'the gate opened Playnite inside the group'
    $born = Get-CimInstance Win32_Process -Filter "ParentProcessId = $($cmd.Id)"
    $script:helper = Get-Process -Id ($born | Where-Object Name -eq 'PING.EXE').ProcessId
    $script:gate = Get-Process -Id ($born | Where-Object Name -eq 'SunshineHelper.LaunchWait.exe').ProcessId
    $null = $script:gate.Handle
    return $mark
}

$helper = $null
$playniteClosed = $null
try {
    New-Item -ItemType Directory -Path $fullscreenFolder -Force | Out-Null
    Copy-Item (Join-Path (Split-Path $FakePlayniteExe) '*') $fullscreenFolder -Recurse -Force
    Remove-Item $recordPath -ErrorAction SilentlyContinue

    # --- 1. Playnite open: it is closed, started again, and the gate ends when it closes ------------------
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

    # --- 2. A game still running: nothing is closed ------------------------------------------------------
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

    # --- 3. A program opened in the stream holds it: the gate says which one and leaves after it -----------
    Add-Type -Namespace Smoke -Name Job -MemberDefinition @'
[DllImport("kernel32.dll")] public static extern IntPtr CreateJobObjectW(IntPtr attributes, IntPtr name);
[DllImport("kernel32.dll")] public static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
'@
    $listPath = Join-Path $data 'stream-group.txt'
    Remove-Item $listPath -ErrorAction SilentlyContinue
    $mark = Start-GateInGroup
    $leaveLast = [Threading.EventWaitHandle]::OpenExisting('Local\SunshineHelper.LaunchWait.Release.LeaveLast')
    # With Playnite open the notice counts for nothing, so it is repeated until the gate answers.
    Assert-That (-not (Test-Path $listPath)) 'there is no list while Playnite is open'
    & $fullscreen --shutdown
    Assert-That (Wait-Until { $null = $leaveLast.Set(); Test-Path $listPath }) 'the gate wrote who holds the stream'
    Assert-That ((Get-Content $listPath) -contains "$($helper.Id)") 'the program opened in the stream is in the list'
    Assert-That (-not ((Get-Content $listPath) -contains "$($gate.Id)")) 'the gate itself is not'
    Assert-That (-not $gate.HasExited) 'the gate stays while the program is open'
    $helper.Kill(); $helper = $null
    Assert-That ($gate.WaitForExit(10000)) 'the gate leaves after the last program'
    Assert-That (Wait-LogLine $mark "ending (${name}): closed by the app; nobody is left") 'the log says nobody is left'
    Assert-That (-not (Test-Path $listPath)) 'the list was taken away'
    $leaveLast.Dispose()

    # --- 4. Playnite closes by itself: the gate tells the app, which takes care of what is left --------------
    $playniteClosed = [Threading.EventWaitHandle]::new($false, 'AutoReset', 'Local\SunshineHelper.LaunchWait.Release.PlayniteClosed')
    $mark = Start-GateInGroup
    Assert-That (-not $playniteClosed.WaitOne(0)) 'the app hears nothing while Playnite is open'
    & $fullscreen --shutdown
    Assert-That ($playniteClosed.WaitOne(30000)) 'the gate told the app that Playnite closed by itself'
    $leaveLast = [Threading.EventWaitHandle]::OpenExisting('Local\SunshineHelper.LaunchWait.Release.LeaveLast')
    $null = $leaveLast.Set()
    Assert-That (Wait-Until { Test-Path $listPath } 10) 'once the app answered, the gate wrote who holds the stream'
    Assert-That ((Get-Content $listPath) -contains "$($helper.Id)") 'the program opened in the stream is in the list again'
    Assert-That (-not $gate.HasExited) 'the gate stays while the program is open'
    $helper.Kill(); $helper = $null
    Assert-That ($gate.WaitForExit(10000)) 'the gate leaves after the last program'
    Assert-That (Wait-LogLine $mark "ending (${name}): closed; nobody is left") 'the log says it closed by itself and nobody is left'
    $leaveLast.Dispose()
}
finally {
    if ($helper -and -not $helper.HasExited) { $helper.Kill() }
    if ($playniteClosed) { $playniteClosed.Dispose() }
    Stop-Ours
    Get-Process 'SunshineHelper.LaunchWait' -ErrorAction SilentlyContinue | Where-Object { $_.Id -eq $gate.Id } | Stop-Process -Force
    Remove-Item $recordPath -ErrorAction SilentlyContinue
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
exit 0
