using System.Diagnostics.CodeAnalysis;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Gamepad;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// What the overlay does with the controller buttons (ROADMAP Q1): reading them, turning what is
/// held into presses, waiting for them to be released when the overlay closes, keeping the
/// watcher's combos suspended while a combo is recorded, and telling when a recording changed what
/// is on screen. It moved out of the overlay host without changing what it does; the order of the
/// calls and the log lines are the same. Everything here runs on the overlay's thread; with the
/// switch <c>overlay.inputThread</c> on (Q5b) only the reading of the controller moves to a thread of
/// its own (<see cref="BackgroundGamepadSampler"/>) and the overlay takes what it found.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "The sampler lives from Start to Stop (the overlay's close), which the session calls in a finally; the thread is a background one.")]
public sealed class OverlayInputGate
{
    private readonly IOverlayServices _host;
    private readonly IOverlayClock _clock;
    private readonly GamepadNavigator _navigator = new();
    private GamepadPoller? _poller;
    private BackgroundGamepadSampler? _sampler;
    private IDisposable? _suspension;
    private GamepadButtons _wentDown;
    private string _signature = string.Empty;

    /// <param name="host">The app's services (the controller reader, the combos and the log).</param>
    /// <param name="clock">The time, for the reading and for the wait.</param>
    public OverlayInputGate(IOverlayServices host, IOverlayClock clock)
    {
        _host = host;
        _clock = clock;
    }

    /// <summary>True once <see cref="Start"/> ran: the controller can be read.</summary>
    public bool Started => _poller is not null || _sampler is not null;

    /// <summary>True while the controller is read on its own thread (<c>overlay.inputThread</c>).</summary>
    public bool Threaded => _sampler is not null;

    /// <summary>True when any controller answered on the last reading.</summary>
    public bool AnyConnected => _sampler?.AnyConnected ?? _poller?.AnyConnected ?? false;

    /// <summary>True while the watcher's combos are suspended by this gate.</summary>
    public bool Suspended => _suspension is not null;

    /// <summary>Starts an opening: what is held now (the button that opened the overlay) is not a
    /// press, and nothing is on screen from a recording yet.</summary>
    public void Start()
    {
        Stop();
        if (new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.InputThreadKey))
        {
            _poller = null;
            _sampler = new BackgroundGamepadSampler(
                _host.GamepadReader,
                ex => _host.Log(DiagnosticLevel.Warning, "overlay", "the controller reading failed on its thread: " + ex.Message));
            _sampler.Start();
            _navigator.Reset(_sampler.Take());
            _wentDown = GamepadButtons.None;
            _host.Log(DiagnosticLevel.Info, "overlay", "reading the controller on its own thread");
        }
        else
        {
            _poller ??= new GamepadPoller(_host.GamepadReader);
            _navigator.Reset(_poller.Read(_clock.Elapsed));
        }

        _signature = string.Empty;
    }

    /// <summary>Ends the thread that reads the controller, if there is one. The readings of the next
    /// <see cref="Start"/> decide again which way the controller is read.</summary>
    public void Stop()
    {
        _wentDown = GamepadButtons.None;
        if (_sampler is null)
        {
            return;
        }

        _sampler.Dispose();
        _sampler = null;
    }

    /// <summary>The buttons held now, on every controller. Call <see cref="Start"/> first.</summary>
    public GamepadButtons Read(TimeSpan now)
    {
        if (_sampler is { } sampler)
        {
            // Kept for Presses: a button let go and pressed again within one slow frame counts again.
            var held = sampler.Take(out var wentDown);
            _wentDown = wentDown;
            return held;
        }

        return (_poller ?? throw new InvalidOperationException("Start first.")).Read(now);
    }

    /// <summary>What is held now must not count as a press later (a recording owns the buttons).</summary>
    public void Rearm(GamepadButtons held)
    {
        _wentDown = GamepadButtons.None;
        _navigator.Reset(held);
    }

    /// <summary>The presses that arrived with this reading: the first one, and the repeats of a
    /// direction held down.</summary>
    public IReadOnlyList<NavInput> Presses(GamepadButtons held, TimeSpan now)
    {
        var wentDown = _wentDown;
        _wentDown = GamepadButtons.None;
        return _navigator.Update(held, now, wentDown);
    }

    /// <summary>The reading as a recording takes it.</summary>
    public GamepadSample Sample(GamepadButtons held) => new(AnyConnected, held);

    /// <summary>True when what a recording changes on screen is not what was drawn last time: the
    /// screen must be drawn again. Compared on each tick so it is drawn only when it changed.</summary>
    public bool RecordingChanged(ControlModel? control)
    {
        string signature = Signature(control);
        if (string.Equals(signature, _signature, StringComparison.Ordinal))
        {
            return false;
        }

        _signature = signature;
        return true;
    }

    /// <summary>The watcher's combos stay suspended exactly while a recording holds the buttons.</summary>
    public void SyncSuspension(bool wanted)
    {
        if (wanted && _suspension is null)
        {
            _suspension = _host.SuspendCombos();
            _host.Log(DiagnosticLevel.Info, "overlay", "recording a combo: the combos are suspended");
        }
        else if (!wanted)
        {
            ReleaseSuspension();
        }
    }

    /// <summary>The combos work again (the overlay closed, or the recording is over).</summary>
    public void ReleaseSuspension()
    {
        if (_suspension is null)
        {
            return;
        }

        _suspension.Dispose();
        _suspension = null;
        _host.Log(DiagnosticLevel.Info, "overlay", "the combos work again");
    }

    /// <summary>Waits until no button is held (at most 3 s), so a game that runs again, or gets
    /// the focus back, does not read the button that closed the overlay as a press of its own.</summary>
    public async Task WaitForReleaseAsync()
    {
        Func<GamepadButtons> readHeld;
        if (_sampler is { } sampler)
        {
            readHeld = () => sampler.Current;
        }
        else if (_poller is { } poller)
        {
            readHeld = () => poller.Read(_clock.Elapsed);
        }
        else
        {
            return;
        }

        bool released;
        try
        {
            released = await ButtonRelease.WaitAsync(readHeld, () => _clock.Elapsed, _clock.Delay);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "overlay", "could not read the controller while closing: " + ex.Message);
            return;
        }

        if (!released)
        {
            _host.Log(DiagnosticLevel.Info, "overlay", "a controller button was still held 3 s after closing; the game runs again anyway, and may get it");
        }
    }

    /// <summary>What on a recording changes what is drawn: the stage, the buttons, the bar and
    /// the seconds left.</summary>
    private static string Signature(ControlModel? control)
    {
        if (control?.Recording is not { } recording)
        {
            return string.Empty;
        }

        int seconds = (int)(recording.TimeLeft?.TotalSeconds ?? -1);
        int bar = (int)(recording.ConfirmProgress * 20);
        return string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"{recording.Stage}|{(int)recording.Recorded}|{bar}|{seconds}");
    }
}
