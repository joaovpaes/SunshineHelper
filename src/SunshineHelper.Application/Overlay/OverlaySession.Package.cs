using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Application.Overlay;

/// <summary>The diagnostic package asked from the overlay (ADR 0038). It is made in the
/// background: the menu keeps answering and may be closed meanwhile.</summary>
public sealed partial class OverlaySession
{
    private async Task CreatePackageAsync()
    {
        _screen.Say(OverlayNoteKind.Info, "Overlay.Package.Working");
        if (_makingPackage)
        {
            return;
        }

        _makingPackage = true;
        try
        {
            // Event logs and the other programs' files take a while: off the overlay's thread.
            var package = await _desktop.CreatePackageAsync();
            _host.Log(DiagnosticLevel.Info, "diagnostics", string.Create(System.Globalization.CultureInfo.InvariantCulture, $"package made from the overlay; {package.Hidden.Total} items hidden"));
            PackageCreated?.Invoke(package);
            _screen.Say(OverlayNoteKind.Ok, "Overlay.Package.Saved");
        }
        catch (Exception ex)
        {
            // Nobody awaits this task: an exception here would be lost.
            _host.Log(DiagnosticLevel.Warning, "diagnostics", "package from the overlay failed: " + ex.GetType().Name + ": " + ex.Message);
            _screen.Say(OverlayNoteKind.Warn, "Overlay.Package.Failed", _screen.Text(FailureCause.Key(ex)));
        }
        finally
        {
            _makingPackage = false;
        }

        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }
}
