# Read-only view of this PC for the tablet end-to-end test (tablet_e2e.ps1): screen mode, HDR, RTSS cap, window in
# front, frozen processes, taskbar, the app's log and session file. Nothing here changes the PC.

Add-Type -AssemblyName System.Drawing
if (-not ('ShPc' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public static class ShPc {
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettingsW(string name, int mode, byte[] devmode);
    [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);
    [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint flags, ref uint paths, byte[] pathArray, ref uint modes, byte[] modeArray, IntPtr topology);
    [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(byte[] packet);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowW(string cls, string title);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);

    static byte[] Mode(int index) {                                          // -1: the one in use
        var mode = new byte[220];
        BitConverter.GetBytes((short)220).CopyTo(mode, 68);                  // DEVMODEW.dmSize
        return EnumDisplaySettingsW(null, index, mode) ? mode : null;
    }
    static string Size(byte[] mode) { return BitConverter.ToInt32(mode, 172) + "x" + BitConverter.ToInt32(mode, 176); }
    static int Hertz(byte[] mode) { return BitConverter.ToInt32(mode, 184); }
    public static string Resolution() { var now = Mode(-1); return now == null ? "?" : Size(now); }
    // The resolutions the main screen takes at the refresh rate in use, which the app never changes.
    public static string[] Modes() {
        var sizes = new List<string>();
        var now = Mode(-1);
        for (int i = 0; now != null; i++) {
            var mode = Mode(i);
            if (mode == null) break;
            if (Hertz(mode) == Hertz(now) && !sizes.Contains(Size(mode))) sizes.Add(Size(mode));
        }
        return sizes.ToArray();
    }
    // HDR of the first active screen, as the app reads it.
    public static bool Hdr() {
        uint paths, modes;
        if (GetDisplayConfigBufferSizes(2, out paths, out modes) != 0) return false;
        var pathArray = new byte[paths * 72]; var modeArray = new byte[modes * 64];
        if (QueryDisplayConfig(2, ref paths, pathArray, ref modes, modeArray, IntPtr.Zero) != 0) return false;
        var packet = new byte[32];
        BitConverter.GetBytes(9).CopyTo(packet, 0);                          // GET_ADVANCED_COLOR_INFO
        BitConverter.GetBytes(32).CopyTo(packet, 4);
        Array.Copy(pathArray, 20, packet, 8, 12);                            // targetInfo: adapterId + id
        if (DisplayConfigGetDeviceInfo(packet) != 0) return false;
        return (BitConverter.ToUInt32(packet, 20) & 2) != 0;
    }
    public static int ForegroundPid() { uint pid; GetWindowThreadProcessId(GetForegroundWindow(), out pid); return (int)pid; }
    public static bool TaskbarVisible() { return IsWindowVisible(FindWindowW("Shell_TrayWnd", null)); }
}
'@
}
[ShPc]::SetProcessDPIAware() | Out-Null

$appData = Join-Path $env:LOCALAPPDATA 'SunshineHelper'
$rtssProfile = Join-Path ${env:ProgramFiles(x86)} 'RivaTuner Statistics Server\Profiles\Global'

function Get-RtssLimit {
    if (-not (Test-Path -LiteralPath $rtssProfile)) { return $null }
    # RTSS or the app may be writing the file (a byte range is locked): try again for up to 2 s.
    $m = $null
    foreach ($try in 1..10) {
        try { $m = Select-String -LiteralPath $rtssProfile -Pattern '^Limit=(\d+)' -ErrorAction Stop | Select-Object -First 1; break }
        catch { Start-Sleep -Milliseconds 200 }
    }
    if ($m) { return [int]$m.Matches[0].Groups[1].Value }
    return $null
}

function Get-PcState { [pscustomobject]@{ Resolution = [ShPc]::Resolution(); Hdr = [ShPc]::Hdr(); Fps = Get-RtssLimit } }

function Get-ScreenModes { [ShPc]::Modes() }

function Format-PcState($State) { "$($State.Resolution), HDR $($State.Hdr), FPS $($State.Fps)" }

function Get-ForegroundName {
    $p = Get-Process -Id ([ShPc]::ForegroundPid()) -ErrorAction SilentlyContinue
    if ($p) { return $p.ProcessName }
    return ''
}

# Every thread waiting as "suspended": how the app freezes a game.
function Test-Frozen([string]$ProcessName) {
    $threads = @(Get-Process -Name $ProcessName -ErrorAction SilentlyContinue | ForEach-Object { $_.Threads })
    if ($threads.Count -eq 0) { return $false }
    $running = @($threads | Where-Object { $_.ThreadState -ne 'Wait' -or $_.WaitReason -ne 'Suspended' })
    return $running.Count -eq 0
}

function Read-Shared([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return '' }
    # The app is writing to it: share everything (never block its file swap) and try again while it holds the file.
    foreach ($try in 1..20) {
        try { $stream = [System.IO.File]::Open($Path, 'Open', 'Read', 'ReadWrite, Delete') }
        catch { if ($try -eq 20) { throw }; Start-Sleep -Milliseconds 100; continue }
        try { return [System.IO.StreamReader]::new($stream).ReadToEnd() } finally { $stream.Dispose() }
    }
}

function Get-LogMark { return (Read-Shared (Join-Path $appData 'logs\app.log')).Length }

function Get-LogSince([int]$Mark) {
    $text = Read-Shared (Join-Path $appData 'logs\app.log')
    if ($text.Length -lt $Mark) { return $text }   # the log rotated
    return $text.Substring($Mark)
}

function Wait-Until([scriptblock]$Condition, [int]$TimeoutSeconds = 15) {
    $until = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        if (Get-Command Stop-IfCancelled -ErrorAction SilentlyContinue) { Stop-IfCancelled }
        if (& $Condition) { return $true }
        Start-Sleep -Milliseconds 400
    } while ((Get-Date) -lt $until)
    return $false
}

function Get-Session {
    $text = Read-Shared (Join-Path $appData 'state\current-session.json')
    if (-not $text) { return $null }
    try { return $text | ConvertFrom-Json } catch { return $null }   # caught mid-write
}

# A small grey copy of the PC's main screen, to compare two moments of Playnite.
function Get-ScreenPrint {
    $w, $h = [ShPc]::Resolution() -split 'x' | ForEach-Object { [int]$_ }
    $full = New-Object System.Drawing.Bitmap $w, $h
    $small = New-Object System.Drawing.Bitmap 96, 54
    try {
        $g = [System.Drawing.Graphics]::FromImage($full)
        try { $g.CopyFromScreen(0, 0, 0, 0, $full.Size) } finally { $g.Dispose() }
        $g = [System.Drawing.Graphics]::FromImage($small)
        try { $g.DrawImage($full, 0, 0, 96, 54) } finally { $g.Dispose() }
        $grey = New-Object int[] (96 * 54)
        for ($y = 0; $y -lt 54; $y++) {
            for ($x = 0; $x -lt 96; $x++) { $c = $small.GetPixel($x, $y); $grey[$y * 96 + $x] = ($c.R + $c.G + $c.B) / 3 }
        }
        return , $grey
    } finally { $full.Dispose(); $small.Dispose() }
}

# Share (0 to 100) of the points that changed between two prints.
function Compare-ScreenPrint([int[]]$A, [int[]]$B) {
    $changed = 0
    for ($i = 0; $i -lt $A.Length; $i++) { if ([Math]::Abs($A[$i] - $B[$i]) -gt 24) { $changed++ } }
    return [Math]::Round(100.0 * $changed / $A.Length, 1)
}

# Playnite in the Windows mixer, on every active output: 'muted', 'audible' or 'no sound session'. Read only; the
# declarations follow src/SunshineHelper.Infrastructure/Audio/CoreAudioInterop.cs (only the vtable slots used here).
if (-not ('ShAudio' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public static class ShAudio {
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevices { [PreserveSig] int EnumAudioEndpoints(int flow, int state, out IDeviceList list); }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDeviceList { [PreserveSig] int GetCount(out uint count); [PreserveSig] int Item(uint index, out IDevice device); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice { [PreserveSig] int Activate(ref Guid iid, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object result); }
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IManager { int Slot1(); int Slot2(); [PreserveSig] int GetSessionEnumerator(out ISessions sessions); }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISessions { [PreserveSig] int GetCount(out int count); [PreserveSig] int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session); }
    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IControl { int S1(); int S2(); int S3(); int S4(); int S5(); int S6(); int S7(); int S8(); int S9(); int S10(); int S11();
        [PreserveSig] int GetProcessId(out uint pid); }
    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume { int S1(); int S2(); int S3(); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute); }

    // Mute state of every render session of the wanted processes.
    public static bool[] Mutes(int[] pids) {
        var found = new List<bool>();
        var devices = (IDevices)new Enumerator();
        IDeviceList list; if (devices.EnumAudioEndpoints(0, 1, out list) != 0) return found.ToArray();
        uint deviceCount; list.GetCount(out deviceCount);
        var iid = typeof(IManager).GUID;
        for (uint d = 0; d < deviceCount; d++) {
            IDevice device; object manager; ISessions sessions; int count;
            if (list.Item(d, out device) != 0 || device.Activate(ref iid, 23, IntPtr.Zero, out manager) != 0) continue;
            if (((IManager)manager).GetSessionEnumerator(out sessions) != 0 || sessions.GetCount(out count) != 0) continue;
            for (int i = 0; i < count; i++) {
                object session; uint pid; bool muted;
                if (sessions.GetSession(i, out session) != 0 || ((IControl)session).GetProcessId(out pid) != 0) continue;
                if (Array.IndexOf(pids, (int)pid) >= 0 && ((IVolume)session).GetMute(out muted) == 0) found.Add(muted);
            }
        }
        return found.ToArray();
    }
}
'@
}
function Get-PlayniteSound {
    $pids = [int[]]@(Get-Process 'Playnite.FullscreenApp', 'Playnite.DesktopApp' -ErrorAction SilentlyContinue | ForEach-Object Id)
    $mutes = @(if ($pids) { [ShAudio]::Mutes($pids) })
    if (-not $mutes.Count) { return 'no sound session' }
    if ($mutes -contains $false) { return 'audible' }
    return 'muted'
}
