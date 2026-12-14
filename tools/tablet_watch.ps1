# Watches the PC's screen while the tablet test presses buttons (tablet_e2e.ps1): run hidden, stops when -StopFile
# appears (or after -MaxSeconds). About every 20 ms it writes one line to -OutFile:
#   milliseconds;accent;hash;panel;line;console
#   accent   pixels of the accent green in the top right corner (the close-game bar, the waiting card's ring)
#   hash     of that corner's pixels (tells whether something there moves or blinks)
#   panel    pixels of the overlay's panel colour in a line low on the left (how far the panel has slid in)
#   line     hash of that line (a new one at each step of a slide or a fade)
#   console  the programs that showed a console window that was not there at the start ("flashing terminal")
# It only reads; it changes nothing on the PC.
param([Parameter(Mandatory)][string]$OutFile, [Parameter(Mandatory)][string]$StopFile, [int]$MaxSeconds = 120)

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

public static class ShWatch {
    public delegate bool EnumProc(IntPtr window, IntPtr data);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc proc, IntPtr data);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr window, StringBuilder name, int max);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);

    public static Dictionary<IntPtr, uint> Consoles() {
        var found = new Dictionary<IntPtr, uint>();
        EnumWindows((window, data) => {
            if (!IsWindowVisible(window)) return true;
            var name = new StringBuilder(64);
            GetClassNameW(window, name, 64);
            var cls = name.ToString();
            if (cls == "ConsoleWindowClass" || cls == "CASCADIA_HOSTING_WINDOW_CLASS" || cls == "PseudoConsoleWindow") {
                uint pid; GetWindowThreadProcessId(window, out pid); found[window] = pid;
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    static int[] Grab(Graphics graphics, Bitmap bitmap, int x, int y) {
        graphics.CopyFromScreen(x, y, 0, 0, bitmap.Size);
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var pixels = new int[bitmap.Width * bitmap.Height];
        Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
        bitmap.UnlockBits(data);
        return pixels;
    }

    static bool Near(int argb, int r, int g, int b, int off) {
        return Math.Abs(((argb >> 16) & 255) - r) <= off && Math.Abs(((argb >> 8) & 255) - g) <= off && Math.Abs((argb & 255) - b) <= off;
    }

    // The top right corner where the cards show, and one line at 85% of the height over the overlay's side.
    public static string Sample(int width, int height) {
        double scale = height / 1080.0;
        int cornerW = (int)(400 * scale), cornerH = (int)(160 * scale);
        using (var corner = new Bitmap(cornerW, cornerH, PixelFormat.Format32bppArgb))
        using (var line = new Bitmap((int)(width * 0.38), 1, PixelFormat.Format32bppArgb))
        using (var gCorner = Graphics.FromImage(corner))
        using (var gLine = Graphics.FromImage(line)) {
            var top = Grab(gCorner, corner, width - cornerW, 0);
            var low = Grab(gLine, line, 0, (int)(height * 0.85));
            int accent = 0; long hash = 1469598103934665603L;
            foreach (var p in top) { if (Near(p, 16, 124, 16, 10)) accent++; hash = unchecked((hash ^ p) * 1099511628211L); }
            int panel = 0;
            long lineHash = 1469598103934665603L;
            foreach (var p in low) lineHash = unchecked((lineHash ^ p) * 1099511628211L);
            foreach (var p in low) if (Near(p, 0x1F, 0x1F, 0x22, 3) || Near(p, 0x16, 0x16, 0x18, 3)) panel++;
            return accent + ";" + hash.ToString("x") + ";" + panel + ";" + lineHash.ToString("x");
        }
    }
}
'@
[ShWatch]::SetProcessDPIAware() | Out-Null
$width = [ShWatch]::GetSystemMetrics(0); $height = [ShWatch]::GetSystemMetrics(1)
$before = [ShWatch]::Consoles()
$clock = [System.Diagnostics.Stopwatch]::StartNew()
$writer = New-Object System.IO.StreamWriter($OutFile, $false)
try {
    while (-not (Test-Path -LiteralPath $StopFile) -and $clock.Elapsed.TotalSeconds -lt $MaxSeconds) {
        $names = ''
        foreach ($entry in [ShWatch]::Consoles().GetEnumerator()) {
            if (-not $before.ContainsKey($entry.Key)) { $names += "$((Get-Process -Id $entry.Value -ErrorAction SilentlyContinue).Name)#$($entry.Value) " }
        }
        $sample = try { [ShWatch]::Sample($width, $height) } catch { '-1;;-1;' }
        $writer.WriteLine("$($clock.ElapsedMilliseconds);$sample;$($names.Trim())")
        $writer.Flush()
        Start-Sleep -Milliseconds 5
    }
} finally { $writer.Dispose() }
