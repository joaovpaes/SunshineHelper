using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.Transitions;

/// <summary>
/// What the curtain does outside its own window (ROADMAP REF10): brings Playnite to the front, minimizes a known store, brings
/// it back when the person asks, shows the game that did not close, and lends the mouse pointer. It never closes anything.
/// </summary>
internal sealed class CurtainWindowActions
{
    private readonly ICurtainWindows _windows;
    private readonly IProcessController _processes;
    private readonly CurtainForeground _foreground;
    private readonly LiveSessionOwner _live;
    private readonly SessionCursor? _cursor;
    private readonly IDiagnosticLog _log;

    /// <summary>The last request for the front. One that Windows refuses takes longer than the time between two readings, so
    /// the next waits for it: never two at once.</summary>
    private Task _focusing = Task.CompletedTask;

    /// <param name="windows">The windows of other programs.</param>
    /// <param name="processes">Finds Playnite.</param>
    /// <param name="foreground">The window to minimize, and Playnite's names.</param>
    /// <param name="live">Which store it is, and where it was left.</param>
    /// <param name="cursor">The pointer the session hid; null when nobody hides it.</param>
    /// <param name="log">Where each action leaves its line.</param>
    public CurtainWindowActions(
        ICurtainWindows windows,
        IProcessController processes,
        CurtainForeground foreground,
        LiveSessionOwner live,
        SessionCursor? cursor,
        IDiagnosticLog log)
    {
        _windows = windows;
        _processes = processes;
        _foreground = foreground;
        _live = live;
        _cursor = cursor;
        _log = log;
    }

    /// <returns>False when the last request is still running, or there is no Playnite to ask.</returns>
    public bool FocusPlaynite()
    {
        if (!_focusing.IsCompleted || _processes.FindByNames(_foreground.PlayniteNames()) is not [var playnite, ..])
        {
            return false;
        }

        _focusing = _windows.FocusAsync(playnite);
        _focusing.Observe(_log, CurtainService.Area, "bring Playnite to the front");
        return true;
    }

    public void MinimizeFront(CurtainKind kind, bool newVisit)
    {
        if (_foreground.Last is not { } front)
        {
            return;
        }

        bool done = _windows.Minimize(front.Window);

        // Windows hands the focus to whatever is next, not to Playnite (seen on the tablet, E23d).
        if (CurtainRule.TargetOf(kind) == CurtainTarget.Playnite && !CurtainRule.EndsSession(kind))
        {
            _ = FocusPlaynite();
        }

        // One line per visit: the window is asked again at every reading while it stays.
        if (newVisit)
        {
            LogStore((done ? "minimized " : "could not minimize ") + _live.Current.Store?.Launcher);
        }
    }

    /// <summary>What the person did not end, which may be minimized or behind another window: the game (CE1), or a program that keeps
    /// the stream open (CE3).</summary>
    public void ShowKept(ProcessIdentity process)
    {
        if (_foreground.Last?.Process != process)
        {
            _windows.FocusAsync(process).Observe(_log, CurtainService.Area, "bring what the person kept to the front");
        }
    }

    /// <summary>The curtain is on its way out meanwhile, and Windows may take 0.3 s (REF4).</summary>
    /// <param name="hidden">The store the person asked to see.</param>
    /// <param name="stillWanted">Still what they asked to see: the stream may have ended, or another curtain come, before
    /// Windows answered.</param>
    public async Task RestoreStoreAsync(LiveStoreFacts hidden, Func<bool> stillWanted)
    {
        bool restored = await _windows.RestoreAsync(hidden.Window);
        if (restored && stillWanted())
        {
            _live.StoreInFront(hidden.Launcher, hidden.Window);
        }

        LogStore((restored ? "restored " : "could not restore ") + hidden.Launcher);
    }

    /// <summary>The controller does not reach a store's window or a question of Windows: the pointer the session hid shows
    /// while the person answers (D-LAUNCHER-SEM-MOUSE). It hides again when the store is left; after a question, which has
    /// no known end, at the next curtain.</summary>
    /// <param name="before">The phase that ends.</param>
    /// <param name="now">The one that begins.</param>
    /// <param name="leavesToAnswer">The curtain leaves because a window asks something, or the person wants to see what is
    /// there.</param>
    public void LendCursor(CurtainPhase before, CurtainPhase now, bool leavesToAnswer)
    {
        bool answering = now == CurtainPhase.Retracted || (now == CurtainPhase.Hidden && leavesToAnswer);
        if (answering && (before != CurtainPhase.Retracted || now != CurtainPhase.Retracted))
        {
            if (_cursor?.Lend() == true)
            {
                _log.Write(DiagnosticLevel.Info, "cursor", DiagnosticEvents.CursorChanged, "cursor: shown while a window waits for the person");
            }
        }
        else if (!answering && now != before && _cursor?.TakeBack() == true)
        {
            _log.Write(DiagnosticLevel.Info, "cursor", DiagnosticEvents.CursorChanged, "cursor: hidden again");
        }
    }

    private void LogStore(string message) =>
        _log.Write(DiagnosticLevel.Info, CurtainService.Area, DiagnosticEvents.CurtainLauncher, message);
}
