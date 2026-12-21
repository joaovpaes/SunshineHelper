using System.Runtime.InteropServices;
using SunshineHelper.Application.Transitions;

namespace SunshineHelper.Infrastructure.Transitions;

/// <summary>The mouse pointers through the documented user32 calls (I41, docs/adr/0066-ocultar-o-mouse-na-transmissao.md):
/// <c>SetSystemCursor</c> swaps each system pointer for a see-through one, and <c>SystemParametersInfo(SPI_SETCURSORS)</c>
/// has Windows reload the person's pointers from their profile, as Settings › Mouse pointer does. Nothing is written to
/// disk, no administrator is needed, and the next login loads the person's pointers anyway.</summary>
/// <remarks>Hand-written imports, as in <see cref="WindowsTaskbar"/>: four plain calls, x64 only (P14).</remarks>
public sealed partial class WindowsSystemCursor : ISystemCursor
{
    private const uint SpiSetCursors = 0x0057;
    private const int Size = 32;

    /// <summary>The OCR_* ids of every pointer Windows shows (winuser.h): normal, text, busy, cross, up arrow, the four
    /// resize arrows, move, unavailable, link, working in background, help, location and person.</summary>
    private static readonly uint[] _pointerIds =
        [32512, 32513, 32514, 32515, 32516, 32642, 32643, 32644, 32645, 32646, 32648, 32649, 32650, 32651, 32671, 32672];

    public bool Hide()
    {
        // A pointer that shows nothing: the AND mask keeps the screen, the XOR mask changes nothing.
        byte[] andMask = new byte[Size * Size / 8];
        Array.Fill(andMask, (byte)0xFF);
        byte[] xorMask = new byte[Size * Size / 8];

        foreach (uint id in _pointerIds)
        {
            // SetSystemCursor takes the handle over, so each pointer needs a cursor of its own.
            nint blank = CreateCursor(0, 0, 0, Size, Size, andMask, xorMask);
            if (blank == 0)
            {
                _ = Restore();
                return false;
            }

            if (!SetSystemCursor(blank, id))
            {
                _ = DestroyCursor(blank);
                _ = Restore(); // Never leave some pointers hidden and others not.
                return false;
            }
        }

        return true;
    }

    public bool Restore() => SystemParametersInfo(SpiSetCursors, 0, 0, 0);

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial nint CreateCursor(nint instance, int hotX, int hotY, int width, int height, byte[] andPlane, byte[] xorPlane);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetSystemCursor(nint cursor, uint id);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyCursor(nint cursor);

    [LibraryImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SystemParametersInfo(uint action, uint param, nint data, uint winIni);
}
