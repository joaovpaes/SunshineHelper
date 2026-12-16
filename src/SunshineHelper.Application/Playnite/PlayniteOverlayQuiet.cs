using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Playnite;

/// <summary>Finds the main window of a running program, by process name.</summary>
public interface IPlayniteWindowFinder
{
    /// <summary>The main window of the first running process with one of these names; 0 when none runs.</summary>
    nint MainWindow(IReadOnlyList<string> processNames);
}

/// <summary>
/// Keeps the overlay's buttons away from full-screen Playnite (D-OVERLAY-PLAYNITE-ENTRADA; docs/adr/0035, addendum).
/// After a change of HDR or resolution, Playnite takes the controller again behind the open overlay, and an A meant for
/// the overlay can start a game there. While the overlay is open this tells Playnite it is not the active program (at the
/// opening and after each change), and tells it it is active again when the overlay closes with Playnite in front. It
/// never moves the focus and changes nothing on the PC. Safe from any thread: the overlay asks off the UI thread,
/// because finding the window reads the process list.
/// </summary>
public sealed class PlayniteOverlayQuiet
{
    private const string Area = "playnite";

    private readonly IPlayniteWindowFinder _finder;
    private readonly Func<ForegroundWindow> _front;
    private readonly IPlayniteActivation _activation;
    private readonly ICurrentSettingsProvider _settings;
    private readonly IFeatureFlags _flags;
    private readonly IDiagnosticLog _log;
    private readonly object _gate = new();
    private bool _open;
    private bool _quieted;
    private bool _leftInactive;
    private nint _window;

    public PlayniteOverlayQuiet(
        IPlayniteWindowFinder finder,
        Func<ForegroundWindow> front,
        IPlayniteActivation activation,
        ICurrentSettingsProvider settings,
        IFeatureFlags flags,
        IDiagnosticLog log)
    {
        _finder = finder;
        _front = front;
        _activation = activation;
        _settings = settings;
        _flags = flags;
        _log = log;
    }

    /// <summary>The overlay opened: <see cref="Quiet"/> works until <see cref="Release"/>. Cheap; call it on the UI
    /// thread before asking <see cref="Quiet"/> off it, so a late request never comes before this.</summary>
    public void Begin()
    {
        lock (_gate)
        {
            _open = _flags.IsEnabled(FeatureCatalog.QuietPlayniteKey);
            _quieted = false;
            _leftInactive = false;
            _window = 0;
        }
    }

    /// <summary>The game was closed from the overlay and the launcher was brought to the front. When the overlay's
    /// close left Playnite "not active" (the game, or this app, was in front then), it is told it is active again:
    /// otherwise it stays on "running", mute and deaf to the controller (D-PLAYNITE-PRESO-EM-EXECUCAO). Once only;
    /// does nothing when Playnite was not told anything.</summary>
    public void LauncherReturned()
    {
        lock (_gate)
        {
            if (!_leftInactive)
            {
                return;
            }

            _leftInactive = false;
            nint window = _finder.MainWindow(PlayniteProcess.Names(_settings.Current));
            if (window == 0)
            {
                return;
            }

            bool sent = _activation.Activate(window);
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PlayniteQuiet, "game closed from the overlay" + (sent ? ": told Playnite it is active" : ": Windows did not deliver the message"));
        }
    }

    /// <summary>Tells the Playnite window found by the last <see cref="Quiet"/> again, without a log line: Playnite
    /// takes itself for active again after its own windows (a progress window, seen on AP4), so the overlay repeats this
    /// while it is open. Cheap, for the UI thread: skips when <see cref="Quiet"/> is busy finding the window.</summary>
    public void Keep()
    {
        if (!Monitor.TryEnter(_gate))
        {
            return;
        }

        try
        {
            if (_open && _window != 0 && _flags.IsEnabled(FeatureCatalog.QuietPlayniteKey))
            {
                _ = _activation.Deactivate(_window);
            }
        }
        finally
        {
            Monitor.Exit(_gate);
        }
    }

    /// <summary>Tells a running Playnite it is not the active program; <paramref name="moment"/> says when, for the
    /// log. Does nothing when the overlay is closed, when the switch is off or when Playnite is not running.</summary>
    public void Quiet(string moment)
    {
        lock (_gate)
        {
            if (!_open || !_flags.IsEnabled(FeatureCatalog.QuietPlayniteKey))
            {
                return;
            }

            nint window = _finder.MainWindow(PlayniteProcess.Names(_settings.Current));
            if (window == 0)
            {
                return;
            }

            _window = window;
            bool sent = _activation.Deactivate(window);
            _quieted |= sent;
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PlayniteQuiet, moment + (sent ? ": told Playnite it is not active" : ": Windows did not deliver the message"));
        }
    }

    /// <summary>The overlay closed. When Playnite was told it is not active and is now in front, it is told it is
    /// active again; with a game in front it stays inactive, as Windows would leave it.</summary>
    public void Release()
    {
        lock (_gate)
        {
            bool quieted = _quieted;
            _open = false;
            _quieted = false;
            _window = 0;
            if (!quieted)
            {
                return;
            }

            ForegroundWindow front = _front();

            // The program name only (never the title, which can carry the user's name).
            if (front.Process is not { } process || !PlayniteProcess.Is(_settings.Current, process.Name))
            {
                _leftInactive = true;
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PlayniteQuiet, "overlay closed: Playnite stays not active; in front: " + (front.Process?.Name ?? "none"));
                return;
            }

            bool sent = _activation.Activate(front.Window);
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PlayniteQuiet, "overlay closed" + (sent ? ": told Playnite it is active" : ": Windows did not deliver the message"));
        }
    }
}
