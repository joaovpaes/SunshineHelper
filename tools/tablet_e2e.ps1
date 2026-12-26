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
#   animacao  the overlay slides in and out on Playnite's list (measured with tablet_watch.ps1), also with the cap in 60 (FL1)
#   lista   overlay on Playnite's list, the Adjust screen and every overlay function, with no game
#   sessao  pause, resume, quit and reconnect, with no game
#   JR1..   one reference game each: launch, adjust, pause, back to Playnite, close, and leaving from inside the game
#   janela  Playnite's "switch to window mode" must end the stream and leave window mode open
#   jogos   finds every reference game on Playnite's list and opens none (about 4 min). It also runs first, by itself,
#           whenever a game is going to be opened: one that is not found stops the test there
#   saida   the way out of a curtain that takes long (CE2), never run by default: about 4 min, with no game. Needs the switch
#           transitions.curtainExit on, and Steam open in the background for its second case
#   encerrar  what keeps the stream open after Playnite closed (CE3), never run by default: about 8 min, with no game and no store: a
#           program of pretend is left open in the stream (tablet_leftovers.ps1). Needs the switch closeGame.endLeftovers on
#   preso   a game that does not leave (CE1), never run by default: about 8 min, with a game of pretend (tablet_stuck.ps1). Needs the
#           switch closeGame.endStuck on
#   antes   ends a program that was open before the stream (CE4), never run by default: about 5 min, with programs of pretend. Needs the
#           switch overlay.endOpenedBefore on
#   desktop  the desktop mode (CE5), never run by default: about 5 min, with no game. Needs the switch overlay.desktopMode on; with
#           transitions.curtainExit on the third case is shorter. "desktop-JR1" is the mode over that game, about 3 min
#   copia-JR2  the first stream of the day (ADR 0017, section 9), never run by default: about 4 min, with that game. Playnite makes its automatic
#           backup and opens itself again, and the app must still freeze and close the administrator game. It runs before the finding of the
#           games, which would spend that stream; the game is found by its id here too. With no backup to make it opens nothing and fails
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
. (Join-Path $PSScriptRoot 'tablet_playnite.ps1')
. (Join-Path $PSScriptRoot 'tablet_overlay.ps1')
. (Join-Path $PSScriptRoot 'tablet_blocks.ps1')
. (Join-Path $PSScriptRoot 'tablet_leftovers.ps1')
. (Join-Path $PSScriptRoot 'tablet_desktop.ps1')
. (Join-Path $PSScriptRoot 'tablet_stuck.ps1')
. (Join-Path $PSScriptRoot 'tablet_backup.ps1')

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
$jrs = @($Only | Where-Object { $_ -match 'JR\d$' -and $_ -notlike 'copia-*' } | ForEach-Object { $_ -replace '^(cortina|desktop)-' } | Select-Object -Unique)
if ($Only -contains 'jogos') { $jrs = @(1..6 | ForEach-Object { "JR$_" }) }
if ($jrs) { $plan['00'] = 1 + 0.5 * $jrs.Count }
foreach ($block in $Only | Where-Object { $_ -match '^copia-JR\d$' }) { $plan["25-$($block -replace '^copia-')"] = 4 }
if ($Only -contains 'controle') { $plan += [ordered]@{ '13' = 2.5 } }
if ($Only -contains 'animacao') { $plan += [ordered]@{ '14' = 1; '14b' = 1.2 } }
if ($Only -contains 'lista') { $plan += [ordered]@{ '01' = 1; '06' = 1.2; '07' = 1.1; '10a' = 1; '10b' = 0.5; '10e' = 0.7; '10c' = 0.5; '10d' = 0.5 } }
if ($Only -contains 'sessao') { $plan += [ordered]@{ '03' = 1; '04' = 0.5; '05' = 1 } }
if ($Only -contains 'janela') { $plan += [ordered]@{ '16' = 2 } }
if ($Only -contains 'saida') { $plan += [ordered]@{ '19' = 1.8; '19b' = 1.5; '19c' = 0.5 } }
if ($Only -contains 'encerrar') { $plan += [ordered]@{ '20' = 1.5; '20b' = 1.5; '20c' = 1.7; '20d' = 1.5; '20e' = 1.7 } }
if ($Only -contains 'preso') { $plan += [ordered]@{ '23' = 3; '23b' = 2; '23c' = 2; '23d' = 2 } }
if ($Only -contains 'antes') { $plan += [ordered]@{ '24' = 5 } }
if ($Only -contains 'desktop') { $plan += [ordered]@{ '21' = 1.5; '21b' = 0.8; '21c' = 1; '21d' = 0.8; '21e' = 0.7 } }
foreach ($block in $Only | Where-Object { $_ -match '^desktop-JR\d$' }) { $plan["22-$($block -replace '^desktop-')"] = 3 }
foreach ($jr in $Only | Where-Object { $_ -match '^JR\d$' }) {
    foreach ($step in @(@('02', 2), @('17', 0.3), @('12', 0.5), @('08', 2.3), @('10', 0.5), @('03', 1), @('09', 0.5), @('15', 1.5), @('04', 0.5))) { $plan["$($step[0])-$jr"] = $step[1] }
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
    # Only the cases "02", "15", "18", "22" and "25" open a game: in the others, one that started took a press meant for the overlay.
    $gameAfter = Get-LastGameStart
    # A press that reached Playnite by accident may open any game: one that is not of the test ends it all.
    if ($gameAfter -and $gameAfter -ne $gameBefore -and -not (Test-LastStart @($jrMap.PSObject.Properties | ForEach-Object { $_.Value.id }))) {
        Check 'only games of the test were opened' $false 'Playnite started another game: the test stops here; see whether it is still open'
        Complete-Case $started $logMark $tabletMark
        if ($script:cancelArmed) { throw 'CANCELLED' }
        return
    }
    if ($Id -notlike '02*' -and $Id -notlike '15*' -and $Id -notlike '18*' -and $Id -notlike '22*' -and $Id -notlike '25*' -and $gameAfter -and $gameAfter -ne $gameBefore) {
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

# ---- Session ------------------------------------------------------------------------------------------------------------

function Start-Stream {
    $script:padReady = $false
    $mark = Get-LogMark
    $script:streamMark = $mark
    try { Invoke-Stream | Out-Null }
    catch {
        if ($_.Exception.Message -in 'CANCELLED', 'BLOCK') { throw }
        # With no stream the other cases of the block would act on the person's own screen.
        Check 'the stream opened on the tablet' $false (Hide-Private $_.Exception.Message)
        throw 'BLOCK'
    }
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
    # The last word of the session's log, not one after the quit: "Restore now" and the desktop mode take it down earlier.
    Check "black backdrop gone $When" (Wait-Until {
            @([regex]::Matches((Get-LogSince $script:streamMark), 'backdrop: (shown|taken down)|desktop mode: on'))[-1].Value -match 'taken down|mode: on' } 15)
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
    foreach ($block in $Only | Where-Object { $_ -match '^copia-JR\d$' }) { Invoke-Block { Invoke-BackupBlock ($block -replace '^copia-') } }
    if ($jrs) { Invoke-Block { Invoke-FindBlock $jrs } }
    if ($Only -contains 'controle') { Invoke-Block { Invoke-ControllerBlock } }
    if ($Only -contains 'animacao') { Invoke-Block { Invoke-AnimationBlock } }
    if ($Only -contains 'lista') { Invoke-Block { Invoke-ListBlock } }
    if ($Only -contains 'sessao') { Invoke-Block { Invoke-SessionBlock } }
    if ($Only -contains 'janela') { Invoke-Block { Invoke-DesktopModeBlock } }
    if ($Only -contains 'saida') { Invoke-Block { Invoke-ExitBlock } }
    if ($Only -contains 'encerrar') { Invoke-Block { Invoke-LeftoversBlock } }
    if ($Only -contains 'preso') { Invoke-Block { Invoke-StuckBlock } }
    if ($Only -contains 'antes') { Invoke-Block { Invoke-OldProgramBlock } }
    if ($Only -contains 'desktop') { Invoke-Block { Invoke-DesktopBlock } }
    foreach ($block in $Only | Where-Object { $_ -match '^desktop-JR\d$' }) { Invoke-Block { Invoke-DesktopGameBlock ($block -replace '^desktop-') } }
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
