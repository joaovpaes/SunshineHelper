# Tells which programs show on the PC's main screen while the tablet test runs (tablet_e2e.ps1, block "cortina", E23): run
# hidden, stops when -StopFile appears (or after -MaxSeconds). About 60 looks per second; it writes a line to -OutFile
# when something changed, and at least once a second:
#   time;longest pause between looks since the last line (ms);program=share of the screen (%),program=share...
# Only what a person would see counts: a window behind another one, minimized, hidden by Windows or left out of the
# capture (the test's own box) does not. Windows' own program is told apart: explorer(desktop), explorer(taskbar)... The
# app's are SunshineHelper (curtain, overlay, notices) and backdrop (the black behind everything). "~program" is a drawing
# that the mouse goes through, such as another tool's counter: told, but not a window. "?" is a look that failed.
# With no -OutFile it only loads the types (test_tablet_results.py). It only reads; it changes nothing on the PC.
param([string]$OutFile, [string]$StopFile, [int]$MaxSeconds = 900)

if (-not ('ShFront' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

public sealed class ShWindow {
    public string Name;
    public int Left, Top, Right, Bottom;
    public bool Covers;   // false: what is behind it shows through (fading, or transparent around its drawing)
}

public static class ShFront {
    [StructLayout(LayoutKind.Sequential)] public struct Box { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct Screen { public int Size; public Box All, Work; public uint Flags; }
    delegate bool EnumProc(IntPtr window, IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc proc, IntPtr data);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr window, int index);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out Box box);
    [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(IntPtr window, out uint key, out byte alpha, out uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowDisplayAffinity(IntPtr window, out uint affinity);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr window, StringBuilder name, int max);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(long point, uint flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfoW(IntPtr monitor, ref Screen info);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out Box value, int size);

    const int Topmost = 0x8, ClickThrough = 0x20, Layered = 0x80000, NoActivate = 0x08000000;
    static readonly Dictionary<uint, string> programs = new Dictionary<uint, string>();

    // Front to back: each window shows what the ones in front of it left. Shares under 0.2% are left out.
    public static string Describe(IList<ShWindow> pile, int width, int height) {
        var free = new List<Box> { new Box { L = 0, T = 0, R = width, B = height } };
        var seen = new SortedDictionary<string, long>(StringComparer.Ordinal);
        foreach (var window in pile) {
            var left = new List<Box>();
            long area = 0;
            foreach (var f in free) {
                int l = Math.Max(f.L, window.Left), t = Math.Max(f.T, window.Top), r = Math.Min(f.R, window.Right), b = Math.Min(f.B, window.Bottom);
                if (l >= r || t >= b) { left.Add(f); continue; }
                area += (long)(r - l) * (b - t);
                if (!window.Covers) { left.Add(f); continue; }
                if (t > f.T) left.Add(new Box { L = f.L, T = f.T, R = f.R, B = t });
                if (b < f.B) left.Add(new Box { L = f.L, T = b, R = f.R, B = f.B });
                if (l > f.L) left.Add(new Box { L = f.L, T = t, R = l, B = b });
                if (r < f.R) left.Add(new Box { L = r, T = t, R = f.R, B = b });
            }
            free = left;
            if (area > 0) { long before; seen.TryGetValue(window.Name, out before); seen[window.Name] = before + area; }
            if (free.Count == 0) break;
        }
        var parts = new List<string>();
        foreach (var entry in seen) {
            double share = Math.Min(100.0, 100.0 * entry.Value / ((long)width * height));
            if (share >= 0.2) parts.Add(entry.Key + "=" + Math.Round(share, 1).ToString(CultureInfo.InvariantCulture));
        }
        return string.Join(",", parts.ToArray());
    }

    static string Program(uint pid) {
        string name;
        if (programs.TryGetValue(pid, out name)) return name;
        try { using (var process = Process.GetProcessById((int)pid)) name = process.ProcessName; }
        catch (ArgumentException) { return "gone"; }          // it ended between the two calls: not kept
        catch (InvalidOperationException) { return "gone"; }
        return programs[pid] = name.Replace(';', ' ').Replace(',', ' ').Replace('=', ' ');
    }

    static ShWindow Read(IntPtr handle) {
        int cloaked; uint affinity, pid;
        if (!IsWindowVisible(handle) || IsIconic(handle)) return null;
        if (DwmGetWindowAttribute(handle, 14, out cloaked, 4) == 0 && cloaked != 0) return null;
        if (GetWindowDisplayAffinity(handle, out affinity) && affinity == 0x11) return null;   // left out of the capture
        Box box;
        if (DwmGetWindowAttribute(handle, 9, out box, 16) != 0 && !GetWindowRect(handle, out box)) return null;   // with no invisible border
        if (box.L >= box.R || box.T >= box.B) return null;

        GetWindowThreadProcessId(handle, out pid);
        string program = Program(pid), name = program;
        int style = GetWindowLongW(handle, -20);
        bool ours = program == "SunshineHelper", covers = true;
        if ((style & Layered) != 0) {
            uint key, flags; byte alpha;
            if (GetLayeredWindowAttributes(handle, out key, out alpha, out flags)) {
                if ((flags & 2) != 0 && alpha == 0) return null;
                covers = (flags & 1) == 0 && ((flags & 2) == 0 || alpha >= 250);
            } else {
                // Its drawing has its own transparency, which cannot be read from here. Playnite's fills its window.
                covers = program.StartsWith("Playnite", StringComparison.Ordinal);
                if (!ours && (style & ClickThrough) != 0) name = "~" + program;
            }
        }
        if (ours && (style & Topmost) == 0) name = (style & NoActivate) != 0 ? "backdrop" : "SunshineHelper(window)";
        if (program == "explorer") {
            var text = new StringBuilder(128);
            GetClassNameW(handle, text, text.Capacity);
            string cls = text.ToString();
            name = cls == "Progman" || cls == "WorkerW" ? "explorer(desktop)"
                : cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" ? "explorer(taskbar)" : "explorer(" + cls + ")";
        }
        return new ShWindow { Name = name, Left = box.L, Top = box.T, Right = box.R, Bottom = box.B, Covers = covers };
    }

    public static string Look() {
        var info = new Screen { Size = Marshal.SizeOf(typeof(Screen)) };
        if (!GetMonitorInfoW(MonitorFromPoint(0, 1), ref info)) return "?=100";   // the main screen
        var pile = new List<ShWindow>();
        EnumWindows((handle, data) => { var window = Read(handle); if (window != null) pile.Add(window); return true; }, IntPtr.Zero);
        return Describe(pile, info.All.R, info.All.B);
    }

    public static void Watch(string outFile, string stopFile, int maxSeconds) {
        SetThreadDpiAwarenessContext(new IntPtr(-4));   // real pixels, whatever the scale of the screen
        using (var writer = new StreamWriter(outFile, false)) {
            writer.AutoFlush = true;
            var clock = Stopwatch.StartNew();
            long before = 0, wrote = -1000, longest = 0;
            string last = null;
            while (clock.Elapsed.TotalSeconds < maxSeconds && !File.Exists(stopFile)) {
                long ms = clock.ElapsedMilliseconds;
                longest = Math.Max(longest, ms - before);
                before = ms;
                string at = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture), now = Look();
                if (now != last || ms - wrote >= 1000) {
                    writer.WriteLine(at + ";" + longest + ";" + now);
                    last = now; wrote = ms; longest = 0;
                }
                Thread.Sleep(5);
            }
        }
    }
}
'@
}
if ($OutFile) { [ShFront]::Watch($OutFile, $StopFile, $MaxSeconds) }
