using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Infrastructure.Launcher;

/// <summary>
/// <see cref="ILaunchWaitRelease"/> over a named event of this Windows session (addendum 12 of
/// docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md). The gate creates it and the app sets it. It carries no
/// data, and the gate still checks that no Playnite is open. Also compiled into SunshineHelper.LaunchWait by link.
/// </summary>
public sealed class LaunchWaitRelease : ILaunchWaitRelease, IDisposable
{
    public const string DefaultName = @"Local\SunshineHelper.LaunchWait.Release";

    private readonly EventWaitHandle _notice;

    private LaunchWaitRelease(EventWaitHandle notice) => _notice = notice;

    /// <summary>The gate's side. Null when Windows refuses: the gate then waits as it always did.</summary>
    public static LaunchWaitRelease? TryCreate(string name = DefaultName)
    {
        try
        {
            return new LaunchWaitRelease(new EventWaitHandle(false, EventResetMode.AutoReset, name));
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

    public Task<bool> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        Task.Run(() => _notice.WaitOne(timeout), cancellationToken);

    public void Dispose() => _notice.Dispose();
}
