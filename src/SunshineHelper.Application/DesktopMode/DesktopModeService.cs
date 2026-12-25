using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.DesktopMode;

/// <summary>
/// The desktop mode (CE5, docs/adr/0070-modo-desktop-para-corrigir-erros.md): during the stream, gets the game and Playnite out of
/// the way and shows what the session hid of Windows, so the person can fix an error; then hides it all again.
/// </summary>
/// <remarks>It ends by the card, by the overlay, or by itself: a game starts, Playnite or the game comes to the front, or the
/// stream ends. Whatever the person opened stays open. The snapshot is not touched: a stream that ends meanwhile puts the PC back
/// as always (P2).</remarks>
public sealed class DesktopModeService : IDisposable
{
    /// <summary>How often the window in front is read, only while the mode is on (P13).</summary>
    public static readonly TimeSpan LookEvery = TimeSpan.FromMilliseconds(500);

    private const string Area = "desktop";

    private readonly DesktopModeParts _parts;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile bool _isOn;
    private ITimer? _look;
    private ProcessIdentity? _game;
    private ProcessIdentity? _wasInFront;
    private bool _leftFront;

    public DesktopModeService(DesktopModeParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);

        _parts = parts;
    }

    public bool IsOn => _isOn;

    /// <summary>Opens the mode. When the game does not get out of the way nothing else is done: Windows would stay behind it.</summary>
    public async Task<DesktopModeResult> EnterAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_isOn)
            {
                return DesktopModeResult.Opened;
            }

            // Known before the first window moves: no curtain comes up over the desktop.
            _parts.Live.DesktopOpened();
            DesktopModeResult result = await OpenAsync(cancellationToken).ConfigureAwait(false);
            if (result != DesktopModeResult.Opened)
            {
                _parts.Live.DesktopClosed();
                Log(DiagnosticLevel.Warning, DiagnosticEvents.DesktopModeRefused, "not opened: " + result);
            }

            return result;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>The card's "Back to Playnite".</summary>
    public Task ReturnToPlayniteAsync(CancellationToken cancellationToken) =>
        LeaveAsync("the person chose to go back to Playnite", BringPlayniteAsync, cancellationToken);

    /// <summary>Ends the mode without touching what is in front: whoever asks takes care of that.</summary>
    /// <param name="why">Goes to the log.</param>
    public Task LeaveAsync(string why, CancellationToken cancellationToken) => LeaveAsync(why, bringBack: null, cancellationToken);

    public void Dispose()
    {
        _look?.Dispose();
        _gate.Dispose();
    }

    private async Task<DesktopModeResult> OpenAsync(CancellationToken cancellationToken)
    {
        if (!_parts.Live.Current.Desktop)
        {
            return DesktopModeResult.NoStream;
        }

        AppSettings settings = _parts.Settings.Current;
        IReadOnlyList<DesktopWindow> windows = ListWindows();
        _game = FindGame(settings);
        List<nint> ofTheGame = WindowsOfTheGame(windows);

        // The list comes in the order of the screen, from the front to the back.
        _wasInFront = windows.FirstOrDefault(w => !w.Minimized && w.Process is { } owner
            && (PlayniteProcess.Is(settings, owner.Name) || (_game is { } game && IsSame(owner, game))))?.Process ?? _game;
        if (ofTheGame.Count > 0)
        {
            bool cleared = false;
            bool reached = await _parts.Pause.RunBrieflyAsync(
                async token => cleared = await MinimizeAsync(ofTheGame, token).ConfigureAwait(false),
                cancellationToken).ConfigureAwait(false);
            if (!reached || !cleared)
            {
                return DesktopModeResult.GameStays;
            }
        }

        _ = await _parts.Pause.ResumeLauncherAsync("the desktop mode minimizes it", cancellationToken).ConfigureAwait(false);
        bool playnite = await MinimizeAsync(
            [.. windows.Where(w => !w.Minimized && w.Process is { } owner && PlayniteProcess.Is(settings, owner.Name)).Select(w => w.Handle)],
            cancellationToken).ConfigureAwait(false);

        bool shown = false;
        if (_parts.Live.Current.Desktop)
        {
            await _parts.Turn(
                async token =>
                {
                    // The stream may have ended while this waited its turn.
                    if (_parts.Live.Current.Desktop)
                    {
                        foreach (var cover in _parts.Covers)
                        {
                            await cover.UncoverAsync(token).ConfigureAwait(false);
                        }

                        shown = true;
                    }
                },
                cancellationToken).ConfigureAwait(false);
        }

        if (!shown)
        {
            return DesktopModeResult.NoStream;
        }

        _isOn = true;
        _leftFront = false;
        _parts.Card.Show();
        LookLater();
        Log(
            DiagnosticLevel.Info,
            DiagnosticEvents.DesktopModeChanged,
            "on (" + (playnite ? "Playnite minimized" : "Playnite did not minimize") + ", "
            + (ofTheGame.Count > 0 ? "game minimized" : _game is null ? "no game open" : "game already out of the way") + ")");
        return DesktopModeResult.Opened;
    }

    private async Task LeaveAsync(string why, Func<Task>? bringBack, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!_isOn)
            {
                return;
            }

            _isOn = false;
            _look?.Dispose();
            _look = null;
            _parts.Card.Hide();
            _parts.Live.DesktopClosed();
            if (bringBack is not null)
            {
                await bringBack().ConfigureAwait(false);
            }

            await _parts.Turn(
                async token =>
                {
                    foreach (var cover in _parts.Covers)
                    {
                        await cover.CoverAsync(token).ConfigureAwait(false);
                    }
                },
                cancellationToken).ConfigureAwait(false);
            Log(DiagnosticLevel.Info, DiagnosticEvents.DesktopModeChanged, "off (" + why + ")");
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task BringPlayniteAsync()
    {
        IReadOnlyList<ProcessIdentity> found = _parts.Processes.FindByNames(PlayniteProcess.Names(_parts.Settings.Current));
        if (found.Count == 0)
        {
            Log(DiagnosticLevel.Warning, DiagnosticEvents.DesktopModeChanged, "Playnite is not running; nothing to bring back");
            return;
        }

        bool front = await _parts.Focus.FocusAsync(found[0]).ConfigureAwait(false);
        LauncherFit fit = _parts.Windows.FitToMonitor(found[0]);
        _parts.PlayniteReturned();
        if (!front || fit == LauncherFit.Failed)
        {
            Log(DiagnosticLevel.Warning, DiagnosticEvents.DesktopModeChanged, "Playnite did not come back whole (in front: " + front + ", size: " + fit + ")");
        }
    }

    /// <summary>The stream was paused, dropped or ended: what the mode took from the front goes back there, as a pause outside the mode
    /// leaves it. Left minimized, the next stream would wait for it, covered.</summary>
    private async Task BringWhatWasInFrontAsync()
    {
        if (_wasInFront is { } before && await _parts.Focus.FocusAsync(before).ConfigureAwait(false))
        {
            return;
        }

        foreach (ProcessIdentity playnite in _parts.Processes.FindByNames(PlayniteProcess.Names(_parts.Settings.Current)))
        {
            _ = await _parts.Focus.FocusAsync(playnite).ConfigureAwait(false);
        }
    }

    /// <summary>The game that waits: the one the app froze, the one the curtain watches or the one Playnite points at. What is only
    /// in front does not count: it may be the window with the error.</summary>
    private ProcessIdentity? FindGame(AppSettings settings)
    {
        if (_parts.Pause.FrozenProcess is { } frozen)
        {
            return frozen;
        }

        if (_parts.Live.Current.Game.Window is { GoneAt: null } watched)
        {
            return watched.Process;
        }

        return _parts.Targets.Resolve(settings) is { Source: not PauseTargetSources.Front, Game: { } game } ? game.Process : null;
    }

    private List<nint> WindowsOfTheGame(IReadOnlyList<DesktopWindow> windows)
    {
        if (_game is not { } game)
        {
            return [];
        }

        List<DesktopWindow> own = [.. windows.Where(w => w.Process is { } owner && IsSame(owner, game))];

        // The list leaves out a window with no title.
        return own.Count == 0 && _parts.Live.Current.Game.Window is { GoneAt: null } watched && IsSame(watched.Process, game)
            ? [watched.Handle]
            : [.. own.Where(w => !w.Minimized).Select(w => w.Handle)];
    }

    private async Task<bool> MinimizeAsync(IReadOnlyList<nint> windows, CancellationToken cancellationToken)
    {
        bool all = true;
        foreach (nint window in windows)
        {
            all &= await _parts.Minimizer.MinimizeAsync(window, cancellationToken).ConfigureAwait(false);
        }

        return all;
    }

    private IReadOnlyList<DesktopWindow> ListWindows()
    {
        try
        {
            return _parts.List.List();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Log(DiagnosticLevel.Warning, DiagnosticEvents.DesktopModeChanged, "the windows could not be listed: " + ex.GetType().Name);
            return [];
        }
    }

    private void LookLater() => _look = _parts.Time.CreateTimer(
        _ => SafeFire.Run(() => LookAsync().Observe(_parts.Log, Area, "look at the window in front"), _parts.Log, Area, "look at the window in front"),
        null,
        LookEvery,
        Timeout.InfiniteTimeSpan);

    /// <summary>The ways out nobody asks for.</summary>
    private async Task LookAsync()
    {
        if (!_isOn)
        {
            return;
        }

        bool ended = _parts.Live.Current.Stream is null;
        string? why = ended ? "the stream ended" : !_parts.Live.Current.Desktop ? "a game is starting" : WhoCameBack();
        if (why is not null)
        {
            await LeaveAsync(why, ended ? BringWhatWasInFrontAsync : null, CancellationToken.None).ConfigureAwait(false);
            return;
        }

        _look?.Change(LookEvery, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Playnite or the game in front again. Right after they were minimized Windows may still name one of them, so
    /// something else has to be in front first.</summary>
    private string? WhoCameBack()
    {
        ProcessIdentity? front = _parts.Windows.GetForeground().Process;
        bool playnite = front is not null && PlayniteProcess.Is(_parts.Settings.Current, front.Name);
        if (!playnite && !(front is not null && _game is { } game && IsSame(front, game)))
        {
            _leftFront = true;
            return null;
        }

        return !_leftFront ? null : playnite ? "Playnite is in front" : "the game is in front";
    }

    private static bool IsSame(ProcessIdentity one, ProcessIdentity other) =>
        one.Id == other.Id && string.Equals(one.Name, other.Name, StringComparison.OrdinalIgnoreCase);

    private void Log(DiagnosticLevel level, DiagnosticEvent logEvent, string message) =>
        _parts.Log.Write(level, Area, logEvent, "desktop mode: " + message);
}
