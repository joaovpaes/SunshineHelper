using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The Mouse row of the "Settings and features" tab (I41b, docs/adr/0066-ocultar-o-mouse-na-transmissao.md), behind the
/// switch <c>transitions.hideCursor</c>: A shows or hides the pointer for this session. Only while a stream session is
/// on, because the session's snapshot (<see cref="Transitions.HideCursorModule"/>) reloads the person's pointers at the
/// end whatever the row did (P2). Reading the state costs nothing: it is what this app did, not a question to Windows.
/// </summary>
public sealed partial class OverlaySession
{
    private bool HideCursorOn => new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.HideCursorKey);

    private void RefreshCursor(SessionStatus status) =>
        _screen.Model.ShowCursor(HideCursorOn && status.Kind == SessionStatusKind.Active ? _host.CursorHidden : null);

    private async Task ToggleMouseAsync()
    {
        if (_screen.Model.CursorHidden is not { } before)
        {
            return;
        }

        _screen.Busy = true;
        _screen.Render();

        bool? after = await _host.SetCursorHiddenAsync(!before);
        bool changed = after == !before;
        _screen.Busy = false;
        _screen.Model.ShowCursor(after);
        _screen.Say(changed ? OverlayNoteKind.Ok : OverlayNoteKind.Warn, !changed ? "Overlay.Mouse.Failed" : after == true ? "Overlay.Mouse.Hidden" : "Overlay.Mouse.Shown");
        _host.Log(
            changed ? DiagnosticLevel.Info : DiagnosticLevel.Warning,
            "overlay",
            changed ? DiagnosticEvents.CursorChanged : DiagnosticEvents.CursorNotRestored,
            changed ? "cursor: " + (after == true ? "hidden" : "shown") + " from the overlay" : "cursor: Windows did not take the change from the overlay");
        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }
}
