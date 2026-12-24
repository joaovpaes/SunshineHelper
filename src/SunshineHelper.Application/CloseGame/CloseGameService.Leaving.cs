using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.CloseGame;

/// <summary>What happens to the game after the round (CE1, <see cref="LeavingGameWait"/>): one stuck without a window is ended, and
/// one that keeps its window is ended when the person says so.</summary>
public sealed partial class CloseGameService
{
    /// <summary>The game whose exit is being followed; the last one, when there were more.</summary>
    private volatile Following? _following;

    /// <summary>A game that did not close in its round was ended later, for being stuck or because the person said so on the
    /// curtain, or could not be: its process name and how it went. Only while a stream is on.</summary>
    public event Action<string, CloseGameResult>? StuckSettled;

    /// <summary>The last game that outlived its round (completed when none); for the tests to wait for how it went.</summary>
    public Task Settling { get; private set; } = Task.CompletedTask;

    /// <summary>Follows the game from the request on, for longer than the round lasts and even without a stream. Asked again, the
    /// new wait takes the place of the one before and goes on from its count.</summary>
    private void Follow(Target target, DateTimeOffset askedAt, CloseGameSettings closeGame)
    {
        if (_leaving is { On: true } leaving)
        {
            // The round comes first, and with "end without confirming" there is nothing left to ask after it.
            var round = TimeSpan.FromMilliseconds(closeGame.PoliteTimeoutMs);
            TimeSpan? askAfter = closeGame.ForceWithoutConfirm ? null : round > LeavingGameRule.AskAfter ? round : LeavingGameRule.AskAfter;
            Follow(target, stop => leaving.RunAsync(target.Process, target.Elevated, askedAt, LeavingGameRule.RequestHolds, askAfter, stop));
        }
        else
        {
            Follow(target, wait: null);
        }
    }

    /// <summary>One wait at a time for the same game, and none when <paramref name="wait"/> is null.</summary>
    private void Follow(Target target, Func<CancellationToken, Task<LeavingGameResult>>? wait)
    {
        if (_following is { } before && before.Target.Process == target.Process)
        {
            before.Stop.Cancel();
        }

        _following = null;
        if (wait is not null)
        {
            var stop = new CancellationTokenSource();
            _following = new Following(target, wait(stop.Token), stop);
            _following.Result.Observe(_log, Area, "follow the game that is leaving");
        }
    }

    /// <summary>The window of the game went without a request: the person left by its own menu. Follows it like a game that was
    /// asked to close, with one difference: stuck, it is only ended when they say so on the curtain.</summary>
    public async Task FollowLeftAsync(ProcessIdentity process, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(process);
        if (_leaving is not { On: true } leaving || leaving.RunsAsAdministrator(process))
        {
            return;
        }

        SessionStatus session = await _session.ReadAsync(cancellationToken).ConfigureAwait(false);
        if (session.Kind != SessionStatusKind.Active || session.Since is not { } streamStartedAt
            || CloseGameProtection.Check(process, streamStartedAt, _settings.Current) != CloseGameProtectionReason.None
            || _live.Current.Game.CloseRequest?.Process == process)
        {
            // Not ours to end, or somebody asked it to close meanwhile and already follows it.
            return;
        }

        DateTimeOffset goneAt = _time.GetUtcNow();
        _live.CloseRequested(process, goneAt);
        Follow(new Target(process, Elevated: false), stop => leaving.RunUnaskedAsync(process, goneAt, stop));
        SettleLater();
    }

    /// <summary>Whether <paramref name="target"/>, which is gone, went because the app ended it for being stuck.</summary>
    private async Task<bool> WasStuckAsync(Target target) =>
        _following is { } following && following.Target == target && await following.Result.ConfigureAwait(false) == LeavingGameResult.Ended;

    /// <summary>The round is over and the game is still there: says how it went when it was stuck, and does what the person
    /// chooses.</summary>
    private void SettleLater()
    {
        if (_following is { } following)
        {
            Settling = SafeFire.ObserveAsync(SettleAsync(following), _log, Area, "tell how the game that was leaving went");
        }
    }

    private async Task SettleAsync(Following following)
    {
        LeavingGameResult left = await following.Result.ConfigureAwait(false);
        if (left is LeavingGameResult.EndChosen or LeavingGameResult.Kept)
        {
            _confirmation.Answered(following.Target.Process);
        }

        if (left == LeavingGameResult.EndChosen)
        {
            await EndChosenAsync(following.Target).ConfigureAwait(false);
        }

        if (left is not (LeavingGameResult.Ended or LeavingGameResult.NotEnded))
        {
            return;
        }

        CloseGameResult result = left == LeavingGameResult.Ended ? CloseGameResult.Forced : CloseGameResult.ForceFailed;
        LiveSession known = _live.Current;
        if (known.Stream is null)
        {
            return;
        }

        // The person may be in another game by now: only the one they are waiting for brings Playnite back.
        if (known.Game.CloseRequest?.Process == following.Target.Process)
        {
            if (result == CloseGameResult.Forced)
            {
                StartCooldown();
                ReturnToLauncher(_settings.Current);
            }

            Closed?.Invoke(result);
        }

        StuckSettled?.Invoke(following.Target.Process.Name, result);
    }

    /// <summary>The person chose to end it: the same as a second hold, on the same process.</summary>
    private async Task EndChosenAsync(Target target)
    {
        // A second hold in the same instant does the same, and says how it went.
        if (_live.Current.Stream is null || Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
        {
            return;
        }

        CloseGameOutcome outcome;
        try
        {
            if (await WaitForExitAsync(target, TimeSpan.Zero, CancellationToken.None).ConfigureAwait(false))
            {
                return;
            }

            outcome = await AnnounceAsync(target, () => ForceAsync(target, _settings.Current, CancellationToken.None)).ConfigureAwait(false);
        }
        finally
        {
            Volatile.Write(ref _busy, 0);
        }

        StuckSettled?.Invoke(target.Process.Name, outcome.Result);
    }

    private sealed record Following(Target Target, Task<LeavingGameResult> Result, CancellationTokenSource Stop);
}
