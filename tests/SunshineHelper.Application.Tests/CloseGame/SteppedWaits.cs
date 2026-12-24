using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>
/// The waits for a program to leave, on a clock the test moves (CE1). A round and the wait that follows the game run side by
/// side: <see cref="Advance"/> stops at the end of each wait, in order, and runs what comes after it before the next one. No
/// real time passes and nothing runs on another thread.
/// </summary>
internal sealed class SteppedWaits(FakeGameEnvironment env, FakeTimeProvider time)
{
    private readonly List<Waiter> _waiters = [];

    /// <summary>Runs at the end of each wait, before whoever waited goes on: what the game does by itself.</summary>
    public Action? OnStep { get; set; }

    public Task<bool> WaitAsync(ProcessIdentity process, TimeSpan limit, CancellationToken cancellationToken)
    {
        if (!env.Running.Contains(process) || limit <= TimeSpan.Zero)
        {
            return Task.FromResult(!env.Running.Contains(process));
        }

        var waiter = new Waiter(process, time.Now + limit, new TaskCompletionSource<bool>());
        _waiters.Add(waiter);
        cancellationToken.Register(() =>
        {
            _waiters.Remove(waiter);
            waiter.Done.TrySetCanceled(cancellationToken);
        });
        return waiter.Done.Task;
    }

    public void Advance(double seconds)
    {
        // With a context of its own, the test runner would send what comes after each wait to another thread.
        SynchronizationContext? before = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        try
        {
            DateTimeOffset end = time.Now.AddSeconds(seconds);
            ReleaseGone();
            while (_waiters.Where(one => one.Due <= end).MinBy(one => one.Due) is { } next)
            {
                time.Now = next.Due;
                OnStep?.Invoke();
                ReleaseGone();
                if (_waiters.Remove(next))
                {
                    next.Done.TrySetResult(!env.Running.Contains(next.Process));
                }

                ReleaseGone();
            }

            time.Now = end;
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(before);
        }
    }

    private void ReleaseGone()
    {
        while (_waiters.Find(one => !env.Running.Contains(one.Process)) is { } gone)
        {
            _waiters.Remove(gone);
            gone.Done.TrySetResult(true);
        }
    }

    private sealed record Waiter(ProcessIdentity Process, DateTimeOffset Due, TaskCompletionSource<bool> Done);
}
