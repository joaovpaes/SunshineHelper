using System.Threading;
using System.Threading.Tasks;
using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.App.Services;

/// <summary>The diagnostic package asked from the overlay (ADR 0038). It is made in the
/// background: the menu keeps answering and may be closed meanwhile.</summary>
internal sealed partial class OverlayHost
{
    private async Task CreatePackageAsync()
    {
        _note = Text("Overlay.Package.Working");
        _noteKind = OverlayNoteKind.Info;
        if (_makingPackage)
        {
            return;
        }

        _makingPackage = true;
        try
        {
            // Event logs and the other programs' files take a while: off the overlay's thread.
            var package = await Task.Run(() => DiagnosticPackageCreator.CreateAsync(null, "overlay", CancellationToken.None));
            _host.Log(DiagnosticLevel.Info, "diagnostics", string.Create(System.Globalization.CultureInfo.InvariantCulture, $"package made from the overlay; {package.Hidden.Total} items hidden"));
            PackageCreated?.Invoke(package);
            _note = Text("Overlay.Package.Saved");
            _noteKind = OverlayNoteKind.Ok;
        }
        catch (Exception ex)
        {
            // Nobody awaits this task: an exception here would be lost.
            _host.Log(DiagnosticLevel.Warning, "diagnostics", "package from the overlay failed: " + ex.GetType().Name);
            _note = Fill("Overlay.Package.Failed", ex.Message);
            _noteKind = OverlayNoteKind.Warn;
        }
        finally
        {
            _makingPackage = false;
        }

        if (_window is not null)
        {
            Render();
        }
    }
}
