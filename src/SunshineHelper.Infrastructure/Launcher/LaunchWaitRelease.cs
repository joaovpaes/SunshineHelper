using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Infrastructure.Launcher;

/// <summary>
/// <see cref="ILaunchWaitRelease"/> over two named events of this Windows session (addenda 12 and 13 of
/// docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md). The gate creates them and the app sets one. They carry no
/// data, and the gate still checks that no Playnite is open. Also compiled into SunshineHelper.LaunchWait by link.
/// </summary>
public sealed class LaunchWaitRelease : ILaunchWaitRelease, IDisposable
{
    public const string DefaultName = @"Local\SunshineHelper.LaunchWait.Release";

    /// <summary>"Leave last" is an event of its own, so an app talking to an older gate finds out that it is not there.</summary>
    public const string LeaveLastSuffix = ".LeaveLast";

    private readonly EventWaitHandle[] _notices;

    private LaunchWaitRelease(EventWaitHandle release, EventWaitHandle leaveLast) => _notices = [release, leaveLast];

    /// <summary>The gate's side. Null when Windows refuses: the gate then waits as it always did.</summary>
    public static LaunchWaitRelease? TryCreate(string name = DefaultName)
    {
        try
        {
            return new LaunchWaitRelease(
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
}
