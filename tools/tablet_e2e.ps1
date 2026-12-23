# End-to-end test of the whole stream experience on the test tablet (AP4), with a timer per case and a PASS/FAIL report.
# Drives the tablet with tablet_adb.ps1 (virtual controller, Moonlight) and judges on the PC (tablet_pc_state.ps1).
# The person must leave the PC, the tablet and every other controller alone while it runs.
# The default list is planned for about 75 minutes: run it only after a preview is published, when the person asks. It never starts by itself: a window on
# the PC asks first (default "No"). To cancel: hold Ctrl+Shift+Q for 1 s on the PC's keyboard, or create the file
# %TEMP%\sunshinehelper-tablet\e2e-cancel; the script then ends the session, puts the PC back and reports what ran.
# Each run leaves a package in %TEMP%\sunshinehelper-tablet\e2e-<date>-<time>: see tablet_results.ps1 (EV1). It stays on
# this PC: app.log may have a game's title, and settings-before.json is a plain copy of the settings.
#
# Usage: powershell -File tools\tablet_e2e.ps1 [-Only lista,sessao,JR1] [-Rounds 10] [-List] [-DesktopFirst]
#   -DesktopFirst  Playnite in window mode is open before the stream; each quit must bring it back
#   controle  the "waiting for the controller" card and icon (I33)
#   animacao  the overlay slides in and out on Playnite's list (measured with tablet_watch.ps1)
#   lista   overlay on Playnite's list, the Adjust screen and every overlay function, with no game
#   sessao  pause, resume, quit and reconnect, with no game
#   JR1..   one reference game each: launch, Playnite deaf behind it, adjust, pause, back to Playnite, close, and leaving
#           from inside the game
#   janela  Playnite's "switch to window mode" must end the stream and leave window mode open
#   jogos   finds every reference game on Playnite's list and opens none (about 4 min). It also runs first, by itself,
#           whenever a game is going to be opened: one that is not found stops the test there
#   cortina  the proof of ADR 0034 (E23), never run by default: JR1 to JR4, -Rounds times each, connect, launch and close
#           with only the curtain, Playnite and the game on screen (tablet_front.ps1). About 2.5 min per round;
#           "cortina-JR2" runs one game only
# A game may also tell how to leave it from its own menu, for case 15: "quit":{"bar":[[39,39],[56,40]],
# "press":["down","down","a"],"confirm":["a"]}: "bar" are points (of the 96x54 screen print) that are white only on that
# menu; "a" is pressed only while they are not, so that a saved game is never loaded by one press too many.
# Needs %TEMP%\sunshinehelper-tablet\jr-map.json ({"JR1":{"right":2,"id":"<the game's id in Playnite>"},
# "listReset":{"press":["ls","a"]},"rescueMenu":{"press":["view","down","a"]}}: presses of "right" from the list's first
# game, and the id that must be the selected one before A opens it (Select-Game); the buttons that pick another filter preset and back, which puts Playnite's selection on the first game (it remembers the last one) and
# leaves the person's preset chosen; and the buttons to "Restore the PC" in Playnite's menu)
# and %LOCALAPPDATA%\SunshineHelper\matriz-local.json (program -> JRn). Game names never enter the repository.
param([string[]]$Only = @('controle', 'animacao', 'lista', 'sessao', 'janela', 'JR1', 'JR2', 'JR3', 'JR4', 'JR5', 'JR6'), [int]$Rounds = 10, [switch]$List, [switch]$DesktopFirst)

$Only = @($Only | ForEach-Object { $_ -split ',' } | ForEach-Object { if ($_ -eq 'cortina') { 1..4 | ForEach-Object { "cortina-JR$_" } } else { $_ } })
if ($List) { "blocks: $($Only -join ', ')"; return }

. (Join-Path $PSScriptRoot 'tablet_adb.ps1') load
. (Join-Path $PSScriptRoot 'tablet_pc_state.ps1')
. (Join-Path $PSScriptRoot 'tablet_results.ps1')

$runDir = Join-Path $stateDir ('e2e-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$previous = Find-PreviousRun $stateDir $runDir   # summary.md compares this run with it (EV2)
New-Item -ItemType Directory -Force $runDir | Out-Null
$settingsFile = Join-Path $appData 'settings.json'
$clock = [System.Diagnostics.Stopwatch]::StartNew()
$results = New-Object System.Collections.Generic.List[object]
$script:current = $null
$cancelFile = Join-Path $stateDir 'e2e-cancel'
$script:cancelArmed = $false

function Stop-IfCancelled { if ($script:cancelArmed -and (Test-Path $cancelFile)) { throw 'CANCELLED' } }

# A hidden process turns Ctrl+Shift+Q, held for 1 s, into the cancel file; it ends with the test.
function Start-CancelWatcher {
    $code = @"
Add-Type -Namespace Sh -Name Keys -MemberDefinition '[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);'
`$held = 0
while (Get-Process -Id $PID -ErrorAction SilentlyContinue) {
    `$down = 17, 16, 81 | Where-Object { [Sh.Keys]::GetAsyncKeyState(`$_) -lt 0 }
    `$held = if (@(`$down).Count -eq 3) { `$held + 1 } else { 0 }
    if (`$held -ge 10) { Set-Content -LiteralPath '$cancelFile' -Value 'keyboard'; [console]::Beep(600, 700); break }
    Start-Sleep -Milliseconds 100
}
"@
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($code))
    return Start-Process powershell -WindowStyle Hidden -PassThru -ArgumentList '-NoProfile', '-EncodedCommand', $encoded
}

function Request-Authorization {
    Add-Type -AssemblyName System.Windows.Forms
    $text = "Iniciar o teste automático no tablet?`n`nBlocos: $($Only -join ', ')`nPrevisto: $([int][Math]::Ceiling(($plan.Values | Measure-Object -Sum).Sum)) min (reserve mais 15).`n" +
        "Não use o PC, o tablet nem outro controle.`n`nPara cancelar: segure Ctrl + Shift + Q por 1 segundo."
    $owner = New-Object System.Windows.Forms.Form -Property @{ TopMost = $true }
    try { return [System.Windows.Forms.MessageBox]::Show($owner, $text, 'SunshineHelper · teste no tablet', 'YesNo', 'Warning', 'Button2') -eq 'Yes' }
    finally { $owner.Dispose() }
}

# ---- Report -----------------------------------------------------------------------------------------------------------

function Check([string]$Name, [bool]$Ok, [string]$Detail = '') {
    $verdict = if ($Ok) { 'PASS' } else { 'FAIL' }
    $script:current.Checks.Add((New-Check $verdict $Name $Detail))
    Write-Host "  $verdict  $Name $Detail"
    if (-not $Ok) { Keep-Shot 'fail' }
}
# A picture of the PC. It is deleted at the end of the case unless the case failed; -Asked keeps it: nothing but a
# person can judge it.
function Keep-Shot([string]$Tag, [switch]$Asked) {
    $file = 'cases/{0}/{1:000}-{2}.png' -f $script:current.Id, $script:shotNumber, $Tag
    $script:shotNumber++
    $script:Out = Join-Path $runDir $file
    try {
        New-Item -ItemType Directory -Force (Split-Path $script:Out) | Out-Null
        Invoke-PcShot | Out-Null
        $script:current.Files.Add($file)
        if ($Asked) { $script:current.Asked.Add($file) }
    } catch { } finally { $script:Out = $null }
}
$script:shotNumber = 1

# Planned minutes of each case, for the progress bar of the box on screen (tablet_status.ps1).
$plan = [ordered]@{}
$jrs = @($Only | Where-Object { $_ -match 'JR\d$' } | ForEach-Object { $_ -replace '^cortina-' } | Select-Object -Unique)
if ($Only -contains 'jogos') { $jrs = @(1..6 | ForEach-Object { "JR$_" }) }
if ($jrs) { $plan['00'] = 1 + 0.5 * $jrs.Count }
if ($Only -contains 'controle') { $plan += [ordered]@{ '13' = 2.5 } }
if ($Only -contains 'animacao') { $plan += [ordered]@{ '14' = 1 } }
if ($Only -contains 'lista') { $plan += [ordered]@{ '01' = 1; '06' = 1.2; '07' = 1.1; '10a' = 1; '10b' = 0.5; '10e' = 0.7; '10c' = 0.5; '10d' = 0.5 } }
if ($Only -contains 'sessao') { $plan += [ordered]@{ '03' = 1; '04' = 0.5; '05' = 1 } }
if ($Only -contains 'janela') { $plan += [ordered]@{ '16' = 2 } }
foreach ($jr in $Only | Where-Object { $_ -match '^JR\d$' }) {
    foreach ($step in @(@('02', 2), @('17', 0.3), @('19', 0.3), @('12', 0.5), @('08', 2.3), @('10', 0.5), @('03', 1.2), @('09', 0.5), @('15', 1.5), @('04', 0.5))) { $plan["$($step[0])-$jr"] = $step[1] }
}
foreach ($block in $Only | Where-Object { $_ -match '^cortina-JR\d$' }) {
    foreach ($n in 1..$Rounds) { $plan['18-{0}-{1:00}' -f ($block -replace '^cortina-'), $n] = 2.5 }
}
$statusFile = Join-Path $stateDir 'e2e-status.json'

function Set-Status([string]$Phase, [string]$Case = '') {
    $total = ($plan.Values | Measure-Object -Sum).Sum
    $done = @($results | Where-Object { $plan.Contains($_.Id) })
    $spent = ($done | ForEach-Object { $plan[$_.Id] } | Measure-Object -Sum).Sum
    $status = @{
        phase = $Phase; case = $Case; started = $script:startedAt.ToString('o'); seconds = [int]$clock.Elapsed.TotalSeconds
        done = $done.Count; total = $plan.Count; percent = [int](100 * $spent / [Math]::Max($total, 1))
        minutesLeft = [int]($total - $spent); failures = @($results | Where-Object { (Get-CaseResult $_.Checks) -eq 'fail' }).Count
    }
    [System.IO.File]::WriteAllText($statusFile, (ConvertTo-Json $status), [System.Text.UTF8Encoding]::new($false))
}

function Test-Case([string]$Id, [string]$Title, [scriptblock]$Body) {
    $script:current = New-RunCase $Id $Title
    $logMark = Get-LogMark
    $tabletMark = try { Get-TabletClock } catch { '' }
    Write-Host ("[{0:hh\:mm\:ss}] {1}  {2}" -f $clock.Elapsed, $Id, $Title)
    $started = $clock.Elapsed
    $gameBefore = Get-LastGameStart
    Set-Status $(if ($script:cancelArmed) { 'running' } elseif (Test-Path $cancelFile) { 'cancelled' } else { 'running' }) $Title
    $stopBlock = $false
    try { & $Body }
    catch {
        if ($_.Exception.Message -eq 'CANCELLED') {
            $script:current.Checks.Add((New-Check 'CANCEL' 'the test was cancelled here'))
            Complete-Case $started $logMark $tabletMark
            throw
        }
        if ($_.Exception.Message -eq 'BLOCK') { $stopBlock = $true }
        else {
            Check 'the case ran to the end' $false (Hide-Private $_.Exception.Message)
            try { if (Test-StreamShown) { Press b; Press b } } catch { }   # out of a half-open overlay
        }
    }
    # Only the cases "02", "15" and "18" open a game: in the others, one that started took a press meant for the overlay.
    $gameAfter = Get-LastGameStart
    # A press that reached Playnite by accident may open any game: one that is not of the test ends it all.
    if ($gameAfter -and $gameAfter -ne $gameBefore -and -not (Test-LastStart @($jrMap.PSObject.Properties | ForEach-Object { $_.Value.id }))) {
        Check 'only games of the test were opened' $false 'Playnite started another game: the test stops here; see whether it is still open'
        Complete-Case $started $logMark $tabletMark
        if ($script:cancelArmed) { throw 'CANCELLED' }
        return
    }
    if ($Id -notlike '02*' -and $Id -notlike '15*' -and $Id -notlike '18*' -and $gameAfter -and $gameAfter -ne $gameBefore) {
        Check 'no game started by itself' $false 'a press with the overlay open reached Playnite (D-OVERLAY-PLAYNITE-ENTRADA)'
        # In the list block, a new session puts things back for the next cases (quitting asks the game to close).
        if ($Id -notlike '*-*') {
            try { Invoke-Quit | Out-Null; Start-Sleep 5; Start-Stream }
            catch { if ($_.Exception.Message -eq 'BLOCK') { $stopBlock = $true } }
        }
    }
    if ($stopBlock) { Note 'the block stopped here: the session did not apply, so its other cases did not run' }
    Complete-Case $started $logMark $tabletMark
    if ($stopBlock) { throw 'BLOCK' }
}

# Ends the case: its time, its own piece of both logs, the pictures it needs, and the report so far.
function Complete-Case([TimeSpan]$Started, [int]$LogMark, [string]$TabletMark) {
    $case = $script:current
    $case.Seconds = ($clock.Elapsed - $Started).TotalSeconds
    $folder = "cases/$($case.Id)"
    New-Item -ItemType Directory -Force (Join-Path $runDir $folder) | Out-Null
    try {
        Write-Hidden (Hide-Games (Get-LogSince $LogMark) $games) (Join-Path $runDir "$folder/app.log") 6>$null
        $case.Files.Add("$folder/app.log")
    } catch { Note "app.log of this case was not saved: $(Hide-Private $_.Exception.Message)" }
    try {
        if (-not $TabletMark) { throw 'the tablet did not tell its time' }   # it would bring other cases' lines
        $script:Out = Join-Path $runDir "$folder/moonlight.log"
        Invoke-Logcat $TabletMark 6>$null
        $case.Files.Add("$folder/moonlight.log")
    } catch { Note "Moonlight's log of this case was not saved: $(Hide-Private $_.Exception.Message)" }
    finally { $script:Out = $null }
    Remove-UnneededShots $case $runDir
    $results.Add($case)
    Save-Report
}

# The commit of these scripts, and whether something was changed since. $null with no git.
function Get-ScriptBuild {
    $ErrorActionPreference = 'Continue'   # Windows PowerShell turns git's notes into errors under 'Stop'
    try {
        $commit = & git -C $PSScriptRoot rev-parse HEAD 2>$null
        if ($LASTEXITCODE -ne 0) { return @{ Commit = $null; Dirty = $null } }
        return @{ Commit = "$commit"; Dirty = [bool](& git -C $PSScriptRoot status --porcelain --untracked-files=no 2>$null) }
    } catch { return @{ Commit = $null; Dirty = $null } }
}

function Save-Report {
    $utf8 = [System.Text.UTF8Encoding]::new($false)
    $run.Seconds = $clock.Elapsed.TotalSeconds
    $hide = { param($text) Hide-Games (Hide-Private $text) $games }
    $metrics = Measure-AppLogs @(Read-CaseLogs $runDir $results)   # EV6: the cases' app.log, already with no private data
    $json = ConvertTo-RunJson $run $results @($plan.Keys) $hide $metrics
    [System.IO.File]::WriteAllText((Join-Path $runDir 'results.json'), $json, $utf8)
    [System.IO.File]::WriteAllText((Join-Path $runDir 'summary.md'), (ConvertTo-RunSummary ($json | ConvertFrom-Json) $previous), $utf8)
    $failed = @($results | Where-Object { (Get-CaseResult $_.Checks) -eq 'fail' })
    $lines = @("# Teste no tablet (AP4) · $(Get-Date -Format 'yyyy-MM-dd HH:mm')", '',
        ("Tempo total: {0:hh\:mm\:ss} · casos: {1} · com falha: {2}" -f $clock.Elapsed, $results.Count, $failed.Count), '')
    foreach ($r in $results) {
        $lines += "## $($r.Id) · $($r.Title) · $([TimeSpan]::FromSeconds($r.Seconds).ToString('mm\:ss'))"
        $lines += $r.Checks | ForEach-Object { "- $(& $hide (Format-Check $_))" }
        $lines += ''
    }
    [System.IO.File]::WriteAllLines((Join-Path $runDir 'report.md'), [string[]]$lines)
}

# A thing this run cannot judge: said in the report, never counted as passed.
function Note([string]$Text) { $script:current.Checks.Add((New-Check 'VER' $Text)); Write-Host "  VER   $Text" }

# Music of Playnite (Q4): only judged when Windows has a sound session for it.
function Test-PlayniteSound([string]$Wanted, [string]$When) {
    $ok = Wait-Until { (Get-PlayniteSound) -in $Wanted, 'no sound session' } 15
    $now = Get-PlayniteSound
    if ($now -eq 'no sound session') { Note "Playnite music ${When}: Windows shows no sound session for it" }
    else { Check "Playnite music $Wanted $When" $ok $now }
}

# ---- Playnite ---------------------------------------------------------------------------------------------------------

function Get-PlayniteLog { Read-Shared (Join-Path $env:APPDATA 'Playnite\playnite.log') }

# The last "a game is starting" line of Playnite's log (not shown anywhere: it has the game's name).
function Get-LastGameStart { @((Get-PlayniteLog) -split "`n" -match '\|GamesEditor:Starting ')[-1] }

# The last game Playnite started is one of $Ids.
function Test-LastStart([string[]]$Ids) {
    $line = Get-LastGameStart
    return [bool]@($Ids | Where-Object { $_ -and $line -like "*, $_, *" }).Count
}

# The id, in Playnite's library, of the last game its list drew as selected, if that was after $From. Playnite only tells it
# by complaining of a logo it did not find; a game with a logo is not told, and then nothing is opened. The time is the one
# Playnite wrote in the line, not when the line was read: neither an old line nor a late one counts for a newer press.
function Get-SelectedGame([datetime]$From) {
    $last = [regex]::Match((Get-PlayniteLog),
        '(?m)^(\d\d-\d\d \d\d:\d\d:\d\d\.\d{3})[^\n]*\\ExtraMetadata\\Games\\([0-9a-f-]{36})\\', 'RightToLeft')
    if ($last.Success -and [datetime]::ParseExact($last.Groups[1].Value, 'dd-MM HH:mm:ss.fff', $null) -ge $From) { $last.Groups[2].Value }
}

# Moves one place and tells whether $Id was selected from that press on.
function Test-Selected([string]$Button, [string]$Id, [int]$Seconds = 1) {
    $from = Get-Date
    Press $Button; Start-Sleep $Seconds
    return (Get-SelectedGame $from) -eq $Id
}

# Goes along the list until the game $Id is the selected one: near $Right, the place it had when jr-map.json was written,
# and up to 10 places further, because a new game pushes the next ones (D-E2E-JOGO-ERRADO). False: it was not seen.
# Each find is proved: with no press on its way any more, leaving it and coming back must select it again. Presses that
# arrive late (up to 2 s) would otherwise go past it, and a neighbor with a logo would not tell.
function Select-Game([int]$Right, [string]$Id) {
    if (-not $Id) { return $false }
    $far = [Math]::Max(0, $Right - 3)
    if ($far) { Press right -Times $far }
    Start-Sleep 1
    if (-not $far -and -not (Test-Selected right $Id 2) -and (Test-Selected left $Id 2)) { return $true }   # the first one of all
    foreach ($step in 1..($Right - $far + 10)) {
        if (-not (Test-Selected right $Id)) { continue }
        Start-Sleep 1
        if (-not (Test-Selected left $Id 2) -and (Test-Selected right $Id 2)) { return $true }
    }
    return $false
}
function Reset-PlayniteList {
    foreach ($button in $jrMap.listReset.press) { Press $button; Start-Sleep -Milliseconds 900 }
    Start-Sleep 2
    Restore-ListView
}

# Playnite's list is one row or a grid: its setting HorizontalLayout, which it writes when it closes. "Right N times" needs the
# row: in the grid no press goes past the end of a line. B on the list changes one for the other in some themes
# (D-E2E-VISTA-GRADE).
$listSettings = Join-Path $env:APPDATA 'Playnite\fullscreenConfig.json'
function Test-RowView { (Read-Shared $listSettings | ConvertFrom-Json).HorizontalLayout -ne $false }

# Past Playnite's lock screen, to the list in one row. The first time, its picture right after the reset is kept.
function Open-PlayniteList {
    Press a; Start-Sleep 4
    if (-not (Test-RowView)) { Press b; Start-Sleep 2 }
    if (-not $script:listView) { Reset-PlayniteList; $script:listView = Get-ScreenPrint }
}

# Back to the row when B changed the view in the middle of a session: told by that picture.
function Restore-ListView {
    if (-not $script:listView -or (Compare-ScreenPrint $script:listView (Get-ScreenPrint)) -le 25) { return }
    Press b; Start-Sleep 2
    $left = Compare-ScreenPrint $script:listView (Get-ScreenPrint)
    if ($left -le 25) { Note "Playnite's list was in the other view; put back with B"; return }
    Press b; Start-Sleep 2
    Note "Playnite's list does not look as it did at the start ($left% different)"
}

# ---- Controller and overlay -------------------------------------------------------------------------------------------

function Press([string]$Buttons, [int]$Times = 1, [int]$Hold = 0) {
    for ($i = 0; $i -lt $Times; $i++) { Stop-IfCancelled; Invoke-Press $Buttons $Hold | Out-Null; Start-Sleep -Milliseconds 250 }
}

function Open-Overlay {
    $mark = Get-LogMark
    Press 'ls,rs' -Hold 1800   # the combo asks for 1.5 s; 1400 fell short on a fast press
    if (-not (Wait-Until { (Get-LogSince $mark) -match 'overlay#2001' } 8)) { throw 'the overlay did not open (LS + RS).' }
    Start-Sleep -Milliseconds 600
}
function Close-Overlay { Press b; Start-Sleep -Milliseconds 900 }
function Get-LogTime([string]$Log, [string]$Pattern) {
    $line = [regex]::Match($Log, "(?m)^(\S+ \S+) \[\w+\] [^\n]*?$Pattern")
    if ($line.Success) { [datetime]::ParseExact($line.Groups[1].Value, 'yyyy-MM-dd HH:mm:ss.fff', $null) }
}

# How long the overlay takes over a game (D-OVERLAY-DEMORA-SENTIDA). Told from app.log: the combo (held 1.5 s
# before this), the window on screen and, over an administrator game, the front; the slide in comes on top.
# The 150 ms budget (P13) is judged from the second opening: the first of a session costs more.
function Test-OverlayOpening {
    foreach ($n in 1..3) {
        $mark = Get-LogMark
        Open-Overlay
        $log = Get-LogSince $mark
        $fired = Get-LogTime $log "combo 'overlay' fired"
        $opened = Get-LogTime $log 'overlay: opened\s*$'
        $front = Get-LogTime $log 'took the front over'
        $openMs = [regex]::Match($log, 'open-ms=(\d+)').Groups[1].Value
        if (-not $fired -or -not $opened -or -not $openMs) { Check "opening $n was told in app.log" $false }
        else {
            $text = 'combo to window {0:0} ms, open-ms {1}' -f ($opened - $fired).TotalMilliseconds, $openMs
            if ($front) { $text += ', combo to front {0:0} ms (administrator task)' -f ($front - $fired).TotalMilliseconds }
            if ($n -eq 1) { Note "opening 1: $text" }
            else { Check "opening $n within 150 ms" ([int]$openMs -le 150) $text }
        }
        Close-Overlay
    }
}
# Tabs from Home: 1 Profiles, 2 Adjust, 3 Windows, 4 Shortcuts, 5 Control, 6 Problem.
function Open-Tab([int]$Index) { Open-Overlay; Press rb -Times $Index; Start-Sleep -Milliseconds 400 }
function Close-Tab { Press b; Close-Overlay }

# ---- Watching the screen (tablet_watch.ps1) ---------------------------------------------------------------------------

# Runs $Body while a hidden process samples the screen; returns the samples (ms, accent, hash, panel, line, console).
function Watch-Screen([string]$Name, [scriptblock]$Body) {
    $out = Join-Path $runDir "watch-$Name.csv"
    $stop = "$out.stop"
    Remove-Item $out, $stop -ErrorAction SilentlyContinue
    $process = Start-Process powershell -WindowStyle Hidden -PassThru -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File',
        "`"$(Join-Path $PSScriptRoot 'tablet_watch.ps1')`"", '-OutFile', "`"$out`"", '-StopFile', "`"$stop`""
    Wait-Until { (Test-Path $out) -and (Get-Item $out).Length -gt 0 } 20 | Out-Null
    try { & $Body | Out-Null }
    finally {
        New-Item -ItemType File -Force $stop | Out-Null
        if (-not $process.WaitForExit(10000)) { $process.Kill() }
    }
    foreach ($line in (Get-Content $out -ErrorAction SilentlyContinue)) {
        $f = $line.Split(';')
        if ($f.Count -ge 6) { [pscustomobject]@{ Ms = [int]$f[0]; Accent = [int]$f[1]; Hash = $f[2]; Panel = [int]$f[3]; Line = $f[4]; Console = $f[5] } }
    }
}

# Runs $Body while a hidden process tells which programs show on the screen (tablet_front.ps1); returns its looks. The
# lines stay with the case, with the reference games as JR1, JR2...
function Watch-Front([scriptblock]$Body) {
    $file = "cases/$($script:current.Id)/screen.csv"
    $out = Join-Path $runDir $file
    New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
    $stop = "$out.stop"
    $process = Start-Process powershell -WindowStyle Hidden -PassThru -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File',
        "`"$(Join-Path $PSScriptRoot 'tablet_front.ps1')`"", '-OutFile', "`"$out`"", '-StopFile', "`"$stop`""
    try {
        if (-not (Wait-Until { (Test-Path $out) -and (Get-Item $out).Length -gt 0 } 20)) { throw 'the screen watch did not start.' }
        & $Body | Out-Null
    } finally {
        New-Item -ItemType File -Force $stop | Out-Null
        if (-not $process.WaitForExit(10000)) { $process.Kill() }
        Remove-Item $stop -ErrorAction SilentlyContinue
        $text = Hide-Games (Read-Shared $out) $games
        [System.IO.File]::WriteAllText($out, $text)
        $script:current.Files.Add($file)
    }
    Read-ScreenLooks $text
}

function Test-NoConsole($Samples, [string]$When) {
    $shown = @($Samples | Where-Object Console | ForEach-Object Console | Select-Object -Unique)
    Check "no console window flashed $When" ($Samples.Count -gt 0 -and -not $shown) "$($Samples.Count) looks; $($shown -join ', ')"
}

# How many different pictures of the line were seen between the one before and the one after (the slide and the fade).
function Get-SlideSteps($Samples) {
    if ($Samples.Count -lt 3) { return 0 }
    @($Samples | ForEach-Object Line | Where-Object { $_ -ne $Samples[0].Line -and $_ -ne $Samples[-1].Line } | Select-Object -Unique).Count
}

# Full, gone, then sliding in: the panel was drawn in place before its entrance (D-OVERLAY-PISCA-ABERTURA).
function Test-Flashed($Samples) {
    $top = ($Samples | ForEach-Object Panel | Measure-Object -Maximum).Maximum
    $full = $false
    foreach ($sample in $Samples) {
        if ($sample.Panel -gt 0.9 * $top) { $full = $true }
        elseif ($full -and $sample.Panel -lt 0.1 * $top) { return $true }
    }
    $false
}

function Test-OverlayAnimation {
    foreach ($n in 1..2) {
        $in = @(Watch-Screen "open-$n" { Start-Sleep -Milliseconds 500; Open-Overlay; Start-Sleep -Milliseconds 500 })
        Check "opening ${n}: the panel slides in" ((Get-SlideSteps $in) -ge 4) "$(Get-SlideSteps $in) pictures between closed and open, $($in.Count) looks"
        Check "opening ${n}: the panel does not flash before sliding in" (-not (Test-Flashed $in)) "see watch-open-$n.csv"
        if ($n -eq 1) { Keep-Shot 'overlay-open' }
        $out = @(Watch-Screen "close-$n" { Start-Sleep -Milliseconds 500; Close-Overlay; Start-Sleep -Milliseconds 500 })
        Check "closing ${n}: the panel slides out" ((Get-SlideSteps $out) -ge 4) "$(Get-SlideSteps $out) pictures between open and closed, $($out.Count) looks"
    }
}

# The bar of the close-game card grows while View + Y is held: many widths, never going back before it is full.
function Test-CloseBar($Samples) {
    $widths = @($Samples | Where-Object { $_.Accent -gt 0 } | ForEach-Object Accent)
    $peak = 0; $top = ($widths | Measure-Object -Maximum).Maximum
    foreach ($w in $widths) { if ($w -gt $peak) { $peak = $w }; if ($peak -ge $top) { break } }
    $distinct = @($widths | Select-Object -Unique).Count
    Check 'the close-game bar fills smoothly' ($distinct -ge 25) "$distinct different widths seen over $($widths.Count) looks with the bar"
}

# ---- Waiting for the controller (I33) ----------------------------------------------------------------------------------

function Test-ControllerWait {
    Stop-Pad
    $mark = Get-LogMark
    $script:streamMark = $mark
    $script:padReady = $false
    $script:holdPad = $true
    try { Invoke-Stream | Out-Null } finally { $script:holdPad = $false }
    $applied = Wait-Until { (Get-Session) -and (Get-LogSince $mark) -match "op 'session-start', ok True" } 30
    Check 'session started with no controller' $applied
    if (-not $applied) { throw 'BLOCK' }
    $shown = Wait-Until { (Get-LogSince $mark) -match 'controller wait: card shown' } 45
    Check 'waiting card shown with no controller' $shown
    if ($shown) {
        Keep-Shot 'wait-card'
        $card = @(Watch-Screen 'wait-card' { Start-Sleep -Seconds 6 })
        $grows = @($card | ForEach-Object Accent | Select-Object -Unique).Count
        Check 'the ring of the card fills' ($grows -ge 8) "$grows different sizes in 6 s"
        Check 'the card does not take the front' ((Get-ForegroundName) -notmatch 'SunshineHelper') (Get-ForegroundName)
        Check 'card turns into the icon after 30 s' (Wait-Until { (Get-LogSince $mark) -match 'gave way to the disconnected icon' } 40)
        Start-Sleep 2
        Keep-Shot 'wait-icon'
        $icon = @(Watch-Screen 'wait-icon' { Start-Sleep -Seconds 4 })
        $blinks = @($icon | ForEach-Object Hash | Select-Object -Unique).Count
        Check 'the icon blinks' ($blinks -ge 6) "$blinks different pictures in 4 s"
        Check 'the icon stays while there is no controller' ((Get-LogSince $mark) -notmatch 'controller wait: controller recognized')
    }
    Wait-PadReady
    Check 'controller recognized and the card or icon hidden' (Wait-Until { (Get-LogSince $mark) -match 'controller wait: controller recognized on slot \d, \d+ ms.*hidden' } 15) ([regex]::Match((Get-LogSince $mark), 'controller recognized[^\r\n]*').Value)
    Start-Sleep 2
    Keep-Shot 'wait-after'
    Open-PlayniteList
    Test-PlayniteResponds 'once the controller arrived'

    $mark = Get-LogMark
    Suspend-Stream
    Resume-Stream
    Start-Sleep 5
    $log = Get-LogSince $mark
    $told = [regex]::Matches($log, 'controller wait: ([^\r\n]+)') | ForEach-Object { $_.Groups[1].Value }
    Check 'after resuming the wait ends once the controller is there' ($log -match 'controller wait: controller recognized') ($told -join ' | ')
}

# ---- The PC ------------------------------------------------------------------------------------------------------------

function Test-Baseline { (Format-PcState (Get-PcState)) -eq (Format-PcState $baseline) }

function Test-Restored([string]$When) {
    $ok = Wait-Until { (Test-Baseline) -and -not (Get-Session) } 60
    Check "PC back as before $When" $ok "$(Format-PcState (Get-PcState)); before: $(Format-PcState $baseline)"
    Check "no frozen game left $When" (-not (Test-Path (Join-Path $appData 'state\paused.json')))
    Check "taskbar visible $When" ([ShPc]::TaskbarVisible())
}

# What the session says it asked for, against what Windows and RTSS show. "Original" means the value from before.
function Get-Wanted {
    $env = (Get-Session).active.environment
    [pscustomobject]@{
        Resolution = if ($env.resolution) { "$($env.resolution.width)x$($env.resolution.height)" } else { $baseline.Resolution }
        Hdr = if ($null -ne $env.hdr) { [bool]$env.hdr } else { $baseline.Hdr }
        Fps = if ($null -ne $env.fpsLimit) { [int]$env.fpsLimit } else { $baseline.Fps }
    }
}
# $Mark: from before a change made on the Adjust screen. The video driver refuses a resolution the screen does not take: the
# app must warn, put the screen back as it was before the stream and keep the rest. Any other warning is a failure.
function Test-Applied([string]$Name, [int]$Mark = -1) {
    $taken = if ($Mark -ge 0) { Get-ScreenModes }
    $ok = Wait-Until {
        $wanted = Get-Wanted
        $script:refused = $Mark -ge 0 -and $taken -notcontains $wanted.Resolution
        if ($script:refused) { $wanted.Resolution = $baseline.Resolution }
        (Format-PcState (Get-PcState)) -eq (Format-PcState $wanted)
    } 20
    Check $Name $ok "asked $(Format-PcState (Get-Wanted)); PC $(Format-PcState (Get-PcState))"
    if ($Mark -lt 0) { return }
    Wait-Until { (Get-LogSince $Mark) -match 'overlay: change: done' } 15 | Out-Null
    $warning = [regex]::Match((Get-LogSince $Mark), 'overlay: change: done with warnings[^\r\n]*').Value
    if ($script:refused) { Check "${Name}: the screen does not take it, and the app warned" ($warning -match 'DISP_CHANGE_BADMODE') $warning }
    elseif ($warning) { Check "${Name}: no warning" $false $warning }
}

# ---- The Adjust screen -------------------------------------------------------------------------------------------------
# Its three rows, from the top: Resolution, Hdr and Fps. Every value is a text; '' is "Original".

function Format-Size($Size) { if ($Size.width) { "$($Size.width)x$($Size.height)" } else { '' } }

# What the session asks for in each row.
function Get-Asked {
    $now = (Get-Session).active.environment
    @{ Resolution = Format-Size $now.resolution; Hdr = "$($now.hdr)"; Fps = "$($now.fpsLimit)" }
}

# What the overlay offers in each row, in its order (AdjustModel.cs): the resolutions from the biggest, the ones the screen
# takes (from 800x600) with the tablet's and the profiles'; no FPS limit (0), then the caps from the lowest.
function Get-OverlayValues {
    $session = Get-Session
    $now = $session.active.environment
    $fixed = @{}
    foreach ($of in 'resolution', 'fpsLimit') {
        $fixed.$of = @($settings.profiles | ForEach-Object { $_.display.$of } | Where-Object { $_.mode -eq 'fixed' } | ForEach-Object { $_.fixedValue })
    }
    $sizes = @(Get-ScreenModes | Where-Object { [int]($_ -split 'x')[0] -ge 800 -and [int]($_ -split 'x')[1] -ge 600 }) +
        @($session.client, $now.resolution + $fixed.resolution | ForEach-Object { Format-Size $_ } | Where-Object { $_ })
    $caps = 30, 40, 45, 60, 90, 120, 144, $session.client.fps, $now.fpsLimit + $fixed.fpsLimit
    @{
        Resolution = @('') + @($sizes | Sort-Object { [int]($_ -split 'x')[0] }, { [int]($_ -split 'x')[1] } -Descending -Unique)
        Hdr = '', 'True', 'False'
        Fps = @('', '0') + @($caps | Where-Object { $_ -gt 0 } | Sort-Object -Unique | ForEach-Object { "$_" })
    }
}

# What this test picks in a row (D-E2E-RESOLUCOES), in an order that makes each one a change. The last resolution is the
# tablet's own: where the screen does not take it, it proves the app's warning.
function Get-TestValues([string]$Row) {
    $values = @{
        Resolution = '1280x720', '1600x900', '1920x1080', '2560x1440', '3840x2160'
        Hdr = 'True', 'False', ''
        Fps = '30', '60', '90', '120'
    }.$Row
    if ($values[0] -eq (Get-Asked).$Row) { $values = @($values[1..($values.Count - 1)]) + $values[0] }
    if ($Row -eq 'Resolution') { $values += Format-Size (Get-Session).client }
    return $values
}

# One change: picks the values of $Want (row = value), from the first row and back to it, applies them all with one A and
# checks the PC. The value is chosen by its place on the list, so the session must then ask for exactly that value.
function Test-Change([hashtable]$Want, [string]$Name) {
    $order = 'Resolution', 'Hdr', 'Fps'
    $rows = @($order | Where-Object { $Want.ContainsKey($_) })
    if (-not $Name) {
        $label = @{ Resolution = ''; Hdr = 'HDR '; Fps = 'FPS ' }
        $Name = @($rows | ForEach-Object { $label.$_ + $(if ($Want.$_) { $Want.$_ } else { 'Original' }) }) -join ', '
    }
    $offered = Get-OverlayValues
    if ($rows | Where-Object { $offered.$_ -notcontains $Want.$_ }) { Note "${Name}: the overlay does not offer it on this screen"; return }
    $now = Get-Asked
    $at = 0
    foreach ($row in $rows) {
        Press down -Times ([array]::IndexOf($order, $row) - $at)
        $at = [array]::IndexOf($order, $row)
        $steps = [array]::IndexOf($offered.$row, $Want.$row) - [array]::IndexOf($offered.$row, $now.$row)
        Press $(if ($steps -gt 0) { 'right' } else { 'left' }) -Times ([Math]::Abs($steps))
    }
    Press up -Times $at
    $mark = Get-LogMark
    Press a
    if (-not (Wait-Until { $asked = Get-Asked; -not ($rows | Where-Object { $asked.$_ -ne $Want.$_ }) } 6)) {
        Check $Name $false "the session asks for $(Format-PcState (Get-Wanted))"
        Close-Tab; Open-Tab 2   # drops what was picked and not applied
        return
    }
    Test-Applied $Name $mark   # until the change ended: before that the overlay ignores presses
    Start-Sleep 1
    # Closed by itself meanwhile is a defect: record it and open the tab again, so that the other values are still tested.
    if ((Get-LogSince $mark) -match 'overlay: closed') {
        Check "${Name}: the overlay stays open" $false 'it closed by itself (D-OVERLAY-FECHA-SOZINHO)'
        Open-Tab 2
    }
}

function Test-AdjustOneByOne {
    $start = Get-LogMark
    Open-Tab 2
    $size = Get-TestValues 'Resolution'; $hdr = Get-TestValues 'Hdr'; $fps = Get-TestValues 'Fps'
    $changes = @{ Resolution = $size[0] }, @{ Fps = $fps[0] }, @{ Resolution = $size[1] }, @{ Hdr = $hdr[0] },
        @{ Resolution = $size[2] }, @{ Fps = $fps[1] }, @{ Resolution = $size[3] }, @{ Hdr = $hdr[1] },
        @{ Resolution = $size[4] }, @{ Fps = $fps[2] }, @{ Resolution = $size[5] }, @{ Fps = $fps[3] }
    foreach ($change in $changes) { Test-Change $change }
    if ((Get-ScreenModes) -contains $size[5]) { Note "this screen takes the tablet's own $($size[5]): the warning was not proved" }
    Press y; Press a; Start-Sleep 3; Close-Tab
    $log = Get-LogSince $start
    Check 'the taskbar stays hidden through the changes' ($log -match "change module 'session-taskbar': Changed" -and
        $log -notmatch 'taskbar: auto-hide back off') 'known: D-BARRA-TROCA-NO-MEIO'
}

# The "Mouse" row is the last one of the Adjust screen (I41b). The pointer the person shows stays through a change
# (D-MOUSE-ESCONDE-DE-NOVO) and hides again from the same row.
function Test-MouseRow {
    $start = Get-LogMark
    Open-Tab 2; Press down -Times 6; Press a
    Check 'the Mouse row shows the pointer' (Wait-Until { (Get-LogSince $start) -match 'cursor: shown from the overlay' } 6)
    $shown = Get-LogMark
    Press up -Times 6
    Test-Change @{ Fps = (Get-TestValues 'Fps')[0] } 'FPS with the pointer shown'
    Check 'the pointer stays shown through the change' ((Get-LogSince $shown) -notmatch 'cursor: hidden') 'known: D-MOUSE-ESCONDE-DE-NOVO'
    Press y; Press a; Start-Sleep 3
    Press down -Times 6; Press a
    Check 'the Mouse row hides the pointer again' (Wait-Until { (Get-LogSince $shown) -match 'cursor: hidden from the overlay' } 6)
    Close-Tab
}

function Test-AdjustTogether {
    Open-Tab 2
    $size = Get-TestValues 'Resolution'; $hdr = Get-TestValues 'Hdr'; $fps = Get-TestValues 'Fps'
    foreach ($i in 0..5) { Test-Change @{ Resolution = $size[$i]; Hdr = $hdr[$i % 3]; Fps = $fps[$i % 4] } }
    Press y; Press a; Start-Sleep 3; Close-Tab
}

# ---- Playnite's input --------------------------------------------------------------------------------------------------

function Test-PlayniteResponds([string]$When) {
    # The overlay combo can leave a Playnite panel open behind it (D-OVERLAY-PLAYNITE-ENTRADA): close it and try again.
    foreach ($try in 1, 2) {
        $one = Get-ScreenPrint; Start-Sleep -Milliseconds 1500; $two = Get-ScreenPrint
        $noise = Compare-ScreenPrint $one $two
        Press right; Start-Sleep -Milliseconds 1500
        $moved = Compare-ScreenPrint $two (Get-ScreenPrint)
        if ($moved -gt $noise + 1.5) { Press left }
        else {
            # The selection may be at the end of a row, where right goes nowhere.
            Press left; Start-Sleep -Milliseconds 1500
            $moved = Compare-ScreenPrint $two (Get-ScreenPrint)
            if ($moved -gt $noise + 1.5) { Press right }
        }
        if ($moved -gt $noise + 1.5 -or $try -eq 2) { break }
        Note "Playnite did not move $When; pressed B once (a panel open?) and tried again"
        Press b; Start-Sleep 1
    }
    Check "Playnite answers the controller $When" ($moved -gt $noise + 1.5) "screen changed $moved%, still $noise%"
}

# With the overlay open the d-pad must not reach Playnite: the screen behind is the same after closing.
function Test-PlayniteDeaf([string]$When) {
    Start-Sleep 2
    $one = Get-ScreenPrint; Start-Sleep -Milliseconds 1500; $before = Get-ScreenPrint
    $noise = Compare-ScreenPrint $one $before
    Open-Overlay
    Press right -Times 2; Press down
    Close-Overlay; Start-Sleep -Milliseconds 800
    $changed = Compare-ScreenPrint $before (Get-ScreenPrint)
    Check "Playnite gets no command with the overlay $When" ($changed -le $noise + 1.5) "screen changed $changed%, still $noise%; known: D-OVERLAY-PLAYNITE-ENTRADA"
    if ($changed -gt $noise + 1.5) { Press b }   # a panel the combo opened in Playnite (D-OVERLAY-PLAYNITE-ENTRADA)
}

# Tells Playnite what Windows tells it when a window of its own closes behind the game: that it is the active program, to every
# window of its thread (WPF listens on a hidden one), and that its main window is the active one, which then takes the keyboard
# focus inside Playnite. It takes both: with the first alone Playnite believes it is active and still drops every button
# (GameController.cs asks for ActiveSource). -Hold repeats it, against the app, until Stop-PlayniteAwake.
function Send-PlayniteAwake([switch]$Hold) {
    if (-not ('ShWake' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Threading;
public static class ShWake {
    delegate bool EnumProc(IntPtr window, IntPtr data);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, IntPtr pid);
    [DllImport("user32.dll")] static extern bool EnumThreadWindows(uint thread, EnumProc proc, IntPtr data);
    [DllImport("user32.dll")] static extern bool SendNotifyMessageW(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    static volatile bool held;
    public static void Send(IntPtr window) {
        uint thread = GetWindowThreadProcessId(window, IntPtr.Zero);
        if (thread == 0) return;
        EnumThreadWindows(thread, (w, d) => { SendNotifyMessageW(w, 0x1C, (IntPtr)1, IntPtr.Zero); return true; }, IntPtr.Zero);   // WM_ACTIVATEAPP
        SendNotifyMessageW(window, 0x06, (IntPtr)1, IntPtr.Zero);   // WM_ACTIVATE
    }
    public static void Hold(IntPtr window) {
        held = true;
        new Thread(() => { while (held) { Send(window); Thread.Sleep(50); } }) { IsBackground = true }.Start();
    }
    public static void Release() { held = false; }
}
'@
    }
    $playnite = Get-Process Playnite.FullscreenApp -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $playnite) { return }
    if ($Hold) { [ShWake]::Hold($playnite.MainWindowHandle) } else { [ShWake]::Send($playnite.MainWindowHandle) }
}
function Stop-PlayniteAwake { if ('ShWake' -as [type]) { [ShWake]::Release() } }

# Does Playnite hear the controller? It is woken up before each button or, with -Hold, kept awake all along. Right and left go
# along its list, and its log tells each step (Get-SelectedGame). On the game's page they tell nothing, and B goes back to the
# list; but on the list B changes the person's view of it (D-E2E-VISTA-GRADE), so it comes only after those two told nothing.
# Never A: Playnite would start a game that is not of the test, and the game could load what the person saved.
function Test-PlayniteHears([switch]$Hold) {
    $from = Get-Date
    try {
        if ($Hold) { Send-PlayniteAwake -Hold }
        foreach ($buttons in @('right', 'left'), @('b', 'right', 'left')) {
            foreach ($button in $buttons) {
                if (-not $Hold) { Send-PlayniteAwake; Start-Sleep -Milliseconds 600 }   # the app puts it back to sleep in up to 300 ms
                Press $button
            }
            if (Wait-Until { Get-SelectedGame $from } 2) { return $true }
        }
        return $false
    } finally { Stop-PlayniteAwake }
}

# Behind a game Playnite must ignore the controller (D-JOGO-ABRE-SOZINHO, ADR 0035): when its library update ends it opens a
# window there, takes itself for the active program, and the buttons meant for the game start another one. The real window comes
# once a stream and seldom leaves it awake (4 of 202 times), so the test wakes it up: the app must put it back to sleep.
# Then the proof of the proof: kept awake against the app it must hear the same buttons, or its silence meant nothing. It is
# asked again for a while: a button that falls between the app's word and the test's is lost.
function Test-PlayniteBehind([string]$Jr, [string]$When) {
    if (-not (Wait-Until { (Get-ForegroundName) -eq $script:game } 10)) {
        Check "$Jr in front $When" $false "in front: $(Get-ForegroundName); no button was pressed"
        return
    }
    $heard = Test-PlayniteHears
    $windows = [regex]::Matches(((Get-PlayniteLog) -split '\|GamesEditor:Starting ')[-1], 'Show dialog window Playnite\.Windows\.ProgressWindow').Count
    Check "Playnite, woken up behind $Jr, ignores the controller $When" (-not $heard) "its own progress window opened $windows time(s) with the game open; known: D-JOGO-ABRE-SOZINHO"
    Check "kept awake behind $Jr, Playnite does hear it $When" (Wait-Until { Test-PlayniteHears -Hold } 30) 'without this, the silence above proves nothing'
    Check "$Jr still in front $When" (Wait-Until { (Get-ForegroundName) -eq $script:game } 5) (Get-ForegroundName)
    Test-PlayniteSound 'muted' "behind $Jr $When"   # waking up brings its music back too
}

# ---- Overlay functions -------------------------------------------------------------------------------------------------

function Test-Package {
    $folder = Join-Path $appData 'diagnosticos'
    $count = @(Get-ChildItem $folder -ErrorAction SilentlyContinue).Count
    Open-Tab 6; Press down; Press a
    Check 'diagnostic package made' (Wait-Until { @(Get-ChildItem $folder -ErrorAction SilentlyContinue).Count -gt $count } 30)
    Start-Sleep 2; Close-Tab
}

function Test-ProfilesTab {
    Open-Tab 1
    Press up -Times 3
    foreach ($i in 0..2) {
        if ($i -gt 0) { Press down }
        Press a
        $ok = Wait-Until { (Get-Session).active.profileId -eq $settings.profiles[$i].id } 10
        Check "profile $($i + 1) picked" $ok
        if ($ok) { Test-Applied "profile $($i + 1) on the PC" }
        Start-Sleep 1
    }
    Close-Tab   # the last profile is the tablet's own
}

function Get-TabletProfileKey {
    $id = (Get-Session).active.profileId
    ConvertTo-Json ((Read-Shared $settingsFile | ConvertFrom-Json).profiles | Where-Object id -eq $id).display -Compress
}
function Test-SaveToProfile {
    $original = Get-TabletProfileKey
    Open-Tab 2
    $fps = (Get-Asked).Fps
    Test-Change @{ Fps = (Get-TestValues 'Fps')[0] } 'FPS changed before saving'
    Press x; Press a
    Check 'Save to profile writes it' (Wait-Until { (Get-TabletProfileKey) -ne $original } 10)
    Test-Change @{ Fps = $fps } 'FPS back before saving'
    Press x; Press a
    Check 'Save to profile puts it back' (Wait-Until { (Get-TabletProfileKey) -eq $original } 10)
    Close-Tab
}

function Test-ProblemTab {
    $mark = Get-LogMark
    Open-Tab 6; Press down -Times 2
    Press a
    Check 'Mark problem answered in the log' (Wait-Until { (Get-LogSince $mark) -match '(?i)problem|evidence' } 15)
    Start-Sleep 2; Close-Tab
}

function Test-LookOnlyTabs {
    foreach ($tab in @{ Name = 'windows'; Index = 3 }, @{ Name = 'control'; Index = 5 }) {
        Open-Tab $tab.Index
        Keep-Shot "tab-$($tab.Name)" -Asked
        Note "tab $($tab.Name): look at the screenshot"
        Close-Tab
    }
}

# The rows are the app's factory order (ShortcutsSettings.cs), told by the tests: a wrong row once sent Alt + F4 for Alt + Tab
# and ended the stream. The RTSS row left this screen in I41b (D-E2E-ATALHO-LINHA).
function Test-Shortcuts {
    $mark = Get-LogMark
    Open-Tab 4; Press down -Times 2; Press a   # "Desktop" (Win+D)
    $sent = Wait-Until { (Get-LogSince $mark) -match "shortcut: sent '[^']*' \(Win \+ D\)" } 6
    Check 'the app sent Win+D (the right row was chosen)' $sent
    if (-not $sent) { return }   # another row was sent: do not press more shortcuts blind (Alt + F4 closes Playnite)
    Check 'shortcut Win+D leaves Playnite' (Wait-Until { (Get-ForegroundName) -notmatch 'Playnite' } 6) (Get-ForegroundName)
    Start-Sleep 1
    $mark = Get-LogMark
    Open-Tab 4; Press down; Press a   # "Switch window" (Alt+Tab)
    Check 'the app sent Alt+Tab (the right row was chosen)' (Wait-Until { (Get-LogSince $mark) -match "shortcut: sent '[^']*' \(Alt \+ Tab\)" } 6)
    Check 'shortcut Alt+Tab returns to Playnite' (Wait-Until { (Get-ForegroundName) -match 'Playnite' } 6) (Get-ForegroundName)
}

function Test-RestoreNow {
    Open-Tab 6; Press a; Press a
    Check 'Restore now puts the PC back' (Wait-Until { Test-Baseline } 30) (Format-PcState (Get-PcState))
    Close-Tab
}

# ---- Session ------------------------------------------------------------------------------------------------------------

function Start-Stream {
    $script:padReady = $false
    $mark = Get-LogMark
    $script:streamMark = $mark
    Invoke-Stream | Out-Null
    $applied = Wait-Until { (Get-Session) -and (Get-LogSince $mark) -match "op 'session-start', ok True" } 30
    Check 'session started and applied' $applied
    # With no session, a game opened from here counts as "opened before the stream": the app never closes it.
    if (-not $applied) { throw 'BLOCK' }
    Test-Applied 'the tablet profile is on the PC'
    Check 'black backdrop up for the session' (Wait-Until { (Get-LogSince $mark) -match 'backdrop: shown' } 15)
    Wait-Until { (Get-LogSince $mark) -match 'curtain#\d+: left' } 40 | Out-Null   # A on the curtain would be lost
    Start-Sleep 4
    Open-PlayniteList
}
function Suspend-Stream { Invoke-Pause | Out-Null; Start-Sleep 6 }
function Resume-Stream { $script:padReady = $false; Invoke-Resume | Out-Null; Start-Sleep 6 }
function Stop-Session([string]$When) {
    # A press that leaked from the overlay can change Playnite's filter preset: put the person's one back, and the view.
    if ((Test-StreamShown) -and (Get-ForegroundName) -match 'Playnite') {
        Press b; Start-Sleep 1; Reset-PlayniteList
        if (-not $personRow) { Press b; Start-Sleep 1 }
    }
    Invoke-Quit | Out-Null
    Test-Restored $When
    if ($DesktopFirst) {
        Check "Playnite window mode back $When" (Wait-Until { Get-Process Playnite.DesktopApp -ErrorAction SilentlyContinue } 30)
    }
    # The last word of the session's log, not one after the quit: "Restore now" takes it down earlier.
    Check "black backdrop gone $When" (Wait-Until {
            @([regex]::Matches((Get-LogSince $script:streamMark), 'backdrop: (shown|taken down)'))[-1].Value -match 'taken down' } 15)
}

# The view the person had, at the end of the run. After a game Playnite's list stays on it, looks like the first picture in
# neither view, and a session may end in the wrong one; only Playnite's setting tells, once it closed. A short stream fixes it.
function Restore-PersonView {
    Wait-Until { -not (Get-Session) -and -not (Get-Process Playnite.FullscreenApp -ErrorAction SilentlyContinue) } 60 | Out-Null
    if ((Test-RowView) -eq $personRow) { return }
    Note "Playnite's list ended in the other view; a short stream puts it back"
    try { Start-Stream; if (-not $personRow) { Press b; Start-Sleep 1 } }
    catch { Note "it was not put back: $(Hide-Private $_.Exception.Message)" }
    finally { Invoke-Cleanup }
}

# ---- Blocks -------------------------------------------------------------------------------------------------------------

function Invoke-ControllerBlock {
    Test-Case '13' 'aviso de esperando o controle (I33)' {
        Test-ControllerWait
        Stop-Session 'after the controller wait'
    }
}

function Invoke-AnimationBlock {
    Test-Case '14' 'o overlay desliza para abrir e fechar' {
        Start-Stream
        Start-Sleep 2
        Test-OverlayAnimation
        Stop-Session 'after the animation check'
    }
}

function Invoke-ListBlock {
    Test-Case '01' 'overlay logo que a lista de jogos abre' {
        Start-Stream
        Test-PlayniteResponds 'at the start'
        Test-PlayniteDeaf 'on the list'
        Test-PlayniteResponds 'after closing the overlay'
    }
    Test-Case '06' 'sem jogo: resolução, HDR e FPS um de cada vez' { Test-AdjustOneByOne }
    Test-Case '07' 'sem jogo: os três de uma vez' { Test-AdjustTogether }
    Test-Case '10a' 'sem jogo: perfis e salvar no perfil' { Test-ProfilesTab; Test-SaveToProfile }
    Test-Case '10b' 'sem jogo: pacote, problema, atalhos e outras abas' {
        Test-Package; Test-ProblemTab; Test-Shortcuts; Test-LookOnlyTabs; Test-PlayniteResponds 'after the overlay'
    }
    Test-Case '10e' 'sem jogo: linha Mouse do overlay' { Test-MouseRow }
    Test-Case '10c' 'sem jogo: Restaurar agora e sair' { Test-RestoreNow; Stop-Session 'after quitting' }
    Test-Case '10d' 'restaurar pelo menu do Playnite' {
        if (-not $jrMap.rescueMenu.press) { throw 'rescueMenu is not in jr-map.json.' }
        Start-Stream
        $mark = Get-LogMark
        foreach ($button in $jrMap.rescueMenu.press) { Press $button; Start-Sleep -Milliseconds 700 }
        Check 'the app took the request' (Wait-Until { (Get-LogSince $mark) -match '#6201' } 15)
        Check 'PC restored from the menu' (Wait-Until { Test-Baseline } 30) (Format-PcState (Get-PcState))
        Stop-Session 'after the menu restore'
    }
}

function Invoke-SessionBlock {
    Test-Case '03' 'sem jogo: Voltar ao Moonlight e retomar' {
        Start-Stream
        Suspend-Stream
        Check 'PC restored while away' (Wait-Until { Test-Baseline } 30) (Format-PcState (Get-PcState))
        Resume-Stream
        Test-Applied 'profile back after resuming'
        Test-PlayniteResponds 'after resuming'
    }
    Test-Case '04' 'Sair do Jogo pelo Moonlight' { Stop-Session 'after quitting' }
    Test-Case '05' 'nova transmissão: overlay na lista' {
        Start-Stream
        Test-PlayniteDeaf 'after reconnecting'
        Stop-Session 'after the second session'
    }
}

# Picks the game on Playnite's list and waits for it to take the front by itself (D-JOGO-ATRAS-DO-PLAYNITE).
# Puts Playnite's selection on $Jr and opens nothing. False: it was not found, and the case says so.
function Find-Game([string]$Jr, [int]$Right) {
    Reset-PlayniteList
    # On another view (or on Playnite's "game running" screen), "right N times" would open some other game.
    if ($script:listView -and (Compare-ScreenPrint $script:listView (Get-ScreenPrint)) -gt 25) {
        Check "Playnite's list on screen to open $Jr" $false 'nothing was pressed'
        return $false
    }
    $found = Select-Game $Right $jrMap.$Jr.id
    if (-not $found) { Reset-PlayniteList; $found = Select-Game $Right $jrMap.$Jr.id }   # a late press may have gone past it
    Check "$Jr is the game selected on Playnite's list" $found $(if (-not $found) { 'nothing was opened; check its "right" and "id" in jr-map.json' })
    return $found
}

function Open-Game([string]$Jr, [int]$Right, [string[]]$Programs) {
    $mark = Get-LogMark
    if (-not (Find-Game $Jr $Right)) { return $false }
    $before = Get-LastGameStart
    Press a; Start-Sleep 2; Press a
    if ((Wait-Until { (Get-LastGameStart) -ne $before } 20) -and -not (Test-LastStart @($jrMap.$Jr.id))) {
        Check "the game Playnite started is $Jr" $false 'it is another one: the test stops here; see whether it is still open'
        throw 'CANCELLED'
    }
    $ok = Wait-Until { $Programs -contains (Get-ForegroundName) } 120
    $behind = @(Get-Process -Name $Programs -ErrorAction SilentlyContinue).Count -gt 0
    Check "$Jr is in front" $ok $(if (-not $ok) { "in front: $(Get-ForegroundName); $(if ($behind) { 'the game is running behind' } else { 'the game is not running' })" })
    Check "the curtain did not give up waiting for $Jr" ((Get-LogSince $mark) -notmatch 'gave up waiting')
    # Left running behind, it would spoil the next blocks.
    if (-not $ok -and $behind) { Stop-Process -Name $Programs -Force -ErrorAction SilentlyContinue }
    return $ok
}

# The game's own menu is on screen: its points are white in two looks.
function Test-QuitMenu($Bar) {
    foreach ($look in 1, 2) {
        $print = Get-ScreenPrint
        foreach ($point in $Bar) { if ($print[$point[1] * 96 + $point[0]] -lt 190) { return $false } }
        Start-Sleep -Milliseconds 700
    }
    return $true
}

# Leaves by the game's own menu, as the person does. False when the menu never showed.
function Invoke-QuitByMenu([string]$Jr, $Quit) {
    # A change of HDR with the game open came before the game that stayed stuck (D-JOGO-PRESO-APOS-SAIR).
    Open-Tab 2
    $hdr = (Get-Asked).Hdr
    Test-Change @{ Hdr = (Get-TestValues 'Hdr')[0] } 'HDR changed before leaving'
    Test-Change @{ Hdr = $hdr } 'HDR back before leaving'
    Close-Tab
    $found = $false
    foreach ($try in 1..12) {
        if (Test-QuitMenu $Quit.bar) { $found = $true; break }
        Press a; Start-Sleep 10
    }
    if (-not $found) { Note "${Jr}: its menu was never recognized; left by closing the window instead"; return $false }
    foreach ($button in $Quit.press) { Press $button; Start-Sleep -Milliseconds 700 }
    Start-Sleep 2
    Keep-Shot "quit-$Jr"
    foreach ($button in $Quit.confirm) { Press $button }
    return $true
}

# Leaving from inside the game, by its menu when jr-map.json tells how; otherwise the PC closes the window, as the
# game's own "quit" does (the app is not asked either way).
function Test-QuitFromInside([string]$Jr, [string]$Game) {
    $mark = Get-LogMark
    $byMenu = $jrMap.$Jr.quit -and (Invoke-QuitByMenu $Jr $jrMap.$Jr.quit)
    $script:gone = $false
    $looks = @(Watch-Screen "inside-$Jr" {
            if (-not $byMenu) {
                Get-Process -Name $Game -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 } | ForEach-Object { $_.CloseMainWindow() }
            }
            # The PC cannot close an administrator game's window: nothing to judge then. JR2 is one, and João left it from
            # inside by hand (2026-12-22): no note for it.
            $script:deaf = -not $byMenu -and -not (Wait-Until { -not (Get-Process -Name $Game -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 }) } 10)
            if ($script:deaf) { return }
            $asked = [System.Diagnostics.Stopwatch]::StartNew()
            $script:gone = Wait-Until { -not (Get-Process -Name $Game -ErrorAction SilentlyContinue) } 90
            $script:goneSeconds = [int]$asked.Elapsed.TotalSeconds
            Start-Sleep 8
        })
    if ($script:deaf) {
        if ($Jr -ne 'JR2') { Note "${Jr}: it did not obey the window close (administrator game?); needs its menu in jr-map.json" }
        return
    }
    Check "$Jr process ends after leaving from inside" $script:gone "$($script:goneSeconds) s; known: D-JOGO-PRESO-APOS-SAIR"
    if (-not $script:gone) { Stop-Process -Name $Game -Force -ErrorAction SilentlyContinue; Start-Sleep 5 }
    Check "curtain shown when $Jr is left from inside" ((Get-LogSince $mark) -match 'curtain#\d+: shown \((Close|GameEnded)\)') 'known: D-CORTINA-SAIDA-PELO-JOGO'
    Test-NoConsole $looks "while $Jr was left from inside"
    Check 'Playnite back in front' (Wait-Until { (Get-ForegroundName) -match 'Playnite' } 20) (Get-ForegroundName)
}

# ---- Window mode (D-MODO-JANELA-NAO-ENCERRA) ----------------------------------------------------------------------------

# Whether Playnite's question to switch to window mode is on the screen (D-E2E-DIALOGO-MODO-JANELA). Playnite shows no
# controls to Windows (UI Automation sees an empty window), so it is told by colour in the print of the screen, whose
# layout is fixed: the white "Yes" button (focused) and the dark "No" button next to it, on the 96x54 print.
function Test-PlayniteQuestion {
    if (-not (Get-Process Playnite.FullscreenApp -ErrorAction SilentlyContinue)) { return $false }
    $p = Get-ScreenPrint
    ($p[29 * 96 + 30] -gt 180) -and ($p[29 * 96 + 35] -gt 180) -and ($p[29 * 96 + 43] -lt 80)
}

# Asked to switch to window mode while a task runs in the background (such as the library update right after Playnite
# opens), Playnite first asks whether to cancel it, with "Yes" focused. A answers it, as the person would; Enter on the
# PC only if A did not, so the test never hangs on it.
function Confirm-WindowModeQuestion {
    Wait-Until { (Test-PlayniteQuestion) -or -not (Get-Process Playnite.FullscreenApp -ErrorAction SilentlyContinue) } 15 | Out-Null
    if (-not (Test-PlayniteQuestion)) { return }
    Note 'Playnite asked to cancel a background task before switching to window mode'
    Press a
    $answered = Wait-Until { -not (Test-PlayniteQuestion) } 5
    Check "Playnite's question answered with A" $answered
    if (-not $answered) { Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.SendKeys]::SendWait('{ENTER}') }
}

function Invoke-DesktopModeBlock {
    Test-Case '16' 'Mudar para o modo janela encerra a transmissao' {
        Start-Stream
        # Asked from the PC, which Playnite handles as its menu item: that item sits next to "shut down the system",
        # one press too many away.
        $exe = Join-Path $env:LOCALAPPDATA 'Playnite\Playnite.DesktopApp.exe'
        Start-Process $exe
        Confirm-WindowModeQuestion
        Check 'Playnite window mode opened' (Wait-Until { Get-Process Playnite.DesktopApp -ErrorAction SilentlyContinue } 40)
        $ended = Wait-Until { -not (Get-Session) } 40
        Check 'the stream ended by itself' $ended 'known: D-MODO-JANELA-NAO-ENCERRA'
        if (-not $ended) {
            # Over window mode the overlay must not treat Playnite as the game (D-OVERLAY-CONGELA-MODO-JANELA).
            $mark = Get-LogMark
            try { Open-Overlay; Start-Sleep 1; Close-Overlay } catch { Note 'the overlay did not open over window mode' }
            Check 'window mode is not frozen by the overlay' ((Get-LogSince $mark) -notmatch "paused (the launcher )?'Playnite\.DesktopApp'")
            Invoke-Quit | Out-Null
        }
        Test-Restored 'after switching to window mode'
        Start-Sleep 10   # Sunshine ends what is left 5 s after it asks
        # Open before the stream: it comes back. Otherwise Playnite ends closed, as it was (ADR 0062, addendum 11).
        $desktopOpen = [bool](Get-Process Playnite.DesktopApp -ErrorAction SilentlyContinue)
        if ($DesktopFirst) { Check 'window mode stays open afterwards' $desktopOpen 'D-MODO-JANELA-FECHADO-NO-FIM' }
        else { Check 'window mode ends closed, as before the stream' (-not $desktopOpen) }
        # The next block needs Playnite closed (or window mode open, with -DesktopFirst).
        if (-not $DesktopFirst) {
            Start-Process $exe -ArgumentList '--shutdown'
            Check 'Playnite closed for the next block' (Wait-Until { -not (Get-Process Playnite.* -ErrorAction SilentlyContinue) } 30)
        }
    }
}

# app.log of a closing: from the curtain going up to Playnite saying the game stopped, the curtain never left.
$coveredUntilStopped = '(?s)curtain#\d+: (shown \(Close\)|now Close)(?:(?!curtain#\d+: left).)*?curtain#\d+: notice: Stopped'

# Before any game is opened: each one of this run is found on the list, by its id. One that is not found ends the test.
function Invoke-FindBlock([string[]]$Jrs) {
    Test-Case '00' 'os jogos do teste estão na lista (nenhum é aberto)' {
        Start-Stream
        $missing = 0
        foreach ($jr in $Jrs) { if (-not (Find-Game $jr $jrMap.$jr.right)) { $missing++ } }
        Stop-Session 'after finding the games'
        if ($missing) { throw 'CANCELLED' }
    }
}

function Invoke-GameBlock([string]$Jr) {
    $right = $jrMap.$Jr.right
    $programs = @($games.PSObject.Properties | Where-Object Value -eq $Jr | ForEach-Object { $_.Name -replace '\.exe$' })
    $number = [int]($Jr -replace '\D')
    $script:game = $null
    Test-Case "02-$Jr" "$Jr abre pelo Playnite" {
        if ($null -eq $right -or -not $programs) { throw "$Jr is not in jr-map.json and matriz-local.json." }
        $mark = Get-LogMark
        Start-Stream
        $ok = Open-Game $Jr $right $programs
        if (-not $ok) { throw 'without the game the other cases of this block mean nothing.' }
        $script:game = Get-ForegroundName
        Start-Sleep 25   # menus and loading
        Test-PlayniteSound 'muted' "with $Jr open"
        Check 'curtain shown and gone' ((Get-LogSince $mark) -match 'curtain#\d+: shown' -and (Get-LogSince $mark) -match 'curtain#\d+: left')
    }
    if (-not $script:game) { try { Invoke-Cleanup } catch { }; return }
    Test-Case "17-$Jr" "${Jr}: aviso falso de 'parou' com o jogo à frente não cobre" {
        $notice = Join-Path $appData 'playnite-event.json'
        $mark = Get-LogMark
        $json = '{ "schemaVersion": 1, "event": "stopped", "name": "E2E false stop", "source": "", "installDirectory": "", "coverPath": "", "at": "' + [DateTimeOffset]::UtcNow.ToString('O') + '" }'
        [IO.File]::WriteAllText($notice, $json)
        Start-Sleep 8
        $log = Get-LogSince $mark
        Check "${Jr}: aviso 'parou' ignorado com o jogo à frente" ($log -match 'stopped ignored')
        Check "${Jr}: cortina não abriu" (-not ($log -match 'curtain#\d+: shown \(GameEnded\)'))
        Check "$Jr ainda à frente" ((Get-ForegroundName) -eq $script:game) (Get-ForegroundName)
    }
    Test-Case "19-$Jr" "${Jr}: atrás do jogo, o Playnite não ouve o controle" { Test-PlayniteBehind $Jr 'after opening it' }
    Test-Case "12-$Jr" "${Jr}: tempo para abrir o overlay" {
        $looks = @(Watch-Screen "openings-$Jr" { Test-OverlayOpening })
        Test-NoConsole $looks "while the overlay opened and closed over $Jr"
        Check "$Jr still in front after the overlay" (Wait-Until { (Get-ForegroundName) -eq $script:game } 10) (Get-ForegroundName)
    }
    Test-Case "08-$Jr" "${Jr}: resolução, HDR e FPS" { Test-AdjustOneByOne; Test-AdjustTogether }
    Test-Case "10-$Jr" "${Jr}: perfis e pacote pelo overlay" { Test-ProfilesTab; Test-Package }
    Test-Case "03-$Jr" "${Jr}: Voltar congela o jogo; retomar solta" {
        Suspend-Stream
        # The app freezes a game only with the overlay; nothing is decided for a disconnect, so this is only told.
        if (Wait-Until { Test-Frozen $script:game } 30) { Note 'the game is frozen while away' }
        else { Note 'the game keeps running while away (the app freezes it only with the overlay)' }
        Resume-Stream
        Check 'game running after resuming' (Wait-Until { -not (Test-Frozen $script:game) } 30)
        Test-Applied 'profile back after resuming'
        Test-PlayniteBehind $Jr 'after resuming'
    }
    Test-Case "09-$Jr" "${Jr}: fechar o jogo e conferir o controle" {
        $mark = Get-LogMark
        if ($number % 2) {   # odd games: Back to Playnite, then Close game, both from the overlay
            Open-Overlay; Press a
            Check 'Back to Playnite puts Playnite in front' (Wait-Until { (Get-ForegroundName) -match 'Playnite' } 15) (Get-ForegroundName)
            Check 'game frozen behind Playnite' (Wait-Until { Test-Frozen $script:game } 10)
            Test-PlayniteDeaf 'with the game frozen'
            Open-Overlay; Press down; Press a; Press a
        } else {             # even games: the close combo (View + Y)
            $looks = @(Watch-Screen "close-$Jr" { Press 'view,y' -Hold 6500 })   # closes on release; an A after it would start the game again in Playnite
            Test-CloseBar $looks
            Test-NoConsole $looks "while $Jr closed by the combo"
        }
        Check 'game closed' (Wait-Until { -not (Get-Process -Name $script:game -ErrorAction SilentlyContinue) } 40)
        Start-Sleep 8
        # The stream was paused and resumed before this case: the app must still know that Playnite runs the game.
        Check 'the curtain waited for Playnite to let go of the game' ((Get-LogSince $mark) -match $coveredUntilStopped) 'known: D-CORTINA-FECHAR-APOS-RETOMADA'
        Check 'Playnite back in front' ((Get-ForegroundName) -match 'Playnite') (Get-ForegroundName)
        Test-PlayniteSound 'audible' "after $Jr closed"
        Test-PlayniteResponds 'after leaving the game'
    }
    Test-Case "15-$Jr" "${Jr}: sair por dentro do jogo mostra a cortina" {
        # After a game Playnite may keep it selected, and "right N times" counts from the first one: only a new stream
        # is sure to open the list afresh (D-E2E-LISTA-NAO-VOLTA).
        Stop-Session "before leaving $Jr from inside"
        Start-Stream
        if (-not (Open-Game $Jr $right $programs)) { return }
        $inside = Get-ForegroundName
        Start-Sleep 25
        Test-QuitFromInside $Jr $inside
    }
    Test-Case "04-$Jr" "${Jr}: Sair do Jogo pelo Moonlight" { Stop-Session "after $Jr" }
}

# ---- The curtain, many times over (E23) ----------------------------------------------------------------------------------

# From the moment the PC answered the stream until the game closed, only what belongs there was on the screen.
function Test-NoWindows($Looks, [string]$Jr, $From, $To) {
    if (-not $From -or -not $To) { Check 'the time to judge was told in app.log' $false; return }
    $seen = Measure-ScreenWatch $Looks @('SunshineHelper', 'backdrop', 'Playnite.FullscreenApp', $Jr) $From $To
    Check 'the screen was watched the whole time' $seen.complete "$([int]($To - $From).TotalSeconds) s; longest pause $($seen.longestGapMs) ms"
    Check 'nothing of Windows on the screen' (-not $seen.shown) (Format-ScreenSpans $seen.shown)
    if ($seen.flashes) { Note "on the screen for under 50 ms: $(Format-ScreenSpans $seen.flashes)" }
    if ($seen.drawnOver) { Note "drawn over the screen by other tools, not a window: $($seen.drawnOver -join ', ')" }
}

# One round: a new stream, the game from Playnite's list, close it (odd rounds from the overlay, even ones by View + Y)
# and quit. What the PC shows after the quit is not judged: nobody sees it.
function Invoke-CurtainRound([string]$Jr, [int]$Number, [int]$Right, [string[]]$Programs) {
    Test-Case ('18-{0}-{1:00}' -f $Jr, $Number) "${Jr}: conectar, abrir e fechar sem o Windows aparecer (volta $Number)" {
        $script:from = $null; $script:to = $null
        $looks = @(Watch-Front {
                $mark = Get-LogMark
                try {
                    Start-Stream
                    $script:from = Get-LogTime (Get-LogSince $mark) "op 'session-start', ok True"
                    Check 'curtain shown when connecting' ((Get-LogSince $mark) -match 'curtain#\d+: shown \(Connect\)')
                    if (Open-Game $Jr $Right $Programs) {
                        Start-Sleep 25   # menus and loading
                        $game = Get-ForegroundName
                        $closing = Get-LogMark
                        if ($Number % 2) {
                            Open-Overlay; Press a   # Back to Playnite
                            Check 'Back to Playnite puts Playnite in front' (Wait-Until { (Get-ForegroundName) -match 'Playnite' } 15) (Get-ForegroundName)
                            Open-Overlay; Press down; Press a; Press a   # Close game, and yes
                        } else { Press 'view,y' -Hold 6500 }
                        Check 'game closed' (Wait-Until { -not (Get-Process -Name $Programs -ErrorAction SilentlyContinue) } 40) "in front before: $game"
                        Check 'the curtain left after the game' (Wait-Until { (Get-LogSince $closing) -match '(?s)curtain#\d+: (shown \(Close\)|now Close).*curtain#\d+: left' } 40)
                        Start-Sleep 5
                        Check 'the curtain waited for Playnite to let go of the game' ((Get-LogSince $closing) -match $coveredUntilStopped)
                        Check 'Playnite back in front' ((Get-ForegroundName) -match 'Playnite') (Get-ForegroundName)
                    }
                } finally {
                    $script:to = Get-Date
                    if (Get-Session) { Stop-Session "after round $Number" }
                }
            })
        Test-NoWindows $looks $Jr $script:from $script:to
        # Left open, the reference game this round opened would spoil the next one.
        $left = @(Get-Process -Name $Programs -ErrorAction SilentlyContinue)
        Check 'no game left for the next round' ($left.Count -eq 0)
        $left | Stop-Process -Force -ErrorAction SilentlyContinue
    }
}

function Invoke-CurtainBlock([string]$Jr) {
    $programs = @($games.PSObject.Properties | Where-Object Value -eq $Jr | ForEach-Object { $_.Name -replace '\.exe$' })
    if ($null -eq $jrMap.$Jr.right -or -not $programs) { throw "$Jr is not in jr-map.json and matriz-local.json." }
    $failed = 0
    foreach ($n in 1..$Rounds) {
        Invoke-Block { Invoke-CurtainRound $Jr $n $jrMap.$Jr.right $programs }
        if ((Get-CaseResult $results[$results.Count - 1].Checks) -eq 'fail') { $failed++ } else { $failed = 0 }
        if ($failed -ge 3) { Write-Host "${Jr}: three rounds in a row failed, its other rounds did not run."; return }
    }
}

function Invoke-LauncherCheck {
    $opened = @([regex]::Matches((Get-LogSince $startMark), 'silent launcher (\w+): opened') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
    if (-not $opened) { return }   # no launcher was opened by the app (Steam was already open, or no game needed it)
    Test-Case '11' 'lojas fecham sozinhas 5 min depois (espere)' {
        foreach ($id in $opened) {
            Check "$id asked to quit" (Wait-Until { (Get-LogSince $startMark) -match "silent launcher ${id}: asked to quit" } 420)
        }
    }
}

# A block whose session did not apply ends the stream; the next block starts a new one.
function Invoke-Block([scriptblock]$Body) {
    try { & $Body }
    catch {
        if ($_.Exception.Message -ne 'BLOCK') { throw }
        Write-Host 'block stopped: ending the stream before the next one.'
        Invoke-Cleanup
        Wait-Until { -not (Get-Session) } 60 | Out-Null
    }
}

# ---- Run ----------------------------------------------------------------------------------------------------------------

Remove-Item $cancelFile -ErrorAction SilentlyContinue
Get-Device
$problems = @()
if (-not (Get-Process SunshineHelper -ErrorAction SilentlyContinue)) { $problems += 'the app is not running' }
$playniteOpen = if ($DesktopFirst) { 'Playnite.FullscreenApp' } else { 'Playnite.*' }
if (Get-Process $playniteOpen -ErrorAction SilentlyContinue) { $problems += 'close Playnite first (D-STREAM-NAO-PARA)' }
$playniteDesktop = Join-Path $env:LOCALAPPDATA 'Playnite\Playnite.DesktopApp.exe'
if ($DesktopFirst -and -not (Test-Path $playniteDesktop)) { $problems += 'Playnite.DesktopApp.exe not found' }
if (Get-Session) { $problems += 'a session is still open on this PC' }
if (-not (Test-Path $rtssProfile)) { $problems += 'RTSS profile not found' }
if ($problems) { throw "cannot start: $($problems -join '; ')." }
if (Get-Process steam -ErrorAction SilentlyContinue) { Write-Warning 'Steam is open: the "Steam closes by itself" check will not run.' }

if (-not (Request-Authorization)) { Write-Host 'not authorized: nothing was done.'; return }
if ($DesktopFirst -and -not (Get-Process Playnite.DesktopApp -ErrorAction SilentlyContinue)) {
    Start-Process $playniteDesktop; Start-Sleep 20   # window mode open before the stream (ADR 0062, addendum 10)
}
$baseline = Get-PcState
$personRow = Test-RowView
$settings = Read-Shared $settingsFile | ConvertFrom-Json
Copy-Item $settingsFile (Join-Path $runDir 'settings-before.json')
$jrMapFile = Join-Path $stateDir 'jr-map.json'
$jrMap = if (Test-Path $jrMapFile) { Get-Content $jrMapFile -Raw | ConvertFrom-Json }
$games = (Read-Shared (Join-Path $appData 'matriz-local.json') | ConvertFrom-Json).jogos
$startMark = Get-LogMark
$appVersion = (Get-Process SunshineHelper | Select-Object -First 1).MainModule.FileVersionInfo.ProductVersion
Write-Host "before: $(Format-PcState $baseline) · report in $runDir"

$watcher = Start-CancelWatcher
$clock.Restart()   # the time of the test, not of the authorization window
$script:startedAt = Get-Date
$run = @{ State = 'running'; Started = $script:startedAt; Seconds = 0; Blocks = $Only; Script = Get-ScriptBuild; App = Get-AppBuild $appVersion }
Set-Status 'running' 'preparando'
Start-Process powershell -WindowStyle Hidden -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File',
    "`"$(Join-Path $PSScriptRoot 'tablet_status.ps1')`"", '-StatusFile', "`"$statusFile`"", '-ParentId', $PID, '-CancelFile', "`"$cancelFile`""
$script:cancelArmed = $true
try {
    if ($jrs) { Invoke-Block { Invoke-FindBlock $jrs } }
    if ($Only -contains 'controle') { Invoke-Block { Invoke-ControllerBlock } }
    if ($Only -contains 'animacao') { Invoke-Block { Invoke-AnimationBlock } }
    if ($Only -contains 'lista') { Invoke-Block { Invoke-ListBlock } }
    if ($Only -contains 'sessao') { Invoke-Block { Invoke-SessionBlock } }
    if ($Only -contains 'janela') { Invoke-Block { Invoke-DesktopModeBlock } }
    foreach ($jr in $Only | Where-Object { $_ -match '^JR\d$' }) { Invoke-Block { Invoke-GameBlock $jr } }
    foreach ($block in $Only | Where-Object { $_ -match '^cortina-JR\d$' }) { Invoke-CurtainBlock ($block -replace '^cortina-') }
    Invoke-LauncherCheck
} catch {
    if ($_.Exception.Message -ne 'CANCELLED') { $run.State = 'error'; throw }
    $run.State = 'cancelled'
    Write-Host 'cancelled: ending the session and putting the PC back.'
} finally {
    $script:cancelArmed = $false
    Test-Case 'fim' 'encerrando e conferindo o PC' {
        try { if (Test-StreamShown) { Press b -Times 2 } } catch { }   # an overlay left open
        Invoke-Cleanup
        if ($run.State -eq 'running') { Restore-PersonView }   # not when the person asked to stop
        Test-Restored 'at the end'
        $left = @($games.PSObject.Properties | ForEach-Object { $_.Name -replace '\.exe$' } | Where-Object { Get-Process -Name $_ -ErrorAction SilentlyContinue })
        Check 'no game process left behind' ($left.Count -eq 0) ($left -join ', ')
        Check "Playnite's list in the view it was" (Wait-Until { (Test-RowView) -eq $personRow } 15) 'D-E2E-VISTA-GRADE; B on the list changes it'
        $log = Get-LogSince $startMark
        $errors = @($log -split "`n" | Where-Object { $_ -match '\[(ERROR|FATAL)\]' })
        # A resolution the video driver refuses is logged as an error, but the app handles it (see Test-Applied).
        $refusals = @($errors | Where-Object { $_ -match 'DISP_CHANGE_BADMODE' })
        $errors = @($errors | Where-Object { $_ -notmatch 'DISP_CHANGE_BADMODE' })
        if ($refusals) { Note "$($refusals.Count) ERROR line(s) of a resolution the video driver refused, not counted" }
        Check 'no ERROR in app.log' ($errors.Count -eq 0) "$($errors.Count) line(s)"
        $now = Read-Shared $settingsFile | ConvertFrom-Json
        Check 'profiles as before' ((ConvertTo-Json $now.profiles -Depth 9 -Compress) -eq (ConvertTo-Json $settings.profiles -Depth 9 -Compress)) "backup: $runDir\settings-before.json"
    }
    if ($run.State -eq 'running') { $run.State = 'done' }
    Save-Report
    Set-Status 'done' 'fim'
    Start-Sleep -Seconds 20   # the box shows the result, then closes itself
    Stop-Process -Id $watcher.Id -ErrorAction SilentlyContinue
    Remove-Item $cancelFile -ErrorAction SilentlyContinue
    Write-Host ("total: {0:hh\:mm\:ss} · summary: {1}" -f $clock.Elapsed, (Join-Path $runDir 'summary.md'))
}
