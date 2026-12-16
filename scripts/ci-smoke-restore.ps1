# E48e (P2, ADR 0045): the PC comes back after the app dies in the middle of a stream, on the CI runner.
# Replaces the manual scripts pr-9b-bandeja-2 (passo 2), m25-tratador-global (passos 2 a 5) and the last step of
# adr0019-pr-i2-pausa-admin-1 (passo 3); the administrator game itself goes through GamePauseServiceTests.
#   1. Killed: the app (--ui-test --ui-test-stop hold) leaves a stream on and the fake game frozen, and is killed
#      like the Task Manager does. The game stays frozen and both records stay on disk; the app opened again
#      undoes the session and lets the game go by itself.
#   2. Fatal: the app (--ui-test --ui-test-stop fatal) throws on a thread of its own with the game frozen. Before
#      it dies it lets the game go and undoes the session ([9003] then [9005]); the next start finds nothing stuck.
#   3. Exit (E48f): the app (--ui-test --ui-test-stop exit) leaves through the tray's Exit with the overlay open
#      and the game frozen; the closing app lets the game go (adr0019-pr-i1-pausa-2 passo 5; q3 passo 3).
# The stream asks for nothing (a profile that leaves the screen alone): the runner's display is never touched.
# It writes under %LOCALAPPDATA%\SunshineHelper: only run it on a disposable machine (the CI runner).
param(
    [string]$AppExe,
    [string]$GameExe,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
if (-not $env:CI -and -not $Force) { throw 'Only on the CI runner (it writes the app data). Use -Force on a throwaway machine.' }

$data = Join-Path $env:LOCALAPPDATA 'SunshineHelper'
$appLog = Join-Path $data 'logs\app.log'
$result = Join-Path $data 'diagnosticos\ui-test.json'
$snapshot = Join-Path $data 'state\current-session.json'
$paused = Join-Path $data 'state\paused.json'
$gameName = [System.IO.Path]::GetFileNameWithoutExtension($GameExe)

function Assert-That([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
    Write-Host "ok: $Message"
}

function Wait-Until([scriptblock]$Condition, [int]$Seconds) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        if (& $Condition) { return $true }
        Start-Sleep -Milliseconds 250
    }
    return [bool](& $Condition)
}

# The log of this run only: everything after the line count taken before the app started.
function Get-NewLog([int]$From) {
    if (-not (Test-Path $appLog)) { return @() }
    @(Get-Content $appLog | Select-Object -Skip $From)
}

function Get-LogLength { if (Test-Path $appLog) { @(Get-Content $appLog).Count } else { 0 } }

function Get-Game { @(Get-Process $gameName -ErrorAction SilentlyContinue) | Select-Object -First 1 }

# Frozen means every thread waits because it was suspended (the same check the app's own scenario makes).
function Test-Frozen($Process) {
    $Process.Refresh()
    $threads = @($Process.Threads)
    $threads.Count -gt 0 -and @($threads | Where-Object { $_.ThreadState -ne 'Wait' -or $_.WaitReason -ne 'Suspended' }).Count -eq 0
}

function Test-Running($Process) {
    $Process.Refresh()
    @($Process.Threads | Where-Object { $_.ThreadState -eq 'Wait' -and $_.WaitReason -eq 'Suspended' }).Count -eq 0
}

# Starts the app on the scenario and waits until it says the game is frozen and the stream is on.
function Start-FrozenStream([string]$Stop) {
    Remove-Item $result -ErrorAction SilentlyContinue
    $app = Start-Process $AppExe -ArgumentList '--minimized', '--ui-test', "`"$GameExe`"", '--ui-test-stop', $Stop -PassThru
    $null = $app.Handle
    Assert-That (Wait-Until { Test-Path $result } 60) "the app ($Stop) wrote its scenario result"
    $json = Get-Content $result -Raw
    Write-Host $json
    Assert-That (($json | ConvertFrom-Json).passed) "the app ($Stop) left the stream on and the game frozen"
    $app
}

function Stop-Leftovers {
    Get-Process SunshineHelper, $gameName -ErrorAction SilentlyContinue | Stop-Process -Force
    Remove-Item $snapshot, $paused -ErrorAction SilentlyContinue
}

# Opens the app the normal way and waits for its pipe, the sign that the startup recovery is over.
function Start-AppNormally {
    $app = Start-Process $AppExe -ArgumentList '--minimized' -PassThru
    $null = $app.Handle
    $open = Wait-Until { Test-Path '\\.\pipe\SunshineHelper.v1' } 40
    Assert-That $open 'the app opened again and is listening'
    $app
}

Stop-Leftovers
try {
    # --- 1. Killed in the middle of a stream (pr-9b-bandeja-2 passo 2; i2-pausa-admin-1 passo 3) ----------
    $before = Get-LogLength
    $app = Start-FrozenStream 'hold'
    $game = Get-Game
    Assert-That ($null -ne $game) 'the fake game is running'
    Stop-Process -Id $app.Id -Force
    $app.WaitForExit()
    Start-Sleep -Seconds 1
    Assert-That (Test-Frozen $game) 'killed: the game is still frozen (nobody let it go)'
    Assert-That (Test-Path $snapshot) 'killed: the session snapshot is still on disk'
    Assert-That (Test-Path $paused) 'killed: the paused game record is still on disk'

    $before = Get-LogLength
    $app = Start-AppNormally
    Assert-That (Wait-Until { Test-Running $game } 10) 'reopened: the game runs again'
    Assert-That (Wait-Until { -not (Test-Path $paused) } 10) 'reopened: the paused game record is gone'
    Assert-That (Wait-Until { -not (Test-Path $snapshot) } 10) 'reopened: the session snapshot is gone'
    Assert-That (Wait-Until { @(Get-NewLog $before | Where-Object { $_ -match 'restore start:' }).Count -gt 0 } 10) "reopened: the log has 'restore start:'"
    Stop-Process -Id $app.Id -Force
    $app.WaitForExit()
    Stop-Leftovers

    # --- 2. Fatal error in the middle of a stream (m25 passos 3 e 4) ---------------------------------
    $before = Get-LogLength
    $app = Start-FrozenStream 'fatal'
    $game = Get-Game
    Assert-That ($null -ne $game) 'the fake game is running'
    $exitWatch = [System.Diagnostics.Stopwatch]::StartNew()
    $wentDown = $app.WaitForExit(20000)
    if (-not $wentDown) {
        # D-CI-FATAL-NAO-SAI-20S: the log said the PC was put back, yet the process stayed. Say what holds it
        # and how long it really takes, so the next failure explains itself (the limit stays at 20 s).
        $app.Refresh()
        $others = @(Get-Process WerFault, WerFaultSecure, dotnet -ErrorAction SilentlyContinue | ForEach-Object { "$($_.ProcessName)#$($_.Id)" })
        Write-Host "fatal: still alive after 20 s; threads=$($app.Threads.Count); responding=$($app.Responding); others=[$($others -join ', ')]"
        $late = $app.WaitForExit(60000)
        Write-Host "fatal: left after $([int]$exitWatch.Elapsed.TotalSeconds) s (late exit: $late)"
    }
    else {
        Write-Host "fatal: left after $([int]$exitWatch.Elapsed.TotalSeconds) s"
    }
    Assert-That $wentDown 'fatal: the app went down within 20 s'
    Assert-That ($app.ExitCode -ne 0) "fatal: the app exited with an error code ($($app.ExitCode))"
    Assert-That (Test-Running $game) 'fatal: the game runs again'
    Assert-That (-not (Test-Path $snapshot)) 'fatal: the session was undone (no snapshot left)'
    Assert-That (-not (Test-Path $paused)) 'fatal: no paused game record left'
    $lines = Get-NewLog $before
    $fatalAt = [array]::FindIndex([string[]]$lines, [Predicate[string]] { param($l) $l -match '\[9003\]' })
    $doneAt = [array]::FindIndex([string[]]$lines, [Predicate[string]] { param($l) $l -match '\[9005\]' })
    Assert-That ($fatalAt -ge 0 -and $doneAt -gt $fatalAt) 'fatal: the log has [9003] and then [9005]'

    # m25 passo 4: the next start finds nothing stuck and the channel answers.
    $before = Get-LogLength
    $app = Start-AppNormally
    Assert-That (Wait-Until { @(Get-NewLog $before | Where-Object { $_ -match 'restore: no snapshot on disk' }).Count -gt 0 } 10) 'after the fatal error: the next start has nothing to undo'
    $log = Get-NewLog $before
    Assert-That (@($log | Where-Object { $_ -match 'restore start:' }).Count -eq 0) 'after the fatal error: no session was left stuck'
    Stop-Process -Id $app.Id -Force
    $app.WaitForExit()
    Stop-Leftovers

    # --- 3. Exit from the tray with the game frozen (i1-pausa-2 passo 5; q3-congelar-playnite passo 3) ----
    $before = Get-LogLength
    $app = Start-FrozenStream 'exit'
    $game = Get-Game
    Assert-That ($null -ne $game) 'the fake game is running'
    Assert-That ($app.WaitForExit(20000)) 'exit: the app closed within 20 s'
    Assert-That ($app.ExitCode -eq 0) "exit: the app closed clean ($($app.ExitCode))"
    Assert-That (Test-Running $game) 'exit: the game runs again'
    Assert-That (-not (Test-Path $paused)) 'exit: no paused game record left'
    $resumed = @(Get-NewLog $before | Where-Object { $_ -match "resumed '$([regex]::Escape($gameName))'" })
    Assert-That ($resumed.Count -gt 0) "exit: the log has 'resumed '<game>''"
}
catch {
    if (Test-Path $appLog) {
        Get-Content $appLog -Tail 40 | Where-Object { $_ -match 'restore|pause|crash|uitest' } | ForEach-Object { Write-Host $_ }
    }
    throw
}
finally {
    Stop-Leftovers
}
