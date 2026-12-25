using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.Transitions;

/// <summary>Carrying out what <see cref="CurtainRule"/> asked for: the new state, the windows, the question and the
/// drawing.</summary>
public sealed partial class CurtainService
{
    private void Open(CurtainKind kind)
    {
        if (On)
        {
            Do(CurtainRule.Open(_state, kind, _time.GetUtcNow(), Timings), "a new transition");
        }
    }

    /// <summary>The new state and everything the rule asked for with it. The order matters.</summary>
    private void Do(CurtainStep step, string why, bool leavesToAnswer = false)
    {
        CurtainState before = _state;
        LiveStoreFacts? askedAbout = _question.Store;
        _state = step.State;
        _live.ScreenChanged(LiveScreens.Curtain, IsActive);
        CurtainActions actions = step.Actions;
        _actions.LendCursor(before.Phase, _state.Phase, leavesToAnswer);

        if (actions.HasFlag(CurtainActions.NoticeTimeout))
        {
            _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.CurtainTimedOut, "gave up waiting (" + before.Kind + "); in front: " + _foreground.Name);
            _surface.NoticeTimeout();
        }

        if (actions.HasFlag(CurtainActions.FocusPlaynite))
        {
            bool asked = _actions.FocusPlaynite();

            // One line per transition: the first request, when the game left, was not enough.
            if (asked && before.PlayniteAskedAt is { } last && last == before.GameLeftAt)
            {
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainPlayniteAsked, "asked Playnite to the front again; in front: " + _foreground.Name);
            }
        }

        if (actions.HasFlag(CurtainActions.MinimizeFront))
        {
            _actions.MinimizeFront(_state.Kind, newVisit: before.LauncherSince != _state.LauncherSince);
        }

        // Before any drawing: View() carries the question.
        if (actions.HasFlag(CurtainActions.ShowAttention))
        {
            if (_state.AboutGame is { } about)
            {
                _question.Ask(store: null, _time.GetUtcNow() + AnswerGrace);
                string what = about switch
                {
                    GameQuestion.Stuck => "the game is stuck without a window",
                    GameQuestion.HoldsStream => "a program keeps the stream open",
                    _ => "the game is still open",
                };
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainGameAsked, what + ": asking whether to end it");
            }
            else if (_state.Phase != CurtainPhase.Attention)
            {
                _question.Ask(store: null, _time.GetUtcNow() + AnswerGrace);
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainExit, "shows the way out (" + _state.Kind + ")");
            }
            else
            {
                // The one in front or, with none there, the last one hidden (QuietAsk).
                _question.Ask(_live.Current.Store, _state.Exit ? _time.GetUtcNow() + AnswerGrace : _time.GetUtcNow());
                _log.Write(
                    DiagnosticLevel.Info,
                    Area,
                    DiagnosticEvents.CurtainLauncher,
                    "asking about " + _question.Store?.Launcher + (_state.QuietAsk ? " (hidden, no game yet)" : string.Empty));
            }
        }
        else if (actions.HasFlag(CurtainActions.HideAttention) || _state.Phase != CurtainPhase.Attention)
        {
            _question.Over();
        }

        if (actions.HasFlag(CurtainActions.Show))
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainShown, "shown (" + _state.Kind + ")");
            _surface.Show(View());
        }
        else if (actions.HasFlag(CurtainActions.UpdateContent))
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainShown, "now " + _state.Kind);
            _surface.Update(View());
        }
        else if (actions.HasFlag(CurtainActions.ShowAttention)
            || (actions.HasFlag(CurtainActions.HideAttention) && !actions.HasFlag(CurtainActions.Hide) && !actions.HasFlag(CurtainActions.Retract)))
        {
            _surface.Update(View());
        }

        if (before.Phase == CurtainPhase.Retracted && _state.Phase != CurtainPhase.Retracted)
        {
            _surface.HideRetracted();
        }

        if (actions.HasFlag(CurtainActions.Retract))
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainLauncher, "pulled back to show the launcher (A)");
            _surface.Hide();
            _surface.ShowRetracted();
        }

        // After the curtain is gone, so the store can take the focus.
        if (actions.HasFlag(CurtainActions.RestoreLauncher) && askedAbout is { } hidden)
        {
            _actions.RestoreStoreAsync(hidden, stillWanted: () => _state.Phase == CurtainPhase.Retracted).Observe(_log, Area, "bring the launcher to the front");
        }

        if (actions.HasFlag(CurtainActions.Hide))
        {
            _log.Write(
                DiagnosticLevel.Info,
                Area,
                DiagnosticEvents.CurtainLeft,
                actions.HasFlag(CurtainActions.NoticeTimeout) ? "left after the limit" : "left: " + why);
            _surface.Hide();
        }

        // After the curtain is gone, like the store.
        if (actions.HasFlag(CurtainActions.ShowGame) && before.AboutGame == GameQuestion.HoldsStream)
        {
            if (_live.Current.Ending?.HeldBy is { } holder)
            {
                _actions.ShowKept(holder.Process);
            }
        }
        else if (actions.HasFlag(CurtainActions.ShowGame) && _live.Current.Game.CloseRequest is { } request)
        {
            _actions.ShowKept(request.Process);
            if (_foreground.Last is { } seen && seen.Process == request.Process)
            {
                // It goes on, and can still leave after answering what it asks: the request is over.
                _watches.WatchGame(request.Process, seen.Window);
            }
        }
    }

    /// <summary>The person takes the way out. A start counts as cancelled, although Playnite goes on waiting for the game: its SDK has
    /// no way to stop that.</summary>
    private void TakeExit()
    {
        bool see = CurtainRule.ExitOf(_state.Kind) == CurtainExit.SeeScreen;
        string choice = see ? "the person asked to see the screen" : "the person goes back to Playnite";
        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainExit, choice + " (B)");
        if (_state.Kind == CurtainKind.Launch)
        {
            LogLauncherReport();
            _live.StartCancelled();
        }

        Do(CurtainRule.TakeExit(_state, _time.GetUtcNow(), Timings), choice, leavesToAnswer: see);
    }

    /// <summary>B is the way that changes nothing, so it wins when both come together.</summary>
    private void AnswerAboutGame(GamepadButtons pressed)
    {
        bool leave = pressed.HasFlag(GamepadButtons.B);
        if ((!leave && !pressed.HasFlag(GamepadButtons.A)) || _live.Current.Game.CloseRequest is not { Question: not null } request)
        {
            return;
        }

        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainGameAsked, leave ? "the person leaves the game open (B)" : "the person ends the game (A)");
        GameAnswered?.Invoke(request.Process, leave ? GameAnswer.Leave : GameAnswer.End);
        Do(CurtainRule.AnswerAboutGame(_state, end: !leave, _time.GetUtcNow(), Timings), "the person leaves the game open");
    }

    /// <summary>Like the question about the game. Seeing the screen lends the mouse: the program may ask something the controller does
    /// not reach.</summary>
    private void AnswerAboutHolder(GamepadButtons pressed)
    {
        bool see = pressed.HasFlag(GamepadButtons.B);
        if ((!see && !pressed.HasFlag(GamepadButtons.A)) || _live.Current.Ending?.HeldBy?.Question is null)
        {
            return;
        }

        string choice = see ? "the person asked to see the screen" : "the person ends what keeps the stream open";
        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainGameAsked, choice + (see ? " (B)" : " (A)"));
        HolderAnswered?.Invoke(see ? GameAnswer.Leave : GameAnswer.End);
        Do(CurtainRule.AnswerAboutGame(_state, end: !see, _time.GetUtcNow(), Timings), choice, leavesToAnswer: see);
    }

    private CurtainView View() => _picture.View(_state.Kind, _question.Store?.Launcher, _state.AboutGame, _state.Exit ? CurtainRule.ExitOf(_state.Kind) : null);
}
