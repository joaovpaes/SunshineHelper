# The desktop mode (CE5, ADR 0070) in the tablet test (tablet_e2e.ps1): the blocks `desktop` (no game) and `desktop-JR1` (over a game).
# Only functions; the settings of the run, Check and Note come from tablet_e2e.ps1.

# ---- What is on the PC's screen ----------------------------------------------------------------------------------------

Add-Type -AssemblyName System.Windows.Forms, UIAutomationClient, UIAutomationTypes
if (-not ('ShDesk' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class ShDesk {
    [StructLayout(LayoutKind.Sequential)] public struct Box { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct Bar { public int size; public IntPtr window; public int message, edge; public Box box; public IntPtr value; }
    delegate bool Each(IntPtr window, IntPtr value);
    [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(int message, ref Bar data);
    [DllImport("user32.dll")] static extern bool EnumWindows(Each each, IntPtr value);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out Box box);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Box place);
    public static int[] Pointer() { Box place; GetCursorPos(out place); return new[] { place.Left, place.Top }; }
    public static bool TaskbarHides() { var data = new Bar(); data.size = Marshal.SizeOf(data); return ((int)SHAppBarMessage(4, ref data) & 1) != 0; }
    public static Box Front() { Box box; GetWindowRect(GetForegroundWindow(), out box); return box; }
    // A window of the program over the whole screen: with no curtain and no overlay, the black backdrop.
    public static bool Covers(int program, int width, int height) {
        bool found = false;
        EnumWindows(delegate(IntPtr window, IntPtr value) {
            uint pid; Box box; GetWindowThreadProcessId(window, out pid);
            if (pid == program && IsWindowVisible(window) && GetWindowRect(window, out box) && box.Right - box.Left >= width && box.Bottom - box.Top >= height) found = true;
            return !found;
        }, IntPtr.Zero);
        return found;
    }
}
'@
}

# The arrow as Windows draws it now: the session changes it for an empty picture.
function Test-PointerDrawn {
    $picture = New-Object System.Drawing.Bitmap 48, 48
    try {
        $g = [System.Drawing.Graphics]::FromImage($picture)
        try { [System.Windows.Forms.Cursors]::Arrow.Draw($g, (New-Object System.Drawing.Rectangle 0, 0, 48, 48)) } finally { $g.Dispose() }
        for ($i = 0; $i -lt 48 * 48; $i += 3) { if ($picture.GetPixel($i % 48, [Math]::Floor($i / 48)).A) { return $true } }
        return $false
    } finally { $picture.Dispose() }
}

# What the session hides, in one line: 'taskbar shown, backdrop off, pointer shown' is Windows as it is.
function Get-Covers {
    $w, $h = [ShPc]::Resolution() -split 'x' | ForEach-Object { [int]$_ }
    $app = (Get-Process SunshineHelper | Select-Object -First 1).Id
    'taskbar {0}, backdrop {1}, pointer {2}' -f $(if ([ShDesk]::TaskbarHides()) { 'hidden' } else { 'shown' }),
        $(if ([ShDesk]::Covers($app, $w, $h)) { 'on' } else { 'off' }), $(if (Test-PointerDrawn) { 'shown' } else { 'hidden' })
}

function Test-Covers([string]$Name, [string]$Wanted) {
    Check $Name (Wait-Until { (Get-Covers) -eq $Wanted } 10) "$(Get-Covers); expected: $Wanted"
}

# ---- The card ----------------------------------------------------------------------------------------------------------

# The middle of a button of the card on the PC's screen; nothing when the card is not there.
function Get-CardButton([string]$Id) {
    $app = (Get-Process SunshineHelper | Select-Object -First 1).Id
    $own = New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::ProcessIdProperty), $app
    $named = New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::AutomationIdProperty), $Id
    foreach ($window in [System.Windows.Automation.AutomationElement]::RootElement.FindAll('Children', $own)) {
        $button = $window.FindFirst('Descendants', $named)
        if ($button) { $box = $button.Current.BoundingRectangle; return [pscustomobject]@{ X = [int]($box.X + $box.Width / 2); Y = [int]($box.Y + $box.Height / 2) } }
    }
}

# The PC only puts the pointer there; who clicks is the tablet, through the stream, as the person would: by touch or, with -Pad, by
# the controller in Moonlight's mouse mode.
function Invoke-StreamClick([int]$X, [int]$Y, [switch]$Pad) {
    Wait-PadReady
    [ShDesk]::SetCursorPos($X, $Y) | Out-Null
    Start-Sleep -Milliseconds 500
    if ($Pad) { Invoke-Press a 100 -Blind | Out-Null } else { Invoke-Touch }
}

function Invoke-Touch { $size = Get-ScreenSize; Invoke-TapNode ([pscustomobject]@{ X = [int]($size.W / 2); Y = [int]($size.H / 2) }) 0 }

# Over a window that runs as administrator Windows does not let this script move the pointer: Moonlight does it, by the finger that
# slides on the tablet, a little at a time until it is there. Each slide is too long for a tap and too short for a drag.
function Move-ByTouch([int]$X, [int]$Y) {
    $size = Get-ScreenSize
    $gain = 1.0
    foreach ($try in 1..15) {
        $from = [ShDesk]::Pointer()
        $dx = $X - $from[0]; $dy = $Y - $from[1]
        $far = [Math]::Sqrt($dx * $dx + $dy * $dy)
        if ([Math]::Abs($dx) -le 14 -and [Math]::Abs($dy) -le 10) { return $true }
        $slide = [Math]::Max(30, [Math]::Min($far / $gain, $size.H * 0.3))
        $x0 = [int]($size.W / 2); $y0 = [int]($size.H / 2)
        Invoke-Shell "input swipe $x0 $y0 $([int]($x0 + $dx / $far * $slide)) $([int]($y0 + $dy / $far * $slide)) 450" | Out-Null
        Start-Sleep -Milliseconds 300
        $to = [ShDesk]::Pointer()
        $went = [Math]::Sqrt([Math]::Pow($to[0] - $from[0], 2) + [Math]::Pow($to[1] - $from[1], 2))
        if ($went -gt 0) { $gain = $went / $slide }
    }
    return $false
}

function Invoke-CardClick([string]$Id, [switch]$Pad) {
    $button = Get-CardButton $Id
    Check "the card has the button $Id" ([bool]$button)
    if ($button) { Invoke-StreamClick $button.X $button.Y -Pad:$Pad }
}

# Moonlight turns the controller into a mouse, and back, when Menu is held. As a mouse it does not reach the PC: pressed twice "because
# the PC did not see it", it would come back on.
function Set-MouseMode([switch]$Off) { if ($Off) { Invoke-Press start 1100 -Blind | Out-Null } else { Press start -Hold 1100 }; Start-Sleep 1 }

# ---- The blocks --------------------------------------------------------------------------------------------------------

$windowsShown = 'taskbar shown, backdrop off, pointer shown'
$windowsHidden = 'taskbar hidden, backdrop on, pointer hidden'

# From the overlay's Problem tab: the row, the question and A. $Wanted is what the app must answer.
function Open-DesktopMode([string]$Wanted = 'on \(') {
    $script:modeMark = Get-LogMark
    Open-Tab 6; Press down; Press a; Start-Sleep 1
    Keep-Shot 'question' -Asked
    Press a
    Check "desktop mode: $Wanted" (Wait-Until { (Get-LogSince $script:modeMark) -match "desktop mode: $Wanted" } 20) (
        [regex]::Match((Get-LogSince $script:modeMark), 'desktop mode: [^\r\n]*').Value)
}

function Test-DesktopShown([string]$When) {
    Check "nothing of the stream is in front $When" (Wait-Until { (Get-ForegroundName) -notmatch 'Playnite|SunshineHelper' } 5) (Get-ForegroundName)
    Test-Covers "Windows is on the screen $When" $windowsShown
    Start-Sleep 8
    Check "nobody comes back by itself $When" ((Get-LogSince $script:modeMark) -notmatch 'desktop mode: off|curtain#\d+: shown')
    Check "the stream goes on $When" ((Get-Session) -and (Test-StreamShown))
    Keep-Shot 'windows' -Asked
}

function Test-ModeOver([string]$Why, [string]$When) {
    Check "the mode ended $When" (Wait-Until { (Get-LogSince $script:modeMark) -match "desktop mode: off \($Why\)" } 20)
    Check "the card is gone $When" (Wait-Until { -not (Get-CardButton 'Back') } 5)
}

function Test-BackOnPlaynite([string]$When) {
    Check "Playnite in front $When" (Wait-Until { (Get-ForegroundName) -match 'Playnite' } 15) (Get-ForegroundName)
    Test-Covers "Windows is hidden again $When" $windowsHidden
}

function Invoke-DesktopBlock {
    if (-not $settings.features.flags.'overlay.desktopMode') {
        Test-Case '21' 'modo desktop (CE5)' { Note 'overlay.desktopMode is off: turn it on in the General screen first' }
        return
    }
    $before = Get-Covers
    Test-Case '21' 'modo desktop: abrir e voltar pelo cartão, com o controle como mouse' {
        Start-Stream
        Test-Covers 'Windows is hidden in the stream' $windowsHidden
        Open-DesktopMode
        Test-DesktopShown 'in the desktop mode'
        Set-MouseMode
        try { Invoke-CardClick 'Back' -Pad; Test-ModeOver 'the person chose to go back to Playnite' 'by the card' }
        finally { Set-MouseMode -Off }
        Test-BackOnPlaynite 'after the card'
        Test-PlayniteResponds 'after the card'
    }
    Test-Case '21b' 'modo desktop: Gerenciador de Tarefas pelo cartão, e voltar pelo overlay' {
        Open-DesktopMode
        Start-Sleep 2
        $wasOpen = [bool](Get-Process Taskmgr -ErrorAction SilentlyContinue)   # the person's own: shown, and left open
        Invoke-CardClick 'TaskManager'
        Check 'the Task Manager is in front' (Wait-Until { (Get-ForegroundName) -eq 'Taskmgr' } 15) (Get-ForegroundName)
        Start-Sleep 2; Keep-Shot 'task-manager' -Asked
        Check 'the card is still there' ([bool](Get-CardButton 'Back'))
        if (-not $wasOpen -and (Get-ForegroundName) -eq 'Taskmgr') {
            # It runs as administrator: only what comes from the stream reaches it, as the person's own click.
            $box = [ShDesk]::Front()
            Check 'the tablet moves the pointer over it' (Move-ByTouch ($box.Right - 30) ($box.Top + 20)) "$([ShDesk]::Pointer())"
            Invoke-Touch
            Check 'a click from the tablet closes it' (Wait-Until { -not (Get-Process Taskmgr -ErrorAction SilentlyContinue) } 10)
        }
        Open-Overlay; Press a
        Test-ModeOver '[^)]*overlay[^)]*' 'by the overlay'
        Test-BackOnPlaynite 'after the overlay'
        Test-PlayniteResponds 'after the overlay'
    }
    Test-Case '21c' 'modo desktop: um jogo que começa a abrir termina o modo' {
        Open-DesktopMode
        Start-Sleep 2
        $mark = Get-LogMark
        Send-FalseStart
        Test-ModeOver 'a game is starting' 'when a game starts'
        Check 'the curtain comes up again' (Wait-Until { (Get-LogSince $mark) -match 'curtain#\d+: shown \(Launch\)' } 10)
        if (Wait-Until { (Get-LogSince $mark) -match $exitShown } 25) { Test-ExitTaken $mark } else { Wait-Until { (Get-LogSince $mark) -match 'curtain#\d+: left' } 60 | Out-Null }
        Test-BackOnPlaynite 'after the curtain'
    }
    Test-Case '21d' 'modo desktop: Voltar do tablet e retomar' {
        Open-DesktopMode
        Start-Sleep 2
        Suspend-Stream
        Test-ModeOver 'the stream ended' 'when the stream pauses'
        Test-Covers 'the PC is as before while away' $before
        Check 'Playnite is back in front, as after any pause' (Wait-Until { (Get-ForegroundName) -match 'Playnite' } 5) (Get-ForegroundName)
        $mark = Get-LogMark
        Resume-Stream
        Check 'the curtain did not have to offer a way out' ((Get-LogSince $mark) -notmatch 'curtain#\d+: shows the way out')
        Test-BackOnPlaynite 'after resuming'
    }
    Test-Case '21e' 'modo desktop: a transmissão acaba no meio' {
        Open-DesktopMode
        Start-Sleep 2
        Stop-Session 'in the middle of the desktop mode'
        Test-ModeOver 'the stream ended' 'with the stream'
        Test-Covers 'the PC is as before the stream' $before
    }
}

# Over a game. JR2 runs as administrator: the mode does not open, and says so.
function Invoke-DesktopGameBlock([string]$Jr) {
    $programs = @($games.PSObject.Properties | Where-Object Value -eq $Jr | ForEach-Object { $_.Name -replace '\.exe$' })
    Test-Case "22-$Jr" "${Jr}: modo desktop com o jogo aberto" {
        if ($null -eq $jrMap.$Jr.right -or -not $programs) { throw "$Jr is not in jr-map.json and matriz-local.json." }
        try {
            Start-Stream
            if (-not (Open-Game $Jr $jrMap.$Jr.right $programs)) { return }
            $game = Get-ForegroundName
            Start-Sleep 25   # menus and loading
            if ($Jr -eq 'JR2') {
                Open-DesktopMode 'not opened: GameStays'
                Start-Sleep 1; Keep-Shot 'refused' -Asked
                Close-Tab
                Check "$Jr is in front and running" (Wait-Until { (Get-ForegroundName) -eq $game -and -not (Test-Frozen $game) } 10) (Get-ForegroundName)
                Test-Covers 'Windows is still hidden' $windowsHidden
            } else {
                Open-DesktopMode 'on \(Playnite minimized, game minimized\)'
                Test-DesktopShown "with $Jr open"
                Check "$Jr is paused" (Test-Frozen $game)
                Invoke-CardClick 'Back'
                Test-ModeOver 'the person chose to go back to Playnite' 'by the card'
                Test-BackOnPlaynite "with $Jr open"
                Check "$Jr is still paused behind Playnite" (Test-Frozen $game)
            }
            Open-Overlay; Press down
            Press a; Press a   # Close game, and yes
            Check "$Jr closed" (Wait-Until { -not (Get-Process -Name $game -ErrorAction SilentlyContinue) } 40)
            Check 'Playnite back in front' (Wait-Until { (Get-ForegroundName) -match 'Playnite' } 20) (Get-ForegroundName)
        } finally { if (Get-Session) { Stop-Session "after $Jr" } }
    }
}
