using System.Globalization;
using System.Threading;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.CloseGame;

/// <summary>What asking the game to close after "Quit" in Moonlight did.</summary>
public enum QuitCloseResult
{
    /// <summary>The game closed (or was already gone).</summary>
    Closed,

    /// <summary>The game is still open: it was only asked, never ended.</summary>
    StillOpen,
}

/// <summary>
/// Asks the game Playnite opened during the stream to close when the stream ends with "Quit" in
/// Moonlight, because Sunshine only ends the programs of its own app (Playnite) and a game started by
/// another launcher (Steam) stays open (addendum 9 of docs/adr/0016-fechar-jogo-pelo-controle.md,
/// ROADMAP M35). Behind <see cref="FeatureCatalog.CloseGameOnQuitKey"/>, off by default.
/// </summary>
/// <remarks>
/// <para><b>Who.</b> <see cref="Choose"/> runs before the session is put back, while the launcher may
/// still be open: the game Playnite points at (<see cref="PauseTargetResolver"/>, the same path as the
/// pause), with every protection of the close-game combo, <em>including</em> "started during the
/// stream" (the pause skips that one; closing is worse).</para>
/// <para><b>How.</b> <see cref="StartClosing"/> asks it like clicking its X and waits up to
/// <see cref="CloseGameSettings.PoliteTimeoutMs"/>, off the channel's thread, so the end of the stream
/// never waits for the game. It never ends the game, even with
/// <see cref="CloseGameSettings.ForceWithoutConfirm"/> on: nobody is in front of the screen to confirm.</para>
/// </remarks>
public sealed class QuitGameCloser
{
    private const string Area = "closeGame";

    private readonly PauseTargetResolver _resolver;
    private readonly IGameWindowController _windows;
    private readonly IProcessController _processes;
    private readonly IElevatedGameCloser _elevated;
    private readonly IFeatureFlags _flags;
    private readonly ICurrentSettingsProvider _settings;
    private readonly IDiagnosticLog _log;

    public QuitGameCloser(
        PauseTargetResolver resolver,
        IGameWindowController windows,
        IProcessController processes,
        IElevatedGameCloser elevated,
        IFeatureFlags flags,
        ICurrentSettingsProvider settings,
        IDiagnosticLog? log = null)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(processes);
        ArgumentNullException.ThrowIfNull(elevated);
        ArgumentNullException.ThrowIfNull(flags);
        ArgumentNullException.ThrowIfNull(settings);

        _resolver = resolver;
        _windows = windows;
        _processes = processes;
        _elevated = elevated;
        _flags = flags;
        _settings = settings;
        _log = log ?? NullDiagnosticLog.Instance;
    }

    /// <summary>True when the switch is on.</summary>
    public bool Enabled => _flags.IsEnabled(FeatureCatalog.CloseGameOnQuitKey);

    /// <summary>The last close started by <see cref="StartClosing"/> (completed when none); for tests
    /// and for the log to be complete before the app exits.</summary>
    public Task<QuitCloseResult?> Running { get; private set; } = Task.FromResult<QuitCloseResult?>(null);

    /// <summary>The game to ask to close, or null (the reason goes to the log).</summary>
    /// <param name="streamStartedAt">When the stream began (<c>streamStartedAt ?? capturedAt</c>).</param>
    public GameCandidate? Choose(DateTimeOffset streamStartedAt)
    {
        AppSettings settings = _settings.Current;
        PauseTargetResult? found = _resolver.Resolve(settings);
        if (found is null)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitSkipped, "quit: Playnite reports no game with a window; nothing to close");
            return null;
        }

        if (found.Game is not { } game)
        {
            string why = found.Refused?.Result == PauseResult.AmbiguousTarget
                ? "more than one program could be the game, and the app does not guess"
                : "the game is protected (" + (found.Refused?.Detail ?? "protected") + ")";
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitSkipped, "quit: " + why + "; nothing was closed");
            return null;
        }

        CloseGameProtectionReason reason = CloseGameProtection.Check(game.Process, streamStartedAt, settings);
        if (reason != CloseGameProtectionReason.None)
        {
            string why = reason == CloseGameProtectionReason.StartedBeforeSession
                ? "it was open before the stream began"
                : "it is protected";
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitSkipped, "quit: '" + game.Process.Name + "' stays open (" + why + ")");
            return null;
        }

        if (!game.Elevated && game.Window == 0)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitSkipped, "quit: '" + game.Process.Name + "' has no window to ask; nothing was closed");
            return null;
        }

        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitAsked, "quit: will ask '" + game.Process.Name + "' to close (source " + found.Source + ")");
        return game;
    }

    /// <summary>Starts asking <paramref name="game"/> to close, off the caller's thread; a failure only
    /// goes to the log (<see cref="SafeFire"/>).</summary>
    public void StartClosing(GameCandidate game, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(game);

        Running = Task.Run<QuitCloseResult?>(async () => await CloseAsync(game, cancellationToken).ConfigureAwait(false), CancellationToken.None);
        Running.Observe(_log, Area, "asking the game to close after quit");
    }

    /// <summary>Asks <paramref name="game"/> to close and waits for it; never ends it.</summary>
    public async Task<QuitCloseResult> CloseAsync(GameCandidate game, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(game);

        ProcessIdentity process = game.Process;
        TimeSpan timeout = TimeSpan.FromMilliseconds(_settings.Current.Controller.CloseGame.PoliteTimeoutMs);
        bool elevated = game.Elevated;
        if (!elevated)
        {
            WindowCloseResult request = _windows.RequestCloseWindow(process, game.Window);
            if (request == WindowCloseResult.Gone)
            {
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitClosed, "quit: '" + process.Name + "' was already gone");
                return QuitCloseResult.Closed;
            }

            elevated = request == WindowCloseResult.Denied;
        }

        if (elevated && !await AskThroughTaskAsync(process, cancellationToken).ConfigureAwait(false))
        {
            return StillOpen(process);
        }

        string timeoutText = ((int)timeout.TotalMilliseconds).ToString(CultureInfo.InvariantCulture);
        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitAsked, "quit: asked '" + process.Name + "' to close; waiting up to " + timeoutText + " ms");
        bool exited = elevated
            ? await _elevated.WaitForExitAsync(process, timeout, cancellationToken).ConfigureAwait(false)
            : await _processes.WaitForExitAsync(process, timeout, cancellationToken).ConfigureAwait(false);
        if (!exited)
        {
            return StillOpen(process);
        }

        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitClosed, "quit: '" + process.Name + "' closed");
        return QuitCloseResult.Closed;
    }

    /// <summary>A game that runs as administrator is asked through the scheduled task (ADR 0017);
    /// false when the task did not ask it (the reason goes to the log). Never opens a UAC prompt.</summary>
    private async Task<bool> AskThroughTaskAsync(ProcessIdentity process, CancellationToken cancellationToken)
    {
        ElevatedCloseAttempt attempt = await _elevated.RunAsync(ElevatedCloseOperation.Close, process, cancellationToken).ConfigureAwait(false);
        if (attempt.Status == ElevatedCloseStatus.Unknown
            || (attempt.Status == ElevatedCloseStatus.Finished
                && attempt.ExitCode is (int)ElevatedCloseReason.Done or (int)ElevatedCloseReason.NotFound))
        {
            // NotFound: the wait below tells whether it is really gone.
            return true;
        }

        string why = attempt.Status == ElevatedCloseStatus.Finished
            ? ElevatedCloseReasons.Describe(attempt.ExitCode ?? (int)ElevatedCloseReason.UnexpectedError, attempt.Detail)
            : "closing administrator games is not allowed or the scheduled task could not start" + attempt.LogSuffix;
        _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.QuitAdminRefused, "quit: '" + process.Name + "' runs as administrator and was not asked to close: " + why);
        return false;
    }

    private QuitCloseResult StillOpen(ProcessIdentity process)
    {
        _log.Write(
            DiagnosticLevel.Warning,
            Area,
            DiagnosticEvents.QuitStillOpen,
            "quit: game still open after quit: '" + process.Name + "' was only asked to close, never ended (nobody is there to confirm)");
        return QuitCloseResult.StillOpen;
    }
}
