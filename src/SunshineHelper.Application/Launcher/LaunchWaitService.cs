using System.Globalization;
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
    /// <summary>Whether desktop Playnite runs in this Windows session.</summary>
    bool DesktopOpen();

    /// <summary>Deletes the marker where Playnite keeps it, if it is there.</summary>
    SafeStartClearResult Clear();
}

/// <summary>What the app told the gate after it closed Playnite to end the session.</summary>
public enum LaunchWaitNotice
{
    None,

    /// <summary>Leave now (addendum 12 of ADR 0062).</summary>
    Release,

    /// <summary>Say which programs still hold the stream and leave after the last of them (addendum 13).</summary>
    LeaveLast,
}

/// <summary>What the gate and the app tell each other once Playnite closed: by the app, to end the session, or by itself
/// (addenda 12 and 13 of docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md).</summary>
public interface ILaunchWaitRelease
{
    /// <summary>Tells the app that Playnite closed by itself and something opened in the stream still holds it. False when no app is
    /// listening.</summary>
    bool TellClosed();

    /// <summary>Waits up to <paramref name="timeout"/>; answers as soon as the app gave a notice.</summary>
    Task<LaunchWaitNotice> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken);
}

/// <summary>The programs Sunshine counts as part of the stream: it opened the gate inside a group, everything born from the gate is in it,
/// and only a program inside can list it (addendum 13).</summary>
public interface IStreamGroupReport
{
    /// <summary>The ids of the others in the group; null when Windows does not say.</summary>
    IReadOnlyList<int>? Others();

    /// <summary>Leaves the list for the app. False when it could not be written.</summary>
    bool Write(IReadOnlyList<int> ids);

    /// <summary>Takes the list away.</summary>
    void Clear();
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
    ILaunchWaitRelease? release = null,
    IStreamGroupReport? group = null)
{
    private const string Area = "launchWait";

    /// <summary>How long Playnite has to quit after <c>--shutdown</c>; it is never killed.</summary>
    public static TimeSpan ShutdownTimeout { get; } = TimeSpan.FromSeconds(15);

    /// <summary>How long the gate looks for desktop Playnite after the fullscreen one closed: switching modes may
    /// leave a moment with neither running (addendum 11).</summary>
    public static TimeSpan ModeSwitchGrace { get; } = TimeSpan.FromSeconds(3);

    /// <summary>How long the gate stays for the programs that hold the stream: more than the app takes to close them, so it is only
    /// reached when the app is gone.</summary>
    public static TimeSpan LeaveLastTimeout { get; } = TimeSpan.FromSeconds(120);

    /// <summary>How long the app has to say whether it takes care of what is left, when Playnite closed by itself. The stream is held
    /// by those programs anyway.</summary>
    public static TimeSpan AppAnswerTimeout { get; } = TimeSpan.FromSeconds(5);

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
        LaunchWaitNotice notice = LaunchWaitNotice.None;
        while (true)
        {
            bool running = target.IsRunning();

            // The notice only saves the waiting to be sure: with any Playnite open it counts for nothing.
            if (notice != LaunchWaitNotice.None && !running && restart?.DesktopOpen() != true)
            {
                string left = notice == LaunchWaitNotice.LeaveLast && release is not null && group is not null
                    ? await LeaveLastAsync(release, group, cancellationToken).ConfigureAwait(false)
                    : string.Empty;
                End(DiagnosticLevel.Info, "closed by the app" + left);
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

                    string held = release is not null && group is not null
                        ? await LeaveToTheAppAsync(release, group, cancellationToken).ConfigureAwait(false)
                        : string.Empty;
                    End(DiagnosticLevel.Info, "closed" + held);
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
                notice = await release.WaitAsync(LaunchWaitRule.ReadingInterval, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Playnite closed by itself, by its own menu for example. When something else holds the stream, the app may want to close
    /// it, as after "End session"; one that does not answer changes nothing. Returns what to add to the last line.</summary>
    private async Task<string> LeaveToTheAppAsync(ILaunchWaitRelease notices, IStreamGroupReport report, CancellationToken cancellationToken)
    {
        if (report.Others() is not { Count: > 0 } others)
        {
            return string.Empty;
        }

        return notices.TellClosed()
            && await notices.WaitAsync(AppAnswerTimeout, cancellationToken).ConfigureAwait(false) == LaunchWaitNotice.LeaveLast
                ? await LeaveLastAsync(notices, report, cancellationToken).ConfigureAwait(false)
                : StillOpen(others.Count);
    }

    private static string StillOpen(int programs) => string.Create(CultureInfo.InvariantCulture, $"; programs still open: {programs}");

    /// <summary>Tells the app who still holds the stream and waits for them to go; the app does the closing. Returns what to add to
    /// the last line.</summary>
    private async Task<string> LeaveLastAsync(ILaunchWaitRelease notices, IStreamGroupReport report, CancellationToken cancellationToken)
    {
        long asked = time.GetTimestamp();
        IReadOnlyList<int> told = [];
        try
        {
            while (true)
            {
                if (report.Others() is not { } others)
                {
                    return "; Windows did not say who is left";
                }

                if (others.Count == 0)
                {
                    return told.Count == 0 ? string.Empty : "; nobody is left";
                }

                if (!others.SequenceEqual(told))
                {
                    if (!report.Write(others))
                    {
                        return "; the list of who is left could not be written";
                    }

                    told = others;
                }

                if (time.GetElapsedTime(asked) >= LeaveLastTimeout
                    || await notices.WaitAsync(_shutdownReading, cancellationToken).ConfigureAwait(false) == LaunchWaitNotice.Release)
                {
                    return StillOpen(others.Count);
                }
            }
        }
        finally
        {
            report.Clear();
        }
    }

    /// <summary>Returns whether a Playnite is still open afterwards.</summary>
    private async Task<bool> TryRestartAsync(IPlayniteRestartProbe probe, bool fullscreenOpen, CancellationToken cancellationToken)
    {
        PlayniteRestartDecision decision = PlayniteRestartRule.Decide(fullscreenOpen, probe.DesktopOpen(), probe.GameRunning());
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

        PlayniteModeSwitchDecision decision = PlayniteModeSwitchRule.Decide(desktopAtStart, desktopOpen: true, probe.GameRunning());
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
        if (marker.DesktopOpen())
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
