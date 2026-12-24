using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// "Back to Playnite" on the home screen (E19c-1, addendum of 2026-12-11 to
/// docs/adr/0021-tela-janelas-do-overlay.md).
/// Playnite, frozen with the game while the overlay is open (Q3b, ADR 0030), runs again and is
/// brought to the front the same way A on the Windows screen brings a window: the game stays frozen
/// until it is back in front, 10 minutes pass or the stream ends.
/// </summary>
public sealed partial class OverlaySession
{
    private async Task BackToPlayniteAsync()
    {
        _screen.Busy = true;

        // The A that chose it is still down, and Playnite reads the controller too.
        await _input.WaitForReleaseAsync();

        try
        {
            _ = await _host.Pause.ResumeLauncherAsync("Playnite is brought to the front", CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "pause", "could not resume the launcher: " + ex.Message);
        }

        if (_screen.Window is null)
        {
            // Closed meanwhile (the stream ended).
            _screen.Busy = false;
            return;
        }

        if (FindLauncherWindow() is not { } playnite)
        {
            _screen.Busy = false;
            _screen.Say(OverlayNoteKind.Warn, "Overlay.BackToPlaynite.NotFound");
            _host.Log(DiagnosticLevel.Warning, "overlay", "back to Playnite: no window of the launcher (Playnite) is open; the overlay stays open");
            _screen.Render();
            return;
        }

        await BringWindowToFrontAsync(playnite);
    }

    /// <summary>The first window of a program named in the launcher settings, the one in front first.</summary>
    private DesktopWindow? FindLauncherWindow()
    {
        IReadOnlyList<string> names = _host.Settings.Current.Launcher.ProcessNames;
        foreach (DesktopWindow window in ListWindows())
        {
            if (window.Process is { } process && names.Contains(process.Name, StringComparer.OrdinalIgnoreCase))
            {
                return window;
            }
        }

        return null;
    }
}
