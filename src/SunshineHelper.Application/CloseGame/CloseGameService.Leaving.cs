using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.CloseGame;

/// <summary>What happens to the game after the round, when it is stuck without a window (CE1, <see cref="LeavingGameWait"/>).</summary>
public sealed partial class CloseGameService
{
    /// <summary>The game whose exit is being followed; the last one, when there were more.</summary>
    private volatile Following? _following;

    /// <summary>A game that did not close in its round was ended later for being stuck, or could not be: its process name and
    /// <see cref="CloseGameResult.Forced"/> or <see cref="CloseGameResult.ForceFailed"/>. Only while a stream is on.</summary>
    public event Action<string, CloseGameResult>? StuckSettled;

    /// <summary>The last game that outlived its round (completed when none); for the tests to wait for how it went.</summary>
    public Task Settling { get; private set; } = Task.CompletedTask;

    /// <summary>Follows the game from the request on, for longer than the round lasts and even without a stream. Asked again, the
    /// new wait takes the place of the one before and goes on from its count.</summary>
    private void Follow(Target target, DateTimeOffset askedAt)
    {
        if (_following is { } before && before.Target.Process == target.Process)
        {
            before.Stop.Cancel();
        }

        _following = null;
        if (_leaving is { On: true } leaving)
        {
            var stop = new CancellationTokenSource();
            _following = new Following(target, leaving.RunAsync(target.Process, target.Elevated, askedAt, LeavingGameRule.RequestHolds, stop.Token), stop);
            _following.Result.Observe(_log, Area, "follow the game that is leaving");
        }
    }

    /// <summary>Whether <paramref name="target"/>, which is gone, went because the app ended it for being stuck.</summary>
    private async Task<bool> WasStuckAsync(Target target) =>
        _following is { } following && following.Target == target && await following.Result.ConfigureAwait(false) == LeavingGameResult.Ended;

    /// <summary>The round is over and the game is still there: says how it went when it was stuck.</summary>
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

    private sealed record Following(Target Target, Task<LeavingGameResult> Result, CancellationTokenSource Stop);
}
