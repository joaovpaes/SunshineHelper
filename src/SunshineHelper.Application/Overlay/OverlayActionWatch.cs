using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// Starts what a press asked for and sees how it ends (D-OVERLAY-PRESO-NO-ERRO). The buttons are left out while an action
/// runs, so one that stops halfway would leave them out for good: not even B would close the overlay, with the game paused
/// behind it. When that happens the buttons are given back and the note says the action did not work. What the action
/// does, and when, does not change. Everything here runs on the overlay's thread.
/// </summary>
internal sealed class OverlayActionWatch(IOverlayServices host, OverlayHostLog log, OverlayPresenter screen)
{
    private int _last;

    /// <param name="action">The action; it begins at once.</param>
    /// <param name="what">What it does, in a few words, for the log.</param>
    /// <param name="failed">The key of the text that says it did not work; its <c>{0}</c>, when there is one, is the cause.</param>
    public void Start(Func<Task> action, string what, string failed) => RunAsync(action, what, failed).Observe(log, "overlay", what);

    private async Task RunAsync(Func<Task> action, string what, string failed)
    {
        int mine = ++_last;
        Task running = action();

        // It logs a failure and never throws. The action is waited for only once, here: of two waits on the same task, .NET
        // sends one to another thread.
        await SafeFire.ObserveAsync(running, log, "overlay", what);

        // An action may give the buttons back and only then stop. By then they may be held by a later one, of this opening
        // or of the next: only the last one started gives them back here. Free buttons do not say that nothing is held: one
        // of an earlier opening may have given them back when it ended. The menu may still wait for this one, B included.
        if (running.IsCompletedSuccessfully || mine != _last || !(screen.Busy || screen.Model.IsWaiting))
        {
            return;
        }

        screen.Busy = false;
        screen.Model.RequestStopped();
        string cause = running.Exception?.InnerException is { } error ? FailureCause.Key(error) : FailureCause.Unknown;
        screen.Say(OverlayNoteKind.Warn, failed, screen.Text(cause));
        host.Log(DiagnosticLevel.Warning, "overlay", DiagnosticEvents.OverlayActionStopped, what + " stopped halfway; the buttons work again");
        screen.Render();
    }
}
