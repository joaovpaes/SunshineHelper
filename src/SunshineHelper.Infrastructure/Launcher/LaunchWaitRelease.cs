using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Infrastructure.Launcher;

/// <summary>
/// <see cref="ILaunchWaitRelease"/> over named events of this Windows session (addenda 12 and 13 of
/// docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md). The gate creates two and the app sets one of them; a third goes the other
/// way. They carry no data, and who hears one still checks by itself. Also compiled into SunshineHelper.LaunchWait by link.
/// </summary>
public sealed class LaunchWaitRelease : ILaunchWaitRelease, IDisposable
{
    public const string DefaultName = @"Local\SunshineHelper.LaunchWait.Release";

    /// <summary>"Leave last" is an event of its own, so an app talking to an older gate finds out that it is not there.</summary>
    public const string LeaveLastSuffix = ".LeaveLast";

    /// <summary>The one the app creates and the gate sets: Playnite closed by itself.</summary>
    public const string ClosedSuffix = ".PlayniteClosed";

    private readonly string _name;
    private readonly EventWaitHandle[] _notices;

    private LaunchWaitRelease(string name, EventWaitHandle release, EventWaitHandle leaveLast)
    {
        _name = name;
        _notices = [release, leaveLast];
    }

    /// <summary>The gate's side. Null when Windows refuses: the gate then waits as it always did.</summary>
    public static LaunchWaitRelease? TryCreate(string name = DefaultName)
    {
        try
        {
            return new LaunchWaitRelease(
                name,
                new EventWaitHandle(false, EventResetMode.AutoReset, name),
                new EventWaitHandle(false, EventResetMode.AutoReset, name + LeaveLastSuffix));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            return null;
        }
    }

    /// <summary>The app's side. False when no gate is listening.</summary>
    public static bool Signal(string name = DefaultName)
    {
        try
        {
            if (!EventWaitHandle.TryOpenExisting(name, out EventWaitHandle? notice))
            {
                return false;
            }

            using (notice)
            {
                return notice.Set();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>The app's side of <see cref="LaunchWaitNotice.LeaveLast"/>. False when no gate that knows it is listening.</summary>
    public static bool SignalLeaveLast(string name = DefaultName) => Signal(name + LeaveLastSuffix);

    public bool TellClosed() => Signal(_name + ClosedSuffix);

    /// <summary>The app's side of <see cref="TellClosed"/>: calls <paramref name="closed"/>, on a thread of the pool, each time a gate says
    /// it, until it is disposed. Null when Windows refuses: the gate then leaves as it always did.</summary>
    public static IDisposable? ListenForClosed(Action closed, string name = DefaultName)
    {
        ArgumentNullException.ThrowIfNull(closed);

        try
        {
            return new Listener(new EventWaitHandle(false, EventResetMode.AutoReset, name + ClosedSuffix), closed);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            return null;
        }
    }

    public Task<LaunchWaitNotice> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        Task.Run(
            () => WaitHandle.WaitAny(_notices, timeout) switch
            {
                0 => LaunchWaitNotice.Release,
                1 => LaunchWaitNotice.LeaveLast,
                _ => LaunchWaitNotice.None,
            },
            cancellationToken);

    public void Dispose() => Array.ForEach(_notices, notice => notice.Dispose());

    private sealed class Listener : IDisposable
    {
        private readonly EventWaitHandle _notice;
        private readonly RegisteredWaitHandle _wait;

        public Listener(EventWaitHandle notice, Action heard)
        {
            _notice = notice;
            _wait = ThreadPool.RegisterWaitForSingleObject(notice, (_, _) => heard(), null, Timeout.Infinite, executeOnlyOnce: false);
        }

        public void Dispose()
        {
            _wait.Unregister(null);
            _notice.Dispose();
        }
    }
}
