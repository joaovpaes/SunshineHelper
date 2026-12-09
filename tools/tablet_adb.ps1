# S-ADB (spike, E47 antecipado): drive the test tablet (AP4) over the USB cable with adb, so a local Claude session
# can run the end-to-end check alone: wake and unlock, open the stream in Moonlight, take a screenshot, tap the
# on-screen controls, end the stream and lock again.
# Requirement only of this test environment (P14): Android platform-tools (adb) on the PC and USB debugging on the
# tablet. Nothing in the app.
# The tablet PIN lives in the Windows Credential Manager (generic credential "SunshineHelper/AP4"), never in the repo,
# in a parameter or in a log (P11). The host uniqueid is read from Sunshine at run time and never printed.
#
# Usage: tools\tablet_adb.ps1 <command> [options]
#   check                  adb found, one device, screen size, Moonlight installed, PIN saved, locked or not
#   unlock                 wake the screen and type the saved PIN (does nothing if already unlocked)
#   lock                   put the screen to sleep (locks it)
#   stream [-App name]     open the stream of a Sunshine app in Moonlight (default: the first app in apps.json)
#   shot [-Out file.png]   save a screenshot of the tablet (default: scratch folder under %TEMP%)
#   tap -X 0.5 -Y 0.5 [-HoldMs 0]   touch at a fraction of the screen (0..1); HoldMs > 0 holds it
#   press -Buttons 'back,y' -HoldMs 5000   controller buttons, together (a virtual gamepad; about 4 s more)
#   key -Key BACK          send an Android key (BACK, HOME, ...)
#   stop                   end the stream for good (Moonlight > Quit game: Playnite closes), then close Moonlight
#   disconnect             only close Moonlight: the session stays open on the PC to be resumed (F-8)
#   cleanup                stop (if a session is running) and lock; never throws. Run it at the end of every test
#   run [-App name]        unlock, stream, wait, shot, cleanup (the whole spike once)
#
# Tablet setting the controller needs: Moonlight > Settings > "Show on-screen controls" ON. With it on, Moonlight keeps
# controller 0 alive on the PC; with it off, Sunshine unplugs the virtual pad as soon as it is made (S-ADB2).
param(
    [Parameter(Position = 0, Mandatory)]
    [ValidateSet('check', 'unlock', 'lock', 'stream', 'shot', 'tap', 'press', 'key', 'stop', 'disconnect', 'cleanup', 'run')]
    [string]$Command,
    [string]$App,
    [string]$Out,
    [double]$X = 0.5,
    [double]$Y = 0.5,
    [int]$HoldMs = 0,
    [string]$Buttons = 'a',
    [string]$Key = 'BACK',
    [int]$WaitSeconds = 15,
    [string]$Adb,
    [string]$CredentialTarget = 'SunshineHelper/AP4',
    [string]$SunshineState = 'C:\Program Files\Sunshine\config\sunshine_state.json'
)

$ErrorActionPreference = 'Stop'
$moonlight = 'com.limelight'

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
    try { $output = & $script:adbExe @Arguments 2>&1 } finally { $ErrorActionPreference = $previous }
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
    if ($ready.Count -eq 0) { throw 'No tablet over adb: check the cable and USB debugging.' }
    if ($ready.Count -gt 1) { throw 'More than one Android device: keep only the tablet connected.' }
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

function Get-HostUniqueId {
    if (-not (Test-Path $SunshineState)) { throw "Sunshine state not found: $SunshineState" }
    $state = Get-Content $SunshineState -Raw | ConvertFrom-Json
    $id = $state.root.uniqueid
    if (-not $id) { throw 'No uniqueid in the Sunshine state file.' }
    return $id
}

# Moonlight's own shortcut entry point (ShortcutTrampoline): host UUID + app name start the stream directly.
function Invoke-Stream {
    $id = Get-HostUniqueId
    if (-not $App) {
        $apps = Join-Path (Split-Path $SunshineState) 'apps.json'
        $App = @((Get-Content $apps -Raw | ConvertFrom-Json).apps)[0].name
        if (-not $App) { throw "No app in ${apps}: give -App." }
    }
    Initialize-XInput
    $baseline = [ShXInput]::Count()   # pads already on the PC (a real controller, say): the stream's must be a new one
    $line = "am start -n $moonlight/.ShortcutTrampoline --es UUID '$id' --es Name '$env:COMPUTERNAME' --es AppName '$App'"
    $result = Invoke-Shell $line
    if ($result -match 'Error') { throw 'Moonlight refused the start command (see adb output, uniqueid hidden).' }
    Write-Host "stream: asked Moonlight to open '$App'"
    Wait-StreamShown
    # Nothing is sent before the PC recognizes the controller (it takes a while after the stream starts).
    Wait-PadReady $baseline
}

# The stream screen (Moonlight's Game activity) is in front on the tablet.
function Test-StreamShown { return [bool]((Invoke-Shell 'dumpsys activity activities') -match 'ResumedActivity.*com\.limelight/\.Game') }
function Wait-StreamShown([int]$TimeoutSeconds = 30) {
    $until = (Get-Date).AddSeconds($TimeoutSeconds)
    while (-not (Test-StreamShown)) {
        if ((Get-Date) -gt $until) { throw "stream: not on screen after $TimeoutSeconds s (is Sunshine running?)." }
        Start-Sleep -Milliseconds 700
    }
    Start-Sleep -Seconds 2   # the first second of the stream is black
    Write-Host 'stream: on screen'
}

function Invoke-Shot {
    $target = $Out
    if (-not $target) {
        $folder = Join-Path $env:TEMP 'sunshinehelper-tablet'
        New-Item -ItemType Directory -Force $folder | Out-Null
        $target = Join-Path $folder ('tablet-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.png')
    }
    $remote = '/sdcard/sh-shot.png'
    Invoke-Shell "screencap -p $remote" | Out-Null
    Invoke-Adb @('pull', $remote, $target) | Out-Null
    Invoke-Shell "rm $remote" | Out-Null
    Write-Host "shot: $target"
}

function Invoke-Tap {
    if ($X -lt 0 -or $X -gt 1 -or $Y -lt 0 -or $Y -gt 1) { throw 'X and Y are fractions of the screen, 0 to 1.' }
    $size = Get-ScreenSize
    $px = [int]($size.W * $X); $py = [int]($size.H * $Y)
    if (Test-StreamShown) { Wait-PadReady }   # a tap on the stream may be an on-screen button: wait for the controller
    if ($HoldMs -gt 0) { Invoke-Shell "input swipe $px $py $px $py $HoldMs" | Out-Null }
    else { Invoke-Shell "input tap $px $py" | Out-Null }
    Write-Host "tap: $px,$py hold $HoldMs ms"
}

# Controller buttons, alone or together (combos such as View + Y): a virtual USB gamepad on the tablet, made with
# Android's own "hid" tool (/dev/uhid; the adb shell user may use it, no root). Moonlight takes it as a real
# controller and Sunshine presses the same buttons on the PC pad. Proven in the spike: L3 + R3 arrive together.
# Not used: "input gamepad keyevent" (Moonlight ignores a key with no device: at most it becomes a keyboard key)
# and "sendevent" multi-touch (SELinux blocks writing to /dev/input even for the input group).
$script:padButtons = @{
    a = 1; b = 2; x = 4; y = 5; lb = 7; rb = 8; lt = 9; rt = 10
    back = 11; view = 11; start = 12; menu = 12; guide = 13; l3 = 14; ls = 14; r3 = 15; rs = 15
}
# Generic gamepad: 16 buttons (bit 0 = button 1) and 4 centered axes; report = 2 bytes of buttons + 4 axes.
$script:padDescriptor = '5,1,9,5,161,1,5,9,25,1,41,16,21,0,37,1,117,1,149,16,129,2,5,1,9,48,9,49,9,50,9,53,21,129,37,127,117,8,149,4,129,2,192'

function Get-PadReport([string]$ButtonList) {
    $mask = 0
    foreach ($name in ($ButtonList -split '[,+ ]' | Where-Object { $_ })) {
        $n = $script:padButtons[$name.ToLowerInvariant()]
        if (-not $n) { throw "Unknown button '$name'. Known: $(($script:padButtons.Keys | Sort-Object) -join ', ')" }
        $mask = $mask -bor (1 -shl ($n - 1))
    }
    return "$($mask -band 0xFF),$(($mask -shr 8) -band 0xFF),0,0,0,0"
}

$script:padRefused = 'controller refused: Sunshine unplugged the virtual pad. Turn on Moonlight > Settings > "Show on-screen controls" on the tablet.'

# What the PC sees for each name (XInput wButtons; lt/rt are the trigger values). guide is not in XInputGetState.
$script:xinputMask = @{
    a = 0x1000; b = 0x2000; x = 0x4000; y = 0x8000; lb = 0x0100; rb = 0x0200
    back = 0x0020; view = 0x0020; start = 0x0010; menu = 0x0010; l3 = 0x0040; ls = 0x0040; r3 = 0x0080; rs = 0x0080
}

# Whether Sunshine unplugged the virtual pad right after making it (Moonlight's on-screen controls off), from its log.
function Test-PadDropped {
    $log = Join-Path (Split-Path $SunshineState) 'sunshine.log'
    if (-not (Test-Path $log)) { return $false }
    $state = ''
    foreach ($line in (Get-Content $log -Tail 4000)) {
        if ($line -match 'CLIENT CONNECTED') { $state = '' }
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
    public static int Count() {
        int n = 0; STATE s;
        for (int i = 0; i < 4; i++) if (XInputGetState(i, out s) == 0) n++;
        return n;
    }
    // True when any connected pad holds all the wanted buttons (and triggers, when asked).
    public static bool Holds(int buttons, bool lt, bool rt) {
        for (int i = 0; i < 4; i++) {
            STATE s;
            if (XInputGetState(i, out s) != 0) continue;
            if ((s.Buttons & buttons) == buttons && (!lt || s.LeftTrigger > 100) && (!rt || s.RightTrigger > 100)) return true;
        }
        return false;
    }
}
'@
}

# Runs one virtual-pad script on the tablet and watches the PC meanwhile; true when $Done held at some moment.
function Send-PadScript([string[]]$Lines, [scriptblock]$Done) {
    $local = Join-Path $env:TEMP ('sh-pad-' + [guid]::NewGuid().ToString('n') + '.json')
    try {
        [IO.File]::WriteAllText($local, ($Lines -join "`n"))
        Invoke-Adb @('push', $local, '/data/local/tmp/sh-pad.json') | Out-Null
        if (-not $script:adbExe) { $script:adbExe = Find-Adb }
        $proc = Start-Process -FilePath $script:adbExe -ArgumentList 'shell', 'hid', '/data/local/tmp/sh-pad.json' -NoNewWindow -PassThru
        $seen = $false
        while (-not $proc.HasExited) {
            if (-not $seen -and (& $Done)) { $seen = $true }
            Start-Sleep -Milliseconds 15
        }
        Invoke-Shell 'rm /data/local/tmp/sh-pad.json' | Out-Null
        return $seen
    } finally { Remove-Item $local -ErrorAction SilentlyContinue }
}

$script:padRegister = "{`"id`":1,`"command`":`"register`",`"name`":`"SunshineHelper test pad`",`"vid`":4660,`"pid`":22136,`"bus`":`"usb`",`"descriptor`":[$($script:padDescriptor)]}"

# Waits until the PC has more pads than $Baseline (the pad is only made after Moonlight reports a controller). With
# the on-screen controls on, the pad stays after the virtual one is gone.
function Wait-PadReady([int]$Baseline = 0) {
    Initialize-XInput
    if ([ShXInput]::Count() -gt $Baseline) { return }
    # Moonlight only reports a controller after some input: a tiny right-stick nudge (about 11%, inside the usual 24%
    # stick dead zone, so neither Playnite nor a game moves) each second, never a button.
    $rest = @($script:padRegister, '{"id":1,"command":"delay","duration":1000}') + @(1..8 | ForEach-Object {
        '{"id":1,"command":"report","report":[0,0,0,0,14,0]}', '{"id":1,"command":"delay","duration":150}',
        '{"id":1,"command":"report","report":[0,0,0,0,0,0]}', '{"id":1,"command":"delay","duration":850}' })
    $started = Get-Date
    for ($try = 1; $try -le 3; $try++) {
        if (Send-PadScript $rest { [ShXInput]::Count() -gt $Baseline }) {
            Start-Sleep -Seconds 1
            if ([ShXInput]::Count() -le $Baseline) { break }   # made and unplugged at once
            Write-Host ("controller: recognized on the PC after {0:N0} s" -f ((Get-Date) - $started).TotalSeconds)
            return
        }
        if (Test-PadDropped) { break }
    }
    if (Test-PadDropped) { throw $script:padRefused }
    throw 'controller: the PC never recognized it (is the stream open?).'
}

function Invoke-Press([string]$ButtonList, [int]$Hold) {
    Wait-PadReady
    $report = Get-PadReport $ButtonList
    $names = @($ButtonList -split '[,+ ]' | Where-Object { $_ } | ForEach-Object { $_.ToLowerInvariant() })
    $want = 0; foreach ($n in $names) { if ($script:xinputMask[$n]) { $want = $want -bor $script:xinputMask[$n] } }
    $lt = $names -contains 'lt'; $rt = $names -contains 'rt'
    $holdMs = [Math]::Max($Hold, 100)
    $lines = @(
        $script:padRegister,
        '{"id":1,"command":"delay","duration":3000}',          # Moonlight and Sunshine see the new controller
        '{"id":1,"command":"report","report":[0,0,0,0,0,0]}',
        '{"id":1,"command":"delay","duration":500}',
        "{`"id`":1,`"command`":`"report`",`"report`":[$report]}",
        "{`"id`":1,`"command`":`"delay`",`"duration`":$holdMs}",
        '{"id":1,"command":"report","report":[0,0,0,0,0,0]}',
        '{"id":1,"command":"delay","duration":800}'
    )
    # The pad is already on the PC (Wait-PadReady); still, try up to 3 times until the PC shows the buttons
    # (guide cannot be read, so it is sent once and not checked).
    $checkable = $want -ne 0 -or $lt -or $rt
    for ($try = 1; $try -le 3; $try++) {
        $seen = Send-PadScript $lines { [ShXInput]::Holds($want, $lt, $rt) }
        if (-not $checkable) { Write-Host "press: $ButtonList for $holdMs ms (not checked)"; return }
        if ($seen) { Write-Host "press: $ButtonList for $holdMs ms, seen on the PC (try $try)"; return }
        if (Test-PadDropped) { throw $script:padRefused }
    }
    throw "press: the PC never saw '$ButtonList' after 3 tries (is the stream open?)."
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

# Ends the session for good, as a person would: Moonlight > the PC > hold the running app > Quit game > Yes.
# Closing Moonlight alone only disconnects: Playnite and the session stay open on the PC (S-ADB2).
function Invoke-Quit {
    Invoke-Unlock   # a locked tablet shows no Moonlight; the session may still be open on the PC
    Invoke-Shell "am force-stop $moonlight" | Out-Null
    Invoke-Shell "monkey -p $moonlight -c android.intent.category.LAUNCHER 1" | Out-Null
    $pc = Find-UiNode "(?i)^$([regex]::Escape($env:COMPUTERNAME))\|.*grid_text"
    if (-not $pc) { throw "quit: the PC '$env:COMPUTERNAME' is not in Moonlight's list." }
    Invoke-Shell "input tap $($pc.X) $($pc.Y)" | Out-Null
    if (-not (Find-UiNode 'appListText')) { throw "quit: Moonlight did not open the PC's app list." }
    $running = Find-UiNode 'grid_overlay' 2500   # the play mark on the app that is running
    if (-not $running) { Write-Host 'quit: no session running'; return }
    Invoke-Shell "input swipe $($running.X) $($running.Y) $($running.X) $($running.Y) 900" | Out-Null
    $quit = Find-UiNode '^(Sair do Jogo|Quit Session|Quit Game)\|'
    if (-not $quit) { throw 'quit: no "Quit game" in the app menu.' }
    Invoke-Shell "input tap $($quit.X) $($quit.Y)" | Out-Null
    $yes = Find-UiNode 'android:id/button1'
    if (-not $yes) { throw 'quit: no confirmation button.' }
    Invoke-Shell "input tap $($yes.X) $($yes.Y)" | Out-Null
    # Moonlight clears the "running" mark only after Sunshine answers: wait up to 10 s for it to go.
    $until = (Get-Date).AddSeconds(10)
    while (Get-UiNodes | Where-Object { $_.Id -match 'grid_overlay' }) {
        if ((Get-Date) -gt $until) { throw 'quit: the app still shows as running after 10 s.' }
        Start-Sleep -Milliseconds 800
    }
    Write-Host 'quit: session ended on the PC'
}

function Invoke-Stop {
    try { Invoke-Quit } finally { Invoke-Shell "am force-stop $moonlight" | Out-Null }
    Write-Host 'stop: Moonlight closed'
}

# End of every test: never leaves the stream, Playnite or the tablet open, and never throws (only warns).
function Invoke-Cleanup {
    try { Invoke-Stop } catch { Write-Warning "cleanup: $($_.Exception.Message)"; Invoke-Shell "am force-stop $moonlight" | Out-Null }
    try { Invoke-Lock } catch { Write-Warning "cleanup: $($_.Exception.Message)" }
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
}

switch ($Command) {
    'check' { Invoke-Check }
    'unlock' { Get-Device; Invoke-Unlock }
    'lock' { Get-Device; Invoke-Lock }
    'stream' { Get-Device; Invoke-Stream }
    'shot' { Get-Device; Invoke-Shot }
    'tap' { Get-Device; Invoke-Tap }
    'press' { Get-Device; Invoke-Press $Buttons $HoldMs }
    'key' { Get-Device; Invoke-Shell "input keyevent KEYCODE_$($Key.ToUpperInvariant())" | Out-Null; Write-Host "key: $Key" }
    'stop' { Get-Device; Invoke-Stop }
    'disconnect' { Get-Device; Invoke-Shell "am force-stop $moonlight" | Out-Null; Write-Host 'disconnect: Moonlight closed, session left open' }
    'cleanup' { Get-Device; Invoke-Cleanup }
    'run' {
        Get-Device
        try {
            Invoke-Unlock
            Invoke-Stream
            Start-Sleep -Seconds $WaitSeconds
            Invoke-Shot
        } finally { Invoke-Cleanup }
    }
}
