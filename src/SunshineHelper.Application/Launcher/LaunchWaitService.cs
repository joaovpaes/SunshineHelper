using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Launcher;

namespace SunshineHelper.Application.Launcher;

/// <summary>The program the launch-wait gate opens and watches.</summary>
public interface ILaunchWaitTarget
{
    /// <summary>File name only, for the log (never the full path, which holds the user's name).</summary>
    string Name { get; }

    /// <summary>Whether any copy of it runs in this Windows session, whoever started it.</summary>
    bool IsRunning();

    /// <summary>Starts it. Returns null on success, or why it could not be started.</summary>
    string? Start();
}

/// <summary>What the gate needs to know, and do, to reopen a Playnite that was already open
/// (addendum 8 of docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md).</summary>
public interface IPlayniteRestartProbe
{
    /// <summary>The switch <c>launcher.restartOpenPlaynite</c>. A missing or unreadable file is off.</summary>
    bool SwitchOn();

    /// <summary>The switch <c>launcher.restartDesktopPlaynite</c> (addendum 10). A missing or unreadable file is off.</summary>
    bool DesktopSwitchOn();

    /// <summary>Whether desktop Playnite runs in this Windows session.</summary>
    bool DesktopOpen();

    /// <summary>Whether the game recorded by the Playnite extension still runs.</summary>
    bool GameRunning();

    /// <summary>Records that desktop Playnite is about to be closed, so the app opens it again at the end of
    /// the stream (addendum 10). Null on success, or an exception's type name only (the message would carry the
    /// path, which holds the user's name).</summary>
    string? MarkDesktopClosed();

    /// <summary>Asks Playnite to quit by its own <c>--shutdown</c> option. Null on success, or why not.</summary>
    string? RequestShutdown();
}

/// <summary>What became of Playnite's safe-start marker: how many copies were removed, or why not
/// (an exception's type name only: its message would carry the path, which holds the user's name).</summary>
public readonly record struct SafeStartClearResult(int Removed, string? Failure);

/// <summary>Playnite's safe-start marker (<c>safestart.flag</c>), which Playnite leaves behind when an
/// opening is cut short and then turns into a question only a mouse can answer
/// (addendum 9 of docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md).</summary>
public interface IPlayniteSafeStart
{
    /// <summary>The switch <c>launcher.clearPlayniteSafeStart</c>. A missing or unreadable file is off.</summary>
    bool SwitchOn();

    /// <summary>Whether desktop Playnite runs in this Windows session.</summary>
    bool DesktopOpen();

    /// <summary>Deletes the marker where Playnite keeps it, if it is there.</summary>
    SafeStartClearResult Clear();
}

/// <summary>The app's notice that it closed Playnite to end the session
/// (addendum 12 of docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md).</summary>
public interface ILaunchWaitRelease
{
    /// <summary>Waits up to <paramref name="timeout"/>; true as soon as the app gave the notice.</summary>
    Task<bool> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken);
}

/// <summary>
/// The launch-wait gate (docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md): Sunshine runs
/// it as the app's command, so the stream lasts exactly as long as the program does, even when a
/// copy was already open and the new one only handed over to it.
/// </summary>
public sealed class LaunchWaitService(
    ILaunchWaitTarget target,
    IDiagnosticLog log,
    TimeProvider time,
    Func<TimeSpan, CancellationToken, Task> delay,
    IPlayniteRestartProbe? restart = null,
    IPlayniteSafeStart? safeStart = null,
    ILaunchWaitRelease? release = null)
{
    private const string Area = "launchWait";

    /// <summary>How long Playnite has to quit after <c>--shutdown</c>; it is never killed.</summary>
    public static TimeSpan ShutdownTimeout { get; } = TimeSpan.FromSeconds(15);

    /// <summary>How long the gate looks for desktop Playnite after the fullscreen one closed: switching modes may
    /// leave a moment with neither running (addendum 11).</summary>
    public static TimeSpan ModeSwitchGrace { get; } = TimeSpan.FromSeconds(3);

    private static readonly TimeSpan _shutdownReading = TimeSpan.FromMilliseconds(250);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        bool openBefore = target.IsRunning();
        if (restart is not null && (openBefore || restart.DesktopOpen()))
        {
            bool stillOpen = await TryRestartAsync(restart, openBefore, cancellationToken).ConfigureAwait(false);
            openBefore &= stillOpen;
        }

        if (safeStart is not null && !openBefore)
        {
            ClearSafeStart(safeStart);
        }

        bool desktopAtStart = restart?.DesktopOpen() ?? false;
        if (target.Start() is { } failure)
        {
            End(DiagnosticLevel.Error, $"failed to start ({failure})");
            return;
        }

        log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.LaunchStarted, $"started '{target.Name}'; an instance was already open: {(openBefore ? "yes" : "no")}");

        long started = time.GetTimestamp();
        LaunchWaitState state = LaunchWaitState.Initial;
        bool released = false;
        while (true)
        {
            bool running = target.IsRunning();

            // The notice only saves the waiting to be sure: with any Playnite open it counts for nothing.
            if (released && !running && restart?.DesktopOpen() != true)
            {
                End(DiagnosticLevel.Info, "closed by the app");
                return;
            }

            LaunchWaitStep step = LaunchWaitRule.Next(state, running, time.GetElapsedTime(started));
            switch (step.Decision)
            {
                case LaunchWaitDecision.Closed:
                    if (restart is not null)
                    {
                        await CloseWindowModeAsync(restart, desktopAtStart, cancellationToken).ConfigureAwait(false);
                    }

                    End(DiagnosticLevel.Info, "closed");
                    return;
                case LaunchWaitDecision.NeverAppeared:
                    End(DiagnosticLevel.Warning, "never appeared");
                    return;
            }

            state = step.State;
            if (release is null)
            {
                await delay(LaunchWaitRule.ReadingInterval, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                released = await release.WaitAsync(LaunchWaitRule.ReadingInterval, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Returns whether a Playnite is still open afterwards.</summary>
    private async Task<bool> TryRestartAsync(IPlayniteRestartProbe probe, bool fullscreenOpen, CancellationToken cancellationToken)
    {
        PlayniteRestartDecision decision = PlayniteRestartRule.Decide(
            probe.SwitchOn(), probe.DesktopSwitchOn(), fullscreenOpen, probe.DesktopOpen(), probe.GameRunning());
        if (decision != PlayniteRestartDecision.Restart)
        {
            log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.LaunchNotReopening, $"not reopening '{target.Name}': {decision}");
            return true;
        }

        if (probe.DesktopOpen() && probe.MarkDesktopClosed() is { } unrecorded)
        {
            log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.LaunchDesktopNotRecorded, $"not reopening '{target.Name}': could not record desktop Playnite ({unrecorded})");
            return true;
        }

        if (probe.RequestShutdown() is { } failure)
        {
            log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.LaunchShutdownFailed, $"not reopening '{target.Name}': shutdown request failed ({failure})");
            return true;
        }

        long asked = time.GetTimestamp();
        while (true)
        {
            TimeSpan elapsed = time.GetElapsedTime(asked);
            // Desktop Playnite too: a copy still open would take over the one the gate starts.
            if (!target.IsRunning() && !probe.DesktopOpen())
            {
                log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.LaunchReopening, $"reopening '{target.Name}': it closed in {(int)elapsed.TotalMilliseconds} ms");
                return false;
            }

            if (elapsed >= ShutdownTimeout)
            {
                log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.LaunchNotClosed, $"not reopening '{target.Name}': it did not close within {(int)ShutdownTimeout.TotalSeconds} s");
                return true;
            }

            await delay(_shutdownReading, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>The person switched to window mode: Playnite opened it as a child of the fullscreen one, so Sunshine
    /// would keep the stream going (addendum 11). Asks it to quit, never kills it, and records nothing: when window
    /// mode was open before the stream, the mark of addendum 10 already brings it back at the end.</summary>
    private async Task CloseWindowModeAsync(IPlayniteRestartProbe probe, bool desktopAtStart, CancellationToken cancellationToken)
    {
        long closed = time.GetTimestamp();
        while (!probe.DesktopOpen())
        {
            if (time.GetElapsedTime(closed) >= ModeSwitchGrace)
            {
                return;
            }

            await delay(_shutdownReading, cancellationToken).ConfigureAwait(false);
        }

        PlayniteModeSwitchDecision decision = PlayniteModeSwitchRule.Decide(
            probe.DesktopSwitchOn(), desktopAtStart, desktopOpen: true, probe.GameRunning());
        if (decision != PlayniteModeSwitchDecision.ShutDownDesktop)
        {
            log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.LaunchModeSwitch, $"leaving desktop Playnite open after '{target.Name}' closed: {decision}");
            return;
        }

        string tookOver = $"desktop Playnite took over from '{target.Name}'";
        if (probe.RequestShutdown() is { } failure)
        {
            log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.LaunchModeSwitch, $"{tookOver}; shutdown request failed ({failure})");
            return;
        }

        long asked = time.GetTimestamp();
        while (true)
        {
            TimeSpan elapsed = time.GetElapsedTime(asked);
            if (!probe.DesktopOpen() && !target.IsRunning())
            {
                log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.LaunchModeSwitch, $"{tookOver}; it closed in {(int)elapsed.TotalMilliseconds} ms");
                return;
            }

            if (elapsed >= ShutdownTimeout)
            {
                log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.LaunchModeSwitch, $"{tookOver}; it did not close within {(int)ShutdownTimeout.TotalSeconds} s");
                return;
            }

            await delay(_shutdownReading, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Only with no Playnite running: then the marker can only be left over from an opening
    /// that was cut short, never the one of a Playnite still starting.</summary>
    private void ClearSafeStart(IPlayniteSafeStart marker)
    {
        if (!marker.SwitchOn() || marker.DesktopOpen())
        {
            return;
        }

        SafeStartClearResult result = marker.Clear();
        if (result.Failure is { } failure)
        {
            log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.LaunchSafeStartNotCleared, $"could not remove Playnite's safe-start marker ({failure})");
        }
        else if (result.Removed > 0)
        {
            log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.LaunchSafeStartCleared, $"removed Playnite's safe-start marker before opening '{target.Name}'");
        }
    }

    private void End(DiagnosticLevel level, string reason) => log.Write(level, Area, DiagnosticEvents.LaunchEnding, $"ending ('{target.Name}'): {reason}");
}
