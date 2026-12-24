using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Overlay;

/// <summary>"Mark problem" asked from the overlay (T3, ADR 0037). It runs in the background: the
/// menu keeps answering. The picture shows the overlay itself, which is on screen; the log and the
/// game are what matter from here.</summary>
public sealed partial class OverlaySession
{
    private bool _marking;

    private bool MarkProblemOn => new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.MarkProblemKey);

    private async Task MarkProblemAsync()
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
