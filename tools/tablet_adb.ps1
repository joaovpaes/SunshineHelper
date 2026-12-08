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
#   stop                   close Moonlight (ends the stream from the client side)
#   run [-App name]        unlock, stream, wait, shot, stop, lock (the whole spike once)
param(
    [Parameter(Position = 0, Mandatory)]
    [ValidateSet('check', 'unlock', 'lock', 'stream', 'shot', 'tap', 'press', 'key', 'stop', 'run')]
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
    $line = "am start -n $moonlight/.ShortcutTrampoline --es UUID '$id' --es Name '$env:COMPUTERNAME' --es AppName '$App'"
    $result = Invoke-Shell $line
    if ($result -match 'Error') { throw 'Moonlight refused the start command (see adb output, uniqueid hidden).' }
    Write-Host "stream: asked Moonlight to open '$App'"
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

function Invoke-Press([string]$ButtonList, [int]$Hold) {
    $report = Get-PadReport $ButtonList
    $holdMs = [Math]::Max($Hold, 100)
    $lines = @(
        "{`"id`":1,`"command`":`"register`",`"name`":`"SunshineHelper test pad`",`"vid`":4660,`"pid`":22136,`"bus`":`"usb`",`"descriptor`":[$($script:padDescriptor)]}",
        '{"id":1,"command":"delay","duration":3000}',          # Moonlight and Sunshine see the new controller
        '{"id":1,"command":"report","report":[0,0,0,0,0,0]}',
        '{"id":1,"command":"delay","duration":500}',
        "{`"id`":1,`"command`":`"report`",`"report`":[$report]}",
        "{`"id`":1,`"command`":`"delay`",`"duration`":$holdMs}",
        '{"id":1,"command":"report","report":[0,0,0,0,0,0]}',
        '{"id":1,"command":"delay","duration":800}'
    )
    $local = Join-Path $env:TEMP ('sh-pad-' + [guid]::NewGuid().ToString('n') + '.json')
    try {
        [IO.File]::WriteAllText($local, ($lines -join "`n"))
        Invoke-Adb @('push', $local, '/data/local/tmp/sh-pad.json') | Out-Null
        Invoke-Shell 'hid /data/local/tmp/sh-pad.json' | Out-Null
        Invoke-Shell 'rm /data/local/tmp/sh-pad.json' | Out-Null
    } finally { Remove-Item $local -ErrorAction SilentlyContinue }
    Write-Host "press: $ButtonList for $holdMs ms"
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
    'stop' { Get-Device; Invoke-Shell "am force-stop $moonlight" | Out-Null; Write-Host 'stop: Moonlight closed' }
    'run' {
        Get-Device
        try {
            Invoke-Unlock
            Invoke-Stream
            Start-Sleep -Seconds $WaitSeconds
            Invoke-Shot
        } finally {
            Invoke-Shell "am force-stop $moonlight" | Out-Null
            Invoke-Lock
        }
    }
}
