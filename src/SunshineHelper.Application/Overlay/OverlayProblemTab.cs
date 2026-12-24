using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The Problem tab (ROADMAP REF2g): the diagnostic package and "Mark problem". Both run in the background: the menu
/// keeps answering and may be closed meanwhile. They moved out of <see cref="OverlaySession"/> without changing what
/// they do; the order of the calls and the log lines are the same.
/// </summary>
internal sealed class OverlayProblemTab
{
    private readonly IOverlayServices _host;
    private readonly IOverlayDesktop _desktop;
    private readonly OverlayPresenter _screen;
    private readonly Action<CreatedPackage> _created;
    private bool _makingPackage;
    private bool _marking;

    /// <param name="host">The app's services.</param>
    /// <param name="desktop">Makes the package.</param>
    /// <param name="screen">What the overlay shows.</param>
    /// <param name="created">Told of each package made here.</param>
    public OverlayProblemTab(IOverlayServices host, IOverlayDesktop desktop, OverlayPresenter screen, Action<CreatedPackage> created)
    {
        _host = host;
        _desktop = desktop;
        _screen = screen;
        _created = created;
    }

    public bool MarkProblemOn => new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.MarkProblemKey);

    /// <summary>The diagnostic package asked from the overlay (ADR 0038).</summary>
    public async Task CreatePackageAsync()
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
            _created(package);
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

    /// <summary>"Mark problem" asked from the overlay (T3, ADR 0037). The picture shows the overlay itself, which is on
    /// screen; the log and the game are what matter from here.</summary>
    public async Task MarkProblemAsync()
    {
        if (_marking)
        {
            return;
        }

        _marking = true;
        _screen.Say(OverlayNoteKind.Info, "Overlay.MarkProblem.Working");
        try
        {
            var mark = await Task.Run(() => _host.MarkProblem(ProblemOrigin.Overlay));
            _screen.Say(mark.Saved ? OverlayNoteKind.Ok : OverlayNoteKind.Warn, mark.Saved ? "Overlay.MarkProblem.Saved" : "Overlay.MarkProblem.Failed");
        }
        catch (Exception ex)
        {
            // Nobody awaits this task: an exception here would be lost.
            _host.Log(DiagnosticLevel.Warning, "problem", "mark from the overlay failed: " + ex.GetType().Name);
            _screen.Say(OverlayNoteKind.Warn, "Overlay.MarkProblem.Failed");
        }
        finally
        {
            _marking = false;
        }

        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }
}
