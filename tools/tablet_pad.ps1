# The virtual controller on the tablet, for tablet_adb.ps1: plug it in, wait for it, press and unplug. Loaded after $stateDir is known.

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

# -Blind: with Moonlight's mouse mode on, the controller does not reach the PC (CE5): sent once, not checked.
function Invoke-Press([string]$ButtonList, [int]$Hold, [switch]$Blind) {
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
    $checkable = -not $Blind -and ($want -ne 0 -or $lt -or $rt)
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
