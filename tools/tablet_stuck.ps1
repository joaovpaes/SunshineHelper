# A game that does not leave (CE1, addendum 14 of ADR 0016) and a program that was open before the stream (CE4, addendum 9 of ADR 0021), in
# the tablet test (tablet_e2e.ps1): the blocks `preso` and `antes`. Both use programs of pretend: no game is opened and nothing of the person
# is closed. Only functions; the settings of the run, Check and Note come from tablet_e2e.ps1, and the program left behind from
# tablet_leftovers.ps1.

# ---- The programs of pretend -------------------------------------------------------------------------------------------

# "keep": a game over the whole screen that refuses to close. "hide": one whose window goes, and that stays running without it. "old": a
# minimized window that refuses to close and has started "child", which shows none. Each ends by itself after 5 min, so that nothing is
# left behind if the test is cut short.
function New-PretendProgram([string]$Path) {
    New-Item -ItemType Directory -Force (Split-Path $Path) | Out-Null
    Add-Type -OutputAssembly $Path -OutputType WindowsApplication -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @"
using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
static class Pretend {
    [STAThread] static void Main(string[] args) {
        var end = new System.Threading.Timer(delegate { Environment.Exit(0); }, null, 300000, -1);
        string mode = args[0];
        if (mode == "child") System.Threading.Thread.Sleep(-1);
        if (mode == "old") Process.Start(new ProcessStartInfo(Application.ExecutablePath, "child") { UseShellExecute = false });
        var form = new Form { Text = "SunshineHelper: programa de teste", BackColor = Color.FromArgb(24, 48, 72), Width = 900, Height = 500 };
        if (mode == "old") form.WindowState = FormWindowState.Minimized;
        else { form.FormBorderStyle = FormBorderStyle.None; form.WindowState = FormWindowState.Maximized; }
        form.FormClosing += delegate(object sender, FormClosingEventArgs e) { e.Cancel = true; if (mode == "hide") form.Hide(); };
        Application.Run(form);
        GC.KeepAlive(end);
    }
}
"@
}

# ---- The game ----------------------------------------------------------------------------------------------------------

$pretendName = 'Teste do jogo preso'
function Get-RecordPath { Join-Path $appData 'playnite-game.json' }

# What Playnite's extension writes about a game: the notice of what happened and, while the game runs, its record.
function Send-GameNotice([string]$What) {
    $folder = Join-Path $runDir 'game'
    $at = [datetime]::UtcNow.ToString('o')
    $text = [System.Text.UTF8Encoding]::new($false)
    $notice = [ordered]@{ schemaVersion = 1; event = $What; name = $pretendName; installDirectory = $folder; source = ''; coverPath = ''; at = $at }
    if ($What -eq 'started') {
        $record = [ordered]@{ schemaVersion = 2; name = $pretendName; processId = $script:leftover.Id; installDirectory = $folder; source = ''; coverPath = ''; startedAt = $at }
        [System.IO.File]::WriteAllText((Get-RecordPath), (ConvertTo-Json $record -Compress), $text)
        return
    }
    [System.IO.File]::WriteAllText((Join-Path $appData 'playnite-event.json'), (ConvertTo-Json $notice -Compress), $text)
}

# Opened by Playnite, as a game would be: the curtain waits for its window, and it belongs to the stream.
function Start-PretendGame([string]$Mode) {
    if (Test-Path -LiteralPath (Get-RecordPath)) { throw 'Playnite says that a game is open already.' }
    $program = Join-Path $runDir 'game\ShTestGame.exe'
    if (-not (Test-Path -LiteralPath $program)) { New-PretendProgram $program }
    $playnite = Get-Process Playnite.FullscreenApp -ErrorAction Stop | Select-Object -First 1
    $mark = Get-LogMark
    Send-GameNotice 'starting'
    Start-Sleep 1
    $script:leftover = Get-Process -Id ([ShChild]::Start($playnite.Id, "`"$program`" $Mode"))
    $null = $script:leftover.Handle   # held, the id cannot become another program's
    Send-GameNotice 'started'
    Check 'the game of the test is in front' (Wait-Until { (Get-ForegroundName) -eq 'ShTestGame' } 20) (Get-ForegroundName)
    Check 'the curtain left' (Wait-Until { (Get-LogSince $mark) -match 'curtain#\d+: left' } 20)
    Start-Sleep 2
}

# The game is gone, or is taken away here: Playnite says that it ended.
function Stop-PretendGame {
    Stop-Leftover
    $record = Get-RecordPath
    if ((Test-Path -LiteralPath $record) -and (Read-Shared $record | ConvertFrom-Json).name -eq $pretendName) {
        Remove-Item -LiteralPath $record
        Send-GameNotice 'stopped'
    }
}

# "Close the game" is the second row of the overlay's first tab.
function Request-CloseGame { Open-Overlay; Press down; Press a; Start-Sleep 1; Press a }

$askedToClose = "overlay: will ask 'ShTestGame' to close"
$gameAsked = 'curtain#\d+: the game is (still open|stuck without a window): asking whether to end it'

# The process is gone, by the app and not by its own 5 min, and Playnite is back.
function Test-GameEnded([int]$Mark, [string]$Because) {
    Check 'the app ended the game' ((Wait-Until { (Get-LogSince $Mark) -match "ended 'ShTestGame'$Because" } 15) -and -not (Test-LeftoverOpen)) (
        [regex]::Match((Get-LogSince $Mark), "ended 'ShTestGame'[^\r\n]*").Value)
    Stop-PretendGame
}
function Test-PlayniteIsBack { Check 'Playnite back in front' (Wait-Until { (Get-ForegroundName) -match 'Playnite' } 20) (Get-ForegroundName) }

function Test-GameQuestion([int]$Mark, [string]$From, [int]$Least, [int]$Most) {
    $asked = Wait-Until { (Get-LogSince $Mark) -match $gameAsked } ($Most + 10)
    $wait = Get-SecondsBetween (Get-LogSince $Mark) $From $gameAsked
    Check "the curtain asks about the game after $Least s" ($asked -and $wait -ge $Least - 1 -and $wait -le $Most) "$wait s"
    if ($asked) { Start-Sleep 2; Keep-Shot 'question' -Asked; Check 'nothing is ended while it asks' (Test-LeftoverOpen) }
    return $asked
}

# As Test-LeftoverCase: a stream of its own, and nothing stays for the next case.
function Test-StuckCase([string]$Id, [string]$Title, [scriptblock]$Steps) {
    Test-Case $Id $Title {
        try { Start-Stream; & $Steps }
        finally {
            Stop-PretendGame
            if (Get-Session) { Stop-Session 'after the case' }
        }
    }
}

function Invoke-StuckBlock {
    if (-not $settings.features.flags.'closeGame.endStuck') {
        Test-Case '23' 'jogo que não fecha (CE1)' { Note 'closeGame.endStuck is off: turn it on in the General screen first' }
        return
    }
    Test-StuckCase '23' 'jogo com janela que não fecha: B deixa aberto, A encerra' {
        Start-PretendGame 'keep'
        $mark = Get-LogMark
        Request-CloseGame
        if (-not (Test-GameQuestion $mark $askedToClose 15 19)) { return }
        Press b
        Check 'B leaves the game open' (Wait-Until { (Get-LogSince $mark) -match 'curtain#\d+: the person leaves the game open \(B\)' } 5)
        Check 'the game is in front again' (Wait-Until { (Get-ForegroundName) -eq 'ShTestGame' } 10) (Get-ForegroundName)
        Start-Sleep 35   # past the 45 s of a request: nobody comes back to it
        Check 'and nobody ends it later' (Test-LeftoverOpen)
        $mark = Get-LogMark
        Request-CloseGame
        if (-not (Test-GameQuestion $mark $askedToClose 15 19)) { return }
        Press a
        Check 'A is the answer' (Wait-Until { (Get-LogSince $mark) -match 'curtain#\d+: the person ends the game \(A\)' } 5)
        Test-GameEnded $mark ''
        Test-PlayniteIsBack
        Test-PlayniteResponds 'after the game was ended'
    }
    Test-StuckCase '23b' 'jogo preso sem janela: o app encerra sozinho aos 45 s' {
        Start-PretendGame 'hide'
        $mark = Get-LogMark
        Request-CloseGame
        $ended = Wait-Until { (Get-LogSince $mark) -match "ended 'ShTestGame'" } 65
        $wait = Get-SecondsBetween (Get-LogSince $mark) $askedToClose "ended 'ShTestGame'"
        Check 'it waited its 45 s' ($ended -and $wait -ge 44 -and $wait -le 52) "$wait s"
        Check 'nobody was asked' ((Get-LogSince $mark) -notmatch $gameAsked)
        Test-GameEnded $mark ': it was asked to close'
        Test-PlayniteIsBack
    }
    Test-StuckCase '23c' 'Encerrar sessão com o jogo preso: a transmissão acaba sozinha' {
        Start-PretendGame 'hide'
        $mark = Get-LogMark
        Request-EndSession
        Check 'the stuck game was ended' (Wait-Until { (Get-LogSince $mark) -match "ended 'ShTestGame'" } 75)
        Test-GameEnded $mark ''
        Check 'the stream ended by itself' (Wait-Until { -not (Get-Session) } 60)
        Check 'Moonlight left the stream' (Wait-Until { -not (Test-StreamShown) } 15)
        Test-Restored 'after End session'
    }
    Test-StuckCase '23d' 'saída pelo menu do jogo, e ele fica preso: a cortina pergunta antes de encerrar' {
        Start-PretendGame 'hide'
        $mark = Get-LogMark
        $script:leftover.CloseMainWindow() | Out-Null   # the game's own "quit": the app asked for nothing
        if (-not (Test-GameQuestion $mark 'curtain#\d+: shown' 45 50)) { return }
        Press a
        Test-GameEnded $mark ': the person left it by its own menu and chose to end it'
        Test-PlayniteIsBack
    }
}

# ---- A program that was open before the stream (CE4) ---------------------------------------------------------------------

# The question the overlay shows on the Windows tab, read from its own window: the title, which names the program, and the text below.
# Nothing when it asks nothing.
function Get-ProgramQuestion {
    $app = (Get-Process SunshineHelper | Select-Object -First 1).Id
    $own = New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::ProcessIdProperty), $app
    $isText = New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::ControlTypeProperty), ([System.Windows.Automation.ControlType]::Text)
    foreach ($window in [System.Windows.Automation.AutomationElement]::RootElement.FindAll('Children', $own)) {
        $texts = @($window.FindAll('Descendants', $isText) | ForEach-Object { $_.Current.Name })
        for ($i = 0; $i -lt $texts.Count; $i++) { if ($texts[$i] -match "^\S+ '[^']+'\?$") { return ($texts[$i..($i + 1)] -join "`n") } }
    }
}

# X or Y down the list until the question is about the program of the test. The other rows are the person's: about them the answer is
# always B, and A is only pressed by whoever got the question from here.
function Find-OldProgram([string]$Button) {
    foreach ($row in 1..15) {
        Press $Button; Start-Sleep -Milliseconds 700
        $question = Get-ProgramQuestion
        if ($question -match "^\S+ 'ShTestOld'\?") { return $question }
        if ($question) { Press b }   # a row that may not be closed asks nothing, and B would leave the tab
        Press down
    }
}

function Test-OldRunning($Program) { [bool]($Program -and -not $Program.HasExited) }

function Invoke-OldProgramBlock {
    if (-not $settings.features.flags.'overlay.endOpenedBefore') {
        Test-Case '24' 'programa aberto antes da transmissão (CE4)' { Note 'overlay.endOpenedBefore is off: turn it on in the General screen first' }
        return
    }
    Test-Case '24' 'programa aberto antes da transmissão: X pede, Y pergunta e encerra só ele' {
        $script:old = $script:oldChild = $null
        try {
            $program = Join-Path $runDir 'old\ShTestOld.exe'
            New-PretendProgram $program
            $script:old = Start-Process $program -ArgumentList 'old' -PassThru
            $null = $script:old.Handle
            Start-Sleep 3   # older than the stream, beyond the slack of the clocks
            $script:oldChild = Get-CimInstance Win32_Process -Filter "ParentProcessId = $($script:old.Id)" | Select-Object -First 1 | ForEach-Object { Get-Process -Id $_.ProcessId }
            if ($script:oldChild) { $null = $script:oldChild.Handle }
            Start-Stream
            Start-PretendGame 'keep'
            $mark = Get-LogMark
            Open-Tab 3
            $asked = Find-OldProgram x
            Check 'X asks about the program' ([bool]$asked)
            if (-not $asked) { return }
            Press a
            Check 'the program was asked to close' (Wait-Until { (Get-LogSince $mark) -match "asked 'ShTestOld' to close its window" } 5)
            Start-Sleep 3
            Check 'it refused, and is still open' (Test-OldRunning $script:old)
            $asked = Find-OldProgram y
            Check 'Y says that it was open before the stream' ($asked -match 'antes da transmiss|before the stream')
            Keep-Shot 'question' -Asked
            if (-not $asked) { return }
            Press b; Start-Sleep 2
            Check 'B ends nothing' (Test-OldRunning $script:old)
            $asked = Find-OldProgram y
            if (-not $asked) { Check 'Y asks again' $false; return }
            Press a
            Check 'the app ended it, and it alone' (Wait-Until { (Get-LogSince $mark) -match "ended 'ShTestOld', which was open before the stream; what it had started was left alone" } 8)
            Check 'the program is gone' (Wait-Until { -not (Test-OldRunning $script:old) } 5)
            Check 'what it had started goes on' (Test-OldRunning $script:oldChild)
            Keep-Shot 'ended' -Asked
            Close-Tab
            Check 'the game goes on, in front' (Wait-Until { (Test-LeftoverOpen) -and (Get-ForegroundName) -eq 'ShTestGame' -and -not (Test-Frozen 'ShTestGame') } 10) (Get-ForegroundName)
        } finally {
            Stop-PretendGame
            foreach ($one in $script:oldChild, $script:old) { if (Test-OldRunning $one) { $one.Kill() } }
            if (Get-Session) { Stop-Session 'after the program' }
        }
    }
}
