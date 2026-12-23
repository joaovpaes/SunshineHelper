# S-ADB (spike, E47 antecipado): drive the test tablet (AP4) over the USB cable with adb, so a local Claude session
# can run the end-to-end check alone, the way the user plays (S-ADB3): open the stream from Moonlight's list, move in
# Playnite with a controller that stays plugged in the whole session, leave with the tablet's Back key (the session
# stays open on the PC), resume from Moonlight's list, and end with "Quit game" in Moonlight's list.
# Requirement only of this test environment (P14): Android platform-tools (adb) on the PC and USB debugging on the
# tablet. Nothing in the app.
# The tablet PIN lives in the Windows Credential Manager (generic credential "SunshineHelper/AP4"), never in the repo,
# in a parameter or in a log (P11).
#
# Usage: tools\tablet_adb.ps1 <command> [options]
#   check                  adb found, one device, screen size, Moonlight installed, PIN saved, locked or not
#   unlock                 wake the screen and type the saved PIN (does nothing if already unlocked)
#   lock                   put the screen to sleep (locks it)
#   stream [-App name]     Moonlight > the PC > the app (default: the first app in apps.json); waits for the controller
#   pause                  the tablet's Back key during the stream: back to Moonlight's list, the session stays on the PC
#   resume                 Moonlight's list > the app that is running; waits for the controller
#   press -Buttons 'view,y' -HoldMs 5000   controller buttons, together; up/down/left/right are the D-pad
#   shot [-Out file.png]   screenshot of the tablet (the stream itself comes out black: use pcshot)
#   pcshot [-Out file.png] screenshot of the PC (all monitors)
#   tap -X 0.5 -Y 0.5 [-HoldMs 0]   touch at a fraction of the screen (0..1); HoldMs > 0 holds it
#   key -Key BACK          send an Android key (BACK, HOME, ...)
#   stop                   end the session for good (Back > hold the app > Quit game > Yes), then leave Moonlight
#   cleanup                stop (if a session is running), unplug the controller and lock; never throws. Run it at
#                          the end of every test
#   logcat [-Out file.log] Moonlight's own log since the last stream started (the whole buffer if none), with IPs,
#                          MACs, uniqueid, rikey, the PC's name and the Windows user hidden (P11, LogRedactor rules).
#                          Run it after cleanup too: the quit is in it. The raw log never touches the disk (S-ADB4)
#   redact -In file [-Out file]   hide the same data in a text file (no tablet needed; the CI checks it)
#   pclog -Since 'yyyy-MM-dd HH:mm:ss'   what the app on this PC answered since then (app.log): session-start and
#                          session-end; fails if either is missing or not ok (the CI checks it)
#   run [-App name]        the automatic stream test (E47): stream, check that the PC answered session-start and that
#                          the stream holds for -WaitSeconds, quit, check session-end, keep Moonlight's log. One line
#                          per step, PASS, FAIL or SKIP (no app on this PC); exit code 1 if any step failed
# More than one Android device plugged in: give -Serial (from "adb devices") and that device's -CredentialTarget.
#
# The controller is a virtual USB gamepad on the tablet, plugged in by the first stream, press or tap and kept until
# stop or cleanup (a hidden adb process on the PC; its id in %TEMP%\sunshinehelper-tablet\pad.pid).
# Tablet setting the controller needs: Moonlight > Settings > "Show on-screen controls" ON. With it on, Moonlight keeps
# controller 0 alive on the PC; with it off, Sunshine unplugs the virtual pad as soon as it is made (S-ADB2).
param(
    [Parameter(Position = 0, Mandatory)]
    [ValidateSet('check', 'unlock', 'lock', 'stream', 'pause', 'resume', 'press', 'shot', 'pcshot', 'tap', 'key', 'stop',
        'cleanup', 'logcat', 'redact', 'pclog', 'run', 'load')]   # load: only the functions, for tablet_e2e.ps1
    [string]$Command,
    [string]$App,
    [string]$Out,
    [string]$In,
    [double]$X = 0.5,
    [double]$Y = 0.5,
    [int]$HoldMs = 0,
    [string]$Buttons = 'a',
    [string]$Key = 'BACK',
    [int]$WaitSeconds = 15,
    [string]$Adb,
    [string]$Serial,
    [string]$Since,
    [string]$AppLog,
    [string]$CredentialTarget = 'SunshineHelper/AP4',
    [string]$SunshineConfig = 'C:\Program Files\Sunshine\config',
    [string]$PcName = $env:COMPUTERNAME,
    [string]$UserName = $env:USERNAME
)

$ErrorActionPreference = 'Stop'
# Not a parameter default: the CI runs redact and pclog on Linux, where LOCALAPPDATA does not exist.
if (-not $AppLog) { $AppLog = "$env:LOCALAPPDATA\SunshineHelper\logs\app.log" }
$moonlight = 'com.limelight'
$stateDir = Join-Path ([System.IO.Path]::GetTempPath()) 'sunshinehelper-tablet'
$sessionMark = Join-Path $stateDir 'session-start.txt'   # the tablet's clock when the last stream started

function Find-Adb {
    if ($Adb) { return $Adb }
    $cmd = Get-Command adb -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe'),
        (Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Links\adb.exe')
    )
    $winget = Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Packages'
    if (Test-Path $winget) {
        $candidates += Get-ChildItem $winget -Directory -Filter 'Google.PlatformTools*' |
            ForEach-Object { Join-Path $_.FullName 'platform-tools\adb.exe' }
    }
    foreach ($c in $candidates) { if (Test-Path $c) { return $c } }
    throw 'adb not found. Install the Android platform-tools (winget install Google.PlatformTools).'
}

$script:adbExe = $null
function Invoke-Adb([string[]]$Arguments) {
    if (-not $script:adbExe) { $script:adbExe = Find-Adb }
    # Windows PowerShell turns native stderr into errors under 'Stop'; adb writes its daemon notes there.
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    $target = @(if ($Serial) { '-s', $Serial })
    try { $output = & $script:adbExe @target @Arguments 2>&1 } finally { $ErrorActionPreference = $previous }
    if ($LASTEXITCODE -ne 0) { throw "adb failed ($LASTEXITCODE): $($Arguments[0]) $($Arguments[1])" }
    $lines = $output | ForEach-Object { "$_" } | Where-Object { $_ -notmatch '^\* daemon ' }
    return ($lines | Out-String).Trim()
}
function Invoke-Shell([string]$Line) { Invoke-Adb @('shell', $Line) }

function Get-Device {
    $lines = (Invoke-Adb @('devices')) -split "`r?`n" | Select-Object -Skip 1 | Where-Object { $_.Trim() }
    $ready = @($lines | Where-Object { $_ -match "`tdevice$" })
    if ($lines | Where-Object { $_ -match "`tunauthorized$" }) {
        throw 'The tablet did not allow this PC yet: unlock it and tap "Always allow from this computer".'
    }
    if ($Serial) { $ready = @($ready | Where-Object { ($_ -split "`t")[0] -eq $Serial }) }
    if ($ready.Count -eq 0) { throw 'No tablet over adb: check the cable and USB debugging.' }
    if ($ready.Count -gt 1) { throw 'More than one Android device: keep only one connected, or give -Serial.' }
}

function Get-ScreenSize {
    # Current size, after rotation ("cur="): input tap uses these coordinates. "wm size" is always the portrait size.
    $text = Invoke-Shell 'dumpsys window displays'
    $m = [regex]::Match($text, 'cur=(\d+)x(\d+)')
    if (-not $m.Success) { throw 'Could not read the screen size (dumpsys window displays).' }
    return @{ W = [int]$m.Groups[1].Value; H = [int]$m.Groups[2].Value }
}

function Test-Locked {
    $text = Invoke-Shell 'dumpsys window'
    return [bool]($text -match '(mShowingLockscreen|mDreamingLockscreen|isKeyguardShowing|KeyguardShowing)=true')
}
function Test-Awake { return [bool]((Invoke-Shell 'dumpsys power') -match 'mWakefulness=Awake') }

# Generic credential from the Windows Credential Manager. Never printed.
function Read-Pin {
    if (-not ('ShCred' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class ShCred {
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct CREDENTIAL {
        public int Flags; public int Type; public string TargetName; public string Comment;
        public long LastWritten; public int CredentialBlobSize; public IntPtr CredentialBlob;
        public int Persist; public int AttributeCount; public IntPtr Attributes;
        public string TargetAlias; public string UserName;
    }
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CredReadW(string target, int type, int flags, out IntPtr cred);
    [DllImport("advapi32.dll")] static extern void CredFree(IntPtr cred);
    public static string Read(string target) {
        IntPtr p;
        if (!CredReadW(target, 1, 0, out p)) return null;
        try {
            var c = (CREDENTIAL)Marshal.PtrToStructure(p, typeof(CREDENTIAL));
            return c.CredentialBlobSize == 0 ? "" : Marshal.PtrToStringUni(c.CredentialBlob, c.CredentialBlobSize / 2);
        } finally { CredFree(p); }
    }
}
'@
    }
    return [ShCred]::Read($CredentialTarget)
}

function Invoke-Unlock {
    if (-not (Test-Awake)) { Invoke-Shell 'input keyevent KEYCODE_WAKEUP' | Out-Null; Start-Sleep -Milliseconds 600 }
    if (-not (Test-Locked)) { Write-Host 'unlock: already unlocked'; return }
    $pin = Read-Pin
    if (-not $pin) { throw "No PIN saved: add a generic credential '$CredentialTarget' in the Credential Manager." }
    # Printable ASCII only; the quote and % (adb's space escape) are refused. Typed inside single quotes on the device.
    if ($pin -notmatch '^[\x21-\x7E]+$' -or $pin.Contains("'") -or $pin.Contains('%')) {
        throw 'The saved PIN has characters adb cannot type safely (space, quote, % or non-ASCII).'
    }
    $size = Get-ScreenSize
    $cx = [int]($size.W / 2)
    Invoke-Shell "input swipe $cx $([int]($size.H * 0.85)) $cx $([int]($size.H * 0.25)) 300" | Out-Null
    Start-Sleep -Milliseconds 700
    Invoke-Adb @('shell', "input text '$pin'") | Out-Null
    Invoke-Shell 'input keyevent KEYCODE_ENTER' | Out-Null
    $pin = $null
    Start-Sleep -Milliseconds 1200
    if (Test-Locked) { throw 'unlock: still locked after typing the PIN.' }
    Write-Host 'unlock: ok'
}

function Invoke-Lock {
    Invoke-Shell 'input keyevent KEYCODE_SLEEP' | Out-Null
    Start-Sleep -Milliseconds 800
    Write-Host ('lock: ' + $(if (Test-Awake) { 'screen still on' } else { 'ok' }))
}

# ---- Moonlight screens ------------------------------------------------------------------------------------------------

# Which Moonlight screen is in front: Game (the stream), AppView (the PC's apps), PcView (the PCs), or '' (none).
function Get-MoonlightScreen {
    $m = [regex]::Match((Invoke-Shell 'dumpsys activity activities'), 'ResumedActivity.*?com\.limelight/\.(\w+)')
    if ($m.Success) { return $m.Groups[1].Value } else { return '' }
}
function Wait-MoonlightScreen([string]$Pattern, [int]$TimeoutSeconds = 8) {
    $until = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        if ((Get-MoonlightScreen) -match $Pattern) { return $true }
        Start-Sleep -Milliseconds 500
    } while ((Get-Date) -lt $until)
    return $false
}

# Screen of the tablet as uiautomator sees it: text, id and center of each node.
function Get-UiNodes {
    Invoke-Shell 'uiautomator dump /sdcard/sh-ui.xml' | Out-Null
    [xml]$doc = Invoke-Shell 'cat /sdcard/sh-ui.xml'
    Invoke-Shell 'rm /sdcard/sh-ui.xml' | Out-Null
    foreach ($n in $doc.SelectNodes('//node')) {
        if ($n.bounds -match '\[(\d+),(\d+)\]\[(\d+),(\d+)\]') {
            [pscustomobject]@{
                Text = $n.text; Id = $n.'resource-id'
                X = [int](([int]$Matches[1] + [int]$Matches[3]) / 2); Y = [int](([int]$Matches[2] + [int]$Matches[4]) / 2)
            }
        }
    }
}
function Find-UiNode([string]$Pattern, [int]$TimeoutMs = 6000) {
    $until = (Get-Date).AddMilliseconds($TimeoutMs)
    do {
        $node = Get-UiNodes | Where-Object { "$($_.Text)|$($_.Id)" -match $Pattern } | Select-Object -First 1
        if ($node) { return $node }
        Start-Sleep -Milliseconds 700
    } while ((Get-Date) -lt $until)
    return $null
}
function Invoke-TapNode($Node, [int]$Hold = 0) {
    if ($Hold -gt 0) { Invoke-Shell "input swipe $($Node.X) $($Node.Y) $($Node.X) $($Node.Y) $Hold" | Out-Null }
    else { Invoke-Shell "input tap $($Node.X) $($Node.Y)" | Out-Null }
}

# Moonlight's app list of this PC, opened the way a person does: open Moonlight (it comes back where it was), tap the PC.
function Open-AppList {
    $screen = Get-MoonlightScreen
    if ($screen -eq 'Game') { throw 'a stream is on screen: pause it first.' }
    if (-not $screen) {
        Invoke-Shell "monkey -p $moonlight -c android.intent.category.LAUNCHER 1" | Out-Null
        if (-not (Wait-MoonlightScreen '^(PcView|AppView)$')) { throw 'Moonlight did not open.' }
    }
    if ((Get-MoonlightScreen) -eq 'PcView') {
        # While Moonlight still looks for the PC (just opened, the network waking up), a tap on it opens the menu of a PC
        # that is off, over the list: close it and tap again.
        $tile = "(?i)^$([regex]::Escape($env:COMPUTERNAME))\|.*grid_text"
        foreach ($try in 1..3) {
            $pc = Find-UiNode $tile
            if (-not $pc) { throw "the PC '$env:COMPUTERNAME' is not in Moonlight's list." }
            Invoke-TapNode $pc
            if (Wait-MoonlightScreen '^AppView$') { break }
            if (-not (Find-UiNode $tile 1500)) { Invoke-Shell 'input keyevent KEYCODE_BACK' | Out-Null; Start-Sleep -Milliseconds 800 }
        }
        if ((Get-MoonlightScreen) -ne 'AppView') { throw "Moonlight did not open the PC's app list." }
    }
    if (-not (Find-UiNode 'grid_(image|text)$' 10000)) { throw "Moonlight's app list is empty (is Sunshine running?)." }
}

# The app's tile in Moonlight's list. With a cover the tile has no text: Moonlight sorts the apps by name, so the
# tile is found by the app's place in Sunshine's apps.json sorted the same way.
function Find-AppTile([string]$Name) {
    $nodes = @(Get-UiNodes)
    $named = $nodes | Where-Object { $_.Id -match 'grid_text$' -and $_.Text -eq $Name } | Select-Object -First 1
    if ($named) { return $named }
    $names = @((Get-Content (Join-Path $SunshineConfig 'apps.json') -Raw | ConvertFrom-Json).apps |
            ForEach-Object { $_.name } | Sort-Object { $_.ToLowerInvariant() })
    $index = [array]::IndexOf($names, $Name)
    $tiles = @($nodes | Where-Object { $_.Id -match 'grid_image$' })
    if ($index -lt 0 -or $tiles.Count -ne $names.Count) { return $null }
    return $tiles[$index]
}

# The stream screen (Moonlight's Game activity) is in front on the tablet.
function Test-StreamShown { return (Get-MoonlightScreen) -eq 'Game' }
function Wait-StreamShown([int]$TimeoutSeconds = 30) {
    if (-not (Wait-MoonlightScreen '^Game$' $TimeoutSeconds)) {
        throw "stream: not on screen after $TimeoutSeconds s (is Sunshine running?)."
    }
    Start-Sleep -Seconds 2   # the first second of the stream is black
    Write-Host 'stream: on screen'
}

function Invoke-Stream {
    Invoke-Unlock
    if (Test-StreamShown) { Write-Host 'stream: already on screen'; Wait-PadReady; return }
    if (-not $App) {
        $apps = Join-Path $SunshineConfig 'apps.json'
        $App = @((Get-Content $apps -Raw | ConvertFrom-Json).apps)[0].name
        if (-not $App) { throw "No app in ${apps}: give -App." }
    }
    Save-SessionMark
    Open-AppList
    $node = Find-AppTile $App
    if (-not $node) { throw "stream: no app '$App' in Moonlight's list." }
    $script:streamTappedAt = Get-Date
    Invoke-TapNode $node
    Write-Host "stream: tapped '$App' in Moonlight's list"
    Wait-StreamShown
    # Nothing is sent before the PC recognizes the controller (it takes a while after the stream starts).
    # tablet_e2e.ps1 sets $script:holdPad to watch the stream's first seconds with no controller (I33).
    if (-not $script:holdPad) { Wait-PadReady }
}

# The tablet's Back key during the stream: Moonlight leaves the stream and shows the app list; the game, Playnite and
# the session stay open on the PC (Sunshine shows "paused"), ready to resume.
function Invoke-Pause {
    if (-not (Test-StreamShown)) { throw 'pause: no stream on screen.' }
    Invoke-Shell 'input keyevent KEYCODE_BACK' | Out-Null
    if (-not (Wait-MoonlightScreen '^(AppView|PcView)$')) { throw 'pause: Moonlight did not leave the stream after Back.' }
    Write-Host 'pause: back in Moonlight, session left open on the PC'
}

function Invoke-Resume {
    Invoke-Unlock
    if (Test-StreamShown) { Write-Host 'resume: already on screen'; Wait-PadReady; return }
    Open-AppList
    $running = Find-UiNode 'grid_overlay' 3000   # the play mark on the app that is running
    if (-not $running) { throw 'resume: no session running on the PC.' }
    Invoke-TapNode $running   # opens the app's menu
    $back = Find-UiNode '^(Retornar ao Jogo|Resume Session|Resume Game)\|'
    if (-not $back) { throw 'resume: no "Resume game" in the app menu.' }
    $script:streamTappedAt = Get-Date
    Invoke-TapNode $back
    Write-Host 'resume: Moonlight > the running app > Resume game'
    Wait-StreamShown
    Wait-PadReady
}

# Ends the session for good, as a person does: Back, hold the running app in Moonlight's list, Quit game, Yes.
function Invoke-Quit {
    Invoke-Unlock   # a locked tablet shows no Moonlight; the session may still be open on the PC
    if (Test-StreamShown) { Invoke-Pause }
    Open-AppList
    $running = Find-UiNode 'grid_overlay' 2500
    if (-not $running) { Write-Host 'quit: no session running'; return }
    Invoke-TapNode $running 900
    $quit = Find-UiNode '^(Sair do Jogo|Quit Session|Quit Game)\|'
    if (-not $quit) { throw 'quit: no "Quit game" in the app menu.' }
    Invoke-TapNode $quit
    $yes = Find-UiNode 'android:id/button1'
    if (-not $yes) { throw 'quit: no confirmation button.' }
    Invoke-TapNode $yes
    # Moonlight clears the "running" mark only after Sunshine answers: wait up to 10 s for it to go.
    $until = (Get-Date).AddSeconds(10)
    while (Get-UiNodes | Where-Object { $_.Id -match 'grid_overlay' }) {
        if ((Get-Date) -gt $until) { throw 'quit: the app still shows as running after 10 s.' }
        Start-Sleep -Milliseconds 800
    }
    Write-Host 'quit: session ended on the PC'
}

# Leaves Moonlight with Back, as a person does (app list > PCs > out).
function Exit-Moonlight {
    for ($i = 0; $i -lt 3 -and (Get-MoonlightScreen); $i++) {
        Invoke-Shell 'input keyevent KEYCODE_BACK' | Out-Null
        Start-Sleep -Milliseconds 800
    }
}

function Invoke-Stop {
    try { Invoke-Quit } finally { Stop-Pad }
    Exit-Moonlight
    Write-Host 'stop: out of Moonlight'
}

# ---- Controller -------------------------------------------------------------------------------------------------------

# A virtual USB gamepad on the tablet, made with Android's own "hid" tool (/dev/uhid; the adb shell user may use it, no
# root). Moonlight takes it as a real controller and Sunshine presses the same buttons on the PC pad. It stays plugged
# in: "hid -" reads its commands from "tail -f" of a file on the tablet, fed by each press; killing the adb process on
# the PC unplugs it. Not used: "input gamepad keyevent" (Moonlight ignores a key with no device) and "sendevent"
# multi-touch (SELinux blocks writing to /dev/input even for the input group).
$script:padButtons = @{
    a = 1; b = 2; x = 4; y = 5; lb = 7; rb = 8; lt = 9; rt = 10
    back = 11; view = 11; start = 12; menu = 12; guide = 13; l3 = 14; ls = 14; r3 = 15; rs = 15
}
$script:padHat = @{ up = 0; right = 2; down = 4; left = 6 }   # hat switch value; 8 = centered
# Generic gamepad: 16 buttons (bit 0 = button 1), 4 centered axes and a hat switch (the D-pad);
# report = 2 bytes of buttons + 4 axes + 1 byte of hat.
$script:padDescriptor = '5,1,9,5,161,1,5,9,25,1,41,16,21,0,37,1,117,1,149,16,129,2,5,1,9,48,9,49,9,50,9,53,21,129,37,127,' +
    '117,8,149,4,129,2,9,57,21,0,37,7,53,0,70,59,1,101,20,117,4,149,1,129,66,117,4,149,1,129,1,192'
$script:padNeutral = '0,0,0,0,0,0,8'
$script:padRegister = "{`"id`":1,`"command`":`"register`",`"name`":`"SunshineHelper test pad`",`"vid`":4660,`"pid`":22136,`"bus`":`"usb`",`"descriptor`":[$($script:padDescriptor)]}"
$script:padInput = '/data/local/tmp/sh-pad.in'
$script:padPidFile = Join-Path $stateDir 'pad.pid'

function Get-PadReport([string]$ButtonList) {
    $mask = 0; $hat = 8
    foreach ($name in ($ButtonList -split '[,+ ]' | Where-Object { $_ })) {
        $key = $name.ToLowerInvariant()
        if ($script:padHat.ContainsKey($key)) {
            if ($hat -ne 8) { throw 'Only one D-pad direction at a time.' }
            $hat = $script:padHat[$key]; continue
        }
        $n = $script:padButtons[$key]
        if (-not $n) {
            $known = @($script:padButtons.Keys) + @($script:padHat.Keys) | Sort-Object
            throw "Unknown button '$name'. Known: $($known -join ', ')"
        }
        $mask = $mask -bor (1 -shl ($n - 1))
    }
    return "$($mask -band 0xFF),$(($mask -shr 8) -band 0xFF),0,0,0,0,$hat"
}

$script:padRefused = 'controller refused: Sunshine unplugged the virtual pad. Turn on Moonlight > Settings > "Show on-screen controls" on the tablet.'

# What the PC sees for each name (XInput wButtons; lt/rt are the trigger values). guide is not in XInputGetState.
$script:xinputMask = @{
    a = 0x1000; b = 0x2000; x = 0x4000; y = 0x8000; lb = 0x0100; rb = 0x0200
    back = 0x0020; view = 0x0020; start = 0x0010; menu = 0x0010; l3 = 0x0040; ls = 0x0040; r3 = 0x0080; rs = 0x0080
    up = 0x0001; down = 0x0002; left = 0x0004; right = 0x0008
}

# Whether Sunshine unplugged the virtual pad right after making it (Moonlight's on-screen controls off), from its log.
function Test-PadDropped {
    $log = Join-Path $SunshineConfig 'sunshine.log'
    if (-not (Test-Path $log)) { return $false }
    $state = ''
    # Sunshine writes its log late: until this stream's CLIENT CONNECTED is in it, the last lines are the previous
    # session's, whose pad may have gone at its end; that is no answer about this one (it ended a run on 2026-12-20).
    $lines = @(Get-Content $log -Tail 4000)
    if ($script:streamTappedAt) {
        $since = $script:streamTappedAt.AddSeconds(-2).ToString('yyyy-MM-dd HH:mm:ss.fff')
        $first = -1
        for ($i = 0; $i -lt $lines.Count; $i++) {
            if ($lines[$i] -match '^\[([\d\- :.]{23})\]: Info: CLIENT CONNECTED' -and $Matches[1] -ge $since) { $first = $i; break }
        }
        if ($first -lt 0) { return $false }
        $lines = $lines[$first..($lines.Count - 1)]
    }
    foreach ($line in $lines) {
        # The pad also goes when the client leaves; Sunshine writes its log late, so that may be the last thing in it.
        if ($line -match 'CLIENT (DIS)?CONNECTED') { $state = '' }
        elseif ($line -match 'Connecting to ViGEmBus') { $state = 'alive' }
        elseif ($line -match 'Disconnecting from ViGEmBus' -and $state -eq 'alive') { $state = 'dropped' }
    }
    return $state -eq 'dropped'
}

function Initialize-XInput {
    if ('ShXInput' -as [type]) { return }
    Add-Type -TypeDefinition @'
using System.Runtime.InteropServices;
public static class ShXInput {
    [StructLayout(LayoutKind.Sequential)]
    struct STATE { public uint Packet; public ushort Buttons; public byte LeftTrigger; public byte RightTrigger; public short LX, LY, RX, RY; }
    [DllImport("xinput1_4.dll")] static extern int XInputGetState(int index, out STATE state);
    // True when any connected pad holds all the wanted buttons (and triggers, when asked).
    public static bool Holds(int buttons, bool lt, bool rt) {
        for (int i = 0; i < 4; i++) {
            STATE s;
            if (XInputGetState(i, out s) != 0) continue;
            if ((s.Buttons & buttons) == buttons && (!lt || s.LeftTrigger > 100) && (!rt || s.RightTrigger > 100)) return true;
        }
        return false;
    }
    // True when a pad shows the test nudge: right stick pushed right a little (about 11%).
    public static bool Nudged() {
        for (int i = 0; i < 4; i++) {
            STATE s;
            if (XInputGetState(i, out s) == 0 && s.RX > 1000) return true;
        }
        return false;
    }
}
'@
}

# The hidden adb process that keeps the pad plugged in, or $null.
function Get-PadProcess {
    if (-not (Test-Path $script:padPidFile)) { return $null }
    $id = [int](Get-Content $script:padPidFile -Raw)
    $proc = Get-CimInstance Win32_Process -Filter "ProcessId=$id" -ErrorAction SilentlyContinue
    if ($proc -and $proc.Name -eq 'adb.exe' -and $proc.CommandLine -match 'hid -') { return $proc }
    return $null
}

# Appends commands to the pad's input file on the tablet (pushed as a file: no shell quoting of the JSON).
function Send-Pad([string[]]$Lines) {
    $local = Join-Path $env:TEMP ('sh-pad-' + [guid]::NewGuid().ToString('n') + '.txt')
    try {
        [IO.File]::WriteAllText($local, (($Lines -join "`n") + "`n"))
        Invoke-Adb @('push', $local, '/data/local/tmp/sh-pad.chunk') | Out-Null
        Invoke-Shell "cat /data/local/tmp/sh-pad.chunk >> $($script:padInput); rm /data/local/tmp/sh-pad.chunk" | Out-Null
    } finally { Remove-Item $local -ErrorAction SilentlyContinue }
}

function Start-Pad {
    if (Get-PadProcess) { return }
    Invoke-Shell "rm -f $($script:padInput); touch $($script:padInput)" | Out-Null
    if (-not $script:adbExe) { $script:adbExe = Find-Adb }
    $proc = Start-Process -FilePath $script:adbExe -WindowStyle Hidden -PassThru `
        -ArgumentList (@(if ($Serial) { '-s', $Serial }) + @('shell', "tail -n +1 -f $($script:padInput) | hid -"))
    New-Item -ItemType Directory -Force $stateDir | Out-Null
    Set-Content -Path $script:padPidFile -Value $proc.Id
    Send-Pad @($script:padRegister, "{`"id`":1,`"command`":`"report`",`"report`":[$($script:padNeutral)]}")
    $until = (Get-Date).AddSeconds(6)
    while ((Invoke-Shell 'dumpsys input') -notmatch 'SunshineHelper test pad') {
        if ($proc.HasExited -or (Get-Date) -gt $until) { Stop-Pad; throw 'controller: the tablet did not plug in the virtual pad.' }
        Start-Sleep -Milliseconds 300
    }
    Write-Host 'controller: plugged in on the tablet'
}

function Stop-Pad {
    $proc = Get-PadProcess
    if ($proc) {
        Stop-Process -Id $proc.ProcessId -ErrorAction SilentlyContinue
        Write-Host 'controller: unplugged'
    }
    Remove-Item $script:padPidFile -ErrorAction SilentlyContinue
    try { Invoke-Shell "rm -f $($script:padInput)" | Out-Null } catch { }
}

# Waits until the PC sees this controller's input. Moonlight only reports a controller after some input, and the PC
# pad may be new (a new stream) or the one kept from before a pause: so the sign is the input itself, a tiny
# right-stick nudge (about 11%, inside the usual 24% stick dead zone, so neither Playnite nor a game moves) each
# second, never a button. Once seen, later calls in the same run return at once.
$script:padReady = $false
function Wait-PadReady {
    Start-Pad
    Initialize-XInput
    if ($script:padReady) { return }
    $started = Get-Date
    while (((Get-Date) - $started).TotalSeconds -lt 30) {
        Send-Pad @('{"id":1,"command":"report","report":[0,0,0,0,14,0,8]}', '{"id":1,"command":"delay","duration":300}',
            "{`"id`":1,`"command`":`"report`",`"report`":[$($script:padNeutral)]}")
        $until = (Get-Date).AddMilliseconds(1500)   # tail -f on the tablet may take up to a second to pass it on
        while ((Get-Date) -lt $until) {
            if ([ShXInput]::Nudged()) {
                $script:padReady = $true
                Write-Host ("controller: recognized on the PC after {0:N0} s" -f ((Get-Date) - $started).TotalSeconds)
                Start-Sleep -Milliseconds 400   # the nudge ends before the next command
                return
            }
            Start-Sleep -Milliseconds 10
        }
        if (Test-PadDropped) { throw $script:padRefused }
    }
    throw 'controller: the PC never saw it after 30 s (is the stream open?).'
}

function Invoke-Press([string]$ButtonList, [int]$Hold) {
    Wait-PadReady
    $report = Get-PadReport $ButtonList
    $names = @($ButtonList -split '[,+ ]' | Where-Object { $_ } | ForEach-Object { $_.ToLowerInvariant() })
    $want = 0; foreach ($n in $names) { if ($script:xinputMask[$n]) { $want = $want -bor $script:xinputMask[$n] } }
    $lt = $names -contains 'lt'; $rt = $names -contains 'rt'
    $holdMs = [Math]::Max($Hold, 100)
    $lines = @(
        "{`"id`":1,`"command`":`"report`",`"report`":[$report]}",
        "{`"id`":1,`"command`":`"delay`",`"duration`":$holdMs}",
        "{`"id`":1,`"command`":`"report`",`"report`":[$($script:padNeutral)]}"
    )
    $checkable = $want -ne 0 -or $lt -or $rt
    # Tries twice: a press the PC did not see never reached it (guide cannot be read, so it is sent once, not checked).
    for ($try = 1; $try -le 2; $try++) {
        $sent = Get-Date
        Send-Pad $lines
        if (-not $checkable) { Start-Sleep -Milliseconds ($holdMs + 1500); Write-Host "press: $ButtonList for $holdMs ms (not checked)"; return }
        $until = $sent.AddMilliseconds($holdMs + 4000)   # tail -f on the tablet may take up to a second to pass it on
        $seen = $false
        while (-not $seen -and (Get-Date) -lt $until) {
            $seen = [ShXInput]::Holds($want, $lt, $rt)
            if (-not $seen) { Start-Sleep -Milliseconds 15 }
        }
        if ($seen) {
            while ([ShXInput]::Holds($want, $lt, $rt) -and (Get-Date) -lt $until) { Start-Sleep -Milliseconds 30 }   # released
            Write-Host "press: $ButtonList for $holdMs ms, seen on the PC (try $try)"; return
        }
        if (Test-PadDropped) { throw $script:padRefused }
    }
    throw "press: the PC never saw '$ButtonList' after 2 tries (is the stream open?)."
}

# ---- Screenshots, taps, cleanup ---------------------------------------------------------------------------------------

function Get-ShotPath([string]$Prefix) {
    if ($script:Out) { return $script:Out }   # not $Out: a caller may have its own, and the picture would go over that file
    New-Item -ItemType Directory -Force $stateDir | Out-Null
    return Join-Path $stateDir ($Prefix + '-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.png')
}

function Invoke-Shot {
    $target = Get-ShotPath 'tablet'
    $remote = '/sdcard/sh-shot.png'
    Invoke-Shell "screencap -p $remote" | Out-Null
    Invoke-Adb @('pull', $remote, $target) | Out-Null
    Invoke-Shell "rm $remote" | Out-Null
    Write-Host "shot: $target"
}

# The PC's screen, all monitors (the stream on the tablet is a protected surface: its screenshot is black).
function Invoke-PcShot {
    if (-not ('ShDpi' -as [type])) {
        Add-Type -TypeDefinition @'
using System.Runtime.InteropServices;
public static class ShDpi { [DllImport("user32.dll")] public static extern bool SetProcessDPIAware(); }
'@
    }
    [ShDpi]::SetProcessDPIAware() | Out-Null   # real pixels, not the scaled ones
    Add-Type -AssemblyName System.Windows.Forms, System.Drawing
    $area = [System.Windows.Forms.SystemInformation]::VirtualScreen
    $bitmap = New-Object System.Drawing.Bitmap $area.Width, $area.Height
    try {
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        try { $graphics.CopyFromScreen($area.Left, $area.Top, 0, 0, $area.Size) } finally { $graphics.Dispose() }
        $target = Get-ShotPath 'pc'
        $bitmap.Save($target, [System.Drawing.Imaging.ImageFormat]::Png)
    } finally { $bitmap.Dispose() }
    Write-Host "pcshot: $target ($($area.Width)x$($area.Height))"
}

function Invoke-Tap {
    if ($X -lt 0 -or $X -gt 1 -or $Y -lt 0 -or $Y -gt 1) { throw 'X and Y are fractions of the screen, 0 to 1.' }
    $size = Get-ScreenSize
    $px = [int]($size.W * $X); $py = [int]($size.H * $Y)
    if (Test-StreamShown) { Wait-PadReady }   # a tap on the stream may be an on-screen button: wait for the controller
    Invoke-TapNode ([pscustomobject]@{ X = $px; Y = $py }) $HoldMs
    Write-Host "tap: $px,$py hold $HoldMs ms"
}

# End of every test: never leaves the stream, Playnite, the pad or the tablet open, and never throws (only warns).
# Closing Moonlight by force is only the last resort, when the person's way failed.
function Invoke-Cleanup {
    try { Invoke-Stop } catch { Write-Warning "cleanup: $($_.Exception.Message)"; Invoke-Shell "am force-stop $moonlight" | Out-Null }
    try { Stop-Pad } catch { Write-Warning "cleanup: $($_.Exception.Message)" }
    try { Invoke-Lock } catch { Write-Warning "cleanup: $($_.Exception.Message)" }
}

# ---- Moonlight's log (S-ADB4) ------------------------------------------------------------------------------------------

# The same rules as src/SunshineHelper.Domain/Diagnostics/LogRedactor.cs (Redact, then RedactNames), copied because
# Windows PowerShell cannot load the app's .NET 10 library; change both together. One rule more for Android: IPv6
# addresses (Moonlight logs the PC's and the tablet's). Checked by the CI against tests/fixtures/tablet.
$script:redactRules = @(
    @{ P = '(?<key>rikey|uniqueid|rikeyid|password|passwd|access_token|token|api_key|apikey|secret)(?<sep>\s*[=:]\s*|":\s*"|\s+--\s+)[^\s&",;]+'
       I = $true; R = '${key}${sep}<redacted>' },
    @{ P = '[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}'; R = '<email>' },
    @{ P = '\b[0-9A-Fa-f]{2}([:-])(?:[0-9A-Fa-f]{2}\1){4}[0-9A-Fa-f]{2}\b'; R = '<mac>' },
    @{ P = '\b(?:\d{1,3}\.){3}\d{1,3}\b'; R = '<ip>' },
    @{ P = '(?<![\w:])(?:(?:[0-9A-Fa-f]{1,4}:){7}[0-9A-Fa-f]{1,4}|(?:[0-9A-Fa-f]{1,4}:){1,7}:(?:[0-9A-Fa-f]{1,4}(?::[0-9A-Fa-f]{1,4}){0,6})?|::[0-9A-Fa-f]{1,4}(?::[0-9A-Fa-f]{1,4}){0,6})(?![\w:])'
       R = '<ip>' },
    @{ P = '(?<!\d)765(?:6119|6120)\d{10}(?!\d)|\[U:1:\d+\]'; R = '<steamid>' },
    @{ P = '(?<prefix>Steam[\\/]+userdata[\\/]+)\d+'; I = $true; R = '${prefix}<steamid>' },
    @{ P = '(?<prefix>[A-Za-z]:[\\/]+Users[\\/]+)[^\\/"''\s]+'; I = $true; R = '${prefix}<user>' }
)

# The names to hide wherever they appear: the PC's name (and the name Sunshine gives Moonlight) and the Windows user.
function Get-HiddenNames {
    $pcNames = @($PcName)
    $conf = Join-Path $SunshineConfig 'sunshine.conf'
    if (Test-Path -LiteralPath $conf) {
        $line = Get-Content -LiteralPath $conf | Where-Object { $_ -match '^\s*sunshine_name\s*=' } | Select-Object -First 1
        if ($line) { $pcNames += ($line -split '=', 2)[1].Trim() }
    }
    return @(
        $pcNames | ForEach-Object { @{ Name = $_; R = '<pc>' } }
        @{ Name = $UserName; R = '<user>' }
    ) | Where-Object { $_.Name -and $_.Name.Length -ge 3 }   # LogRedactor.MinNameLength
}

function Hide-Private([string]$Text) {
    $culture = [System.Text.RegularExpressions.RegexOptions]::CultureInvariant
    $ignore = [System.Text.RegularExpressions.RegexOptions]::IgnoreCase
    foreach ($rule in $script:redactRules) {
        $options = if ($rule.I) { $culture -bor $ignore } else { $culture }
        $Text = [regex]::new($rule.P, $options).Replace($Text, $rule.R)
    }
    foreach ($name in Get-HiddenNames) {
        $pattern = '(?<![\p{L}\p{N}_])' + [regex]::Escape($name.Name) + '(?![\p{L}\p{N}_])'
        $Text = [regex]::new($pattern, $culture -bor $ignore).Replace($Text, $name.R)
    }
    return $Text
}

function Write-Hidden([string]$Text, [string]$Target) {
    $hidden = Hide-Private $Text
    [System.IO.File]::WriteAllText($Target, $hidden + [Environment]::NewLine, [System.Text.UTF8Encoding]::new($false))
    $counts = foreach ($p in '<ip>', '<mac>', '<redacted>', '<email>', '<user>', '<pc>', '<steamid>') {
        $n = ([regex]::Matches($hidden, [regex]::Escape($p))).Count
        if ($n) { "$p $n" }
    }
    Write-Host ('hidden: ' + $(if ($counts) { $counts -join ', ' } else { 'nothing' }))
}

function Save-SessionMark {
    New-Item -ItemType Directory -Force $stateDir | Out-Null
    Set-Content -LiteralPath $sessionMark -Value (Get-TabletClock) -Encoding ascii
}
function Get-TabletClock { (Invoke-Shell "date '+%m-%d %H:%M:%S.000'").Trim() }

# Moonlight's log only (all of its processes, by its Android user id), from $From (Get-TabletClock) or, without it, from
# the last stream's start. The video buffer notes (gralloc4, thousands of lines a session) are left out.
function Invoke-Logcat([string]$From) {
    $m = [regex]::Match((Invoke-Shell "pm list packages -U $moonlight"), "package:$([regex]::Escape($moonlight)) uid:(\d+)")
    if (-not $m.Success) { throw 'logcat: Moonlight is not installed.' }
    $since = ''
    $mark = if ($From) { $From } elseif (Test-Path -LiteralPath $sessionMark) { (Get-Content -LiteralPath $sessionMark -Raw).Trim() }
    if ($mark -match '^\d\d-\d\d \d\d:\d\d:\d\d\.\d{3}$') { $since = " -t '$mark'" }
    $text = Invoke-Shell "logcat -d -v threadtime --uid=$($m.Groups[1].Value)$since '*:V' 'gralloc4:S'"
    if ($Out) { $target = $Out } else {
        New-Item -ItemType Directory -Force $stateDir | Out-Null
        $target = Join-Path $stateDir ('moonlight-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')
    }
    Write-Hidden $text $target
    $lines = @($text -split "`n").Count
    Write-Host "logcat: $target ($lines lines, $(if ($since) { "since$($since.Replace("'", ''))" } else { 'whole buffer: no stream mark' }))"
}

function Invoke-Redact {
    if (-not $In -or -not (Test-Path -LiteralPath $In)) { throw 'redact: give -In, a text file.' }
    $text = [System.IO.File]::ReadAllText((Resolve-Path -LiteralPath $In).Path)
    if ($Out) { Write-Hidden $text.TrimEnd() $Out; Write-Host "redact: $Out" } else { Hide-Private $text }
}

# ---- The PC side of the test (E47) -------------------------------------------------------------------------------------

# The app's last answer to an operation since a moment, from app.log (its lines start with the local time), or $null.
# Sunshine may end a session twice: the "nothing-to-do" answer after the real one does not count.
function Get-SessionAnswer([string]$Op, [datetime]$After) {
    if (-not (Test-Path -LiteralPath $AppLog)) { return $null }
    # ReadWrite sharing: the app is writing to the file.
    $stream = [System.IO.File]::Open($AppLog, 'Open', 'Read', 'ReadWrite')
    try { $text = [System.IO.StreamReader]::new($stream).ReadToEnd() } finally { $stream.Dispose() }
    $pattern = "(?m)^(?<at>\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d{3}) .*request answered: op '$Op', ok (?<ok>\w+), state '(?<state>[^']*)'"
    $culture = [System.Globalization.CultureInfo]::InvariantCulture
    $found = [regex]::Matches($text, $pattern) |
        Where-Object { [datetime]::ParseExact($_.Groups['at'].Value, 'yyyy-MM-dd HH:mm:ss.fff', $culture) -ge $After } |
        Sort-Object { $_.Groups['state'].Value -ne 'nothing-to-do' }, { $_.Index } |
        Select-Object -Last 1
    if (-not $found) { return $null }
    return @{ Ok = $found.Groups['ok'].Value -eq 'True'; State = $found.Groups['state'].Value }
}

function Wait-SessionAnswer([string]$Op, [datetime]$After, [int]$TimeoutSeconds) {
    $until = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        $answer = Get-SessionAnswer $Op $After
        if ($answer) { return $answer }
        Start-Sleep -Milliseconds 500
    } while ((Get-Date) -lt $until)
    return $null
}

$script:failed = $false
function Write-Step([string]$Name, [ValidateSet('PASS', 'FAIL', 'SKIP')][string]$Result, [string]$Detail = '') {
    if ($Result -eq 'FAIL') { $script:failed = $true }
    $script:steps += "$Result  $Name" + $(if ($Detail) { " ($Detail)" })
}
$script:steps = @()

# Checks one answer of the app. A session that changed the PC ('applied') must end with it put back ('reverted').
function Test-SessionAnswer([string]$Op, [datetime]$After, [int]$TimeoutSeconds, [string]$ExpectedState = '') {
    $name = "the app answered $Op"
    if (-not (Test-Path -LiteralPath $AppLog)) { Write-Step $name 'SKIP' 'no app.log on this PC'; return $null }
    $answer = Wait-SessionAnswer $Op $After $TimeoutSeconds
    if (-not $answer) { Write-Step $name 'FAIL' "nothing in app.log after $TimeoutSeconds s"; return $null }
    $good = $answer.Ok -and (-not $ExpectedState -or $answer.State -eq $ExpectedState)
    Write-Step $name $(if ($good) { 'PASS' } else { 'FAIL' }) "ok $($answer.Ok), state '$($answer.State)'"
    return $answer
}

function Invoke-PcLog {
    if (-not $Since) { throw "pclog: give -Since 'yyyy-MM-dd HH:mm:ss'." }
    $after = [datetime]::Parse($Since, [System.Globalization.CultureInfo]::InvariantCulture)
    $start = Test-SessionAnswer 'session-start' $after 0
    $expected = if ($start -and $start.State -eq 'applied') { 'reverted' } else { '' }
    Test-SessionAnswer 'session-end' $after 0 $expected | Out-Null
    $script:steps | ForEach-Object { Write-Host $_ }
}

# The automatic stream test. Everything it opened is closed by cleanup, even when a step fails.
function Invoke-Run {
    $started = Get-Date
    $answer = $null
    $streamed = $false
    try {
        Invoke-Stream
        $streamed = $true
        Write-Step 'stream on screen, controller seen by the PC' 'PASS'
        $answer = Test-SessionAnswer 'session-start' $started 15
        Start-Sleep -Seconds $WaitSeconds
        Write-Step "stream still on screen after $WaitSeconds s" $(if (Test-StreamShown) { 'PASS' } else { 'FAIL' })
        foreach ($take in 'Invoke-Shot', 'Invoke-PcShot') {
            try { & $take } catch { Write-Warning "${take}: $($_.Exception.Message)" }
        }
    } catch {
        Write-Step 'stream' 'FAIL' (Hide-Private $_.Exception.Message)
    } finally {
        Invoke-Cleanup
        if ($streamed) {
            $expected = if ($answer -and $answer.State -eq 'applied') { 'reverted' } else { '' }
            Test-SessionAnswer 'session-end' $started 60 $expected | Out-Null
        }
        try { $script:Out = $null; Invoke-Logcat; Write-Step "Moonlight's log saved" 'PASS' }
        catch { Write-Step "Moonlight's log saved" 'FAIL' (Hide-Private $_.Exception.Message) }
    }
    Write-Host ''
    $script:steps | ForEach-Object { Write-Host $_ }
}

function Invoke-Check {
    Write-Host "adb: $(Find-Adb)"
    Get-Device
    $size = Get-ScreenSize
    Write-Host "device: ok, screen $($size.W)x$($size.H)"
    $pkg = Invoke-Shell "pm list packages $moonlight"
    Write-Host ('moonlight: ' + $(if ($pkg -match "package:$moonlight\b") { 'installed' } else { 'NOT installed' }))
    Write-Host ('pin saved: ' + $(if (Read-Pin) { 'yes' } else { 'no' }))
    Write-Host ('screen: ' + $(if (Test-Awake) { 'on' } else { 'off' }) + ', ' + $(if (Test-Locked) { 'locked' } else { 'unlocked' }))
    Write-Host ('controller: ' + $(if (Get-PadProcess) { 'plugged in' } else { 'not plugged in' }))
}

switch ($Command) {
    'check' { Invoke-Check }
    'unlock' { Get-Device; Invoke-Unlock }
    'lock' { Get-Device; Invoke-Lock }
    'stream' { Get-Device; Invoke-Stream }
    'pause' { Get-Device; Invoke-Pause }
    'resume' { Get-Device; Invoke-Resume }
    'press' { Get-Device; Invoke-Press $Buttons $HoldMs }
    'shot' { Get-Device; Invoke-Shot }
    'pcshot' { Invoke-PcShot }
    'tap' { Get-Device; Invoke-Tap }
    'key' { Get-Device; Invoke-Shell "input keyevent KEYCODE_$($Key.ToUpperInvariant())" | Out-Null; Write-Host "key: $Key" }
    'stop' { Get-Device; Invoke-Stop }
    'cleanup' { Get-Device; Invoke-Cleanup }
    'logcat' { Get-Device; Invoke-Logcat }
    'redact' { Invoke-Redact }
    'pclog' { Invoke-PcLog }
    'run' { Get-Device; Invoke-Run }
}
if ($script:failed) { exit 1 }
