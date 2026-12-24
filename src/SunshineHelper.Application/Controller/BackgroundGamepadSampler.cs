using System.Diagnostics;
using SunshineHelper.Domain.Gamepad;

namespace SunshineHelper.Application.Controller;

/// <summary>
/// Reads the controller on a thread of its own, so the overlay's frame (drawing, a slow screen)
/// no longer decides when the buttons are looked at (ROADMAP Q5b).
/// The thread keeps the latest reading and every button seen since the frame last asked, so a tap
/// shorter than a slow frame still counts as one press, and each time a button went down since then, in order, so
/// what was pressed within one slow frame counts as it was (D-OVERLAY-FECHAR-SEGUNDO-A, D-OVERLAY-TOQUE-NA-PARADA).
/// <see cref="Pump"/> is one reading, so the logic is tested without a thread; <see cref="Start"/> only calls it every few
/// milliseconds.
/// </summary>
public sealed class BackgroundGamepadSampler : IDisposable
{
    /// <summary>The time between two readings on the thread.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(4);

    /// <summary>The most readings with a press kept for one frame: far more than a thumb gives in the longest stop. The rest
    /// is dropped, so a reading never asks for memory (P13).</summary>
    public const int MaxPresses = 32;

    private static readonly TimeSpan _stopTimeout = TimeSpan.FromMilliseconds(500);

    private readonly GamepadPoller _poller;
    private readonly Action<Exception>? _onError;
    private readonly Lock _lock = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private GamepadButtons _current;
    private GamepadButtons _seen;
    private readonly GamepadButtons[] _wentDown = new GamepadButtons[MaxPresses];
    private int _wentDownCount;
    private bool _anyConnected;
    private bool _reported;
    private Thread? _thread;
    private CancellationTokenSource? _stop;

    /// <param name="reader">The controllers; asked only from <see cref="Pump"/>.</param>
    /// <param name="onError">Called once, with the first error a reading threw (a reader should never throw).</param>
    public BackgroundGamepadSampler(IGamepadReader reader, Action<Exception>? onError = null)
    {
        _poller = new GamepadPoller(reader);
        _onError = onError;
    }

    /// <summary>True while the thread runs.</summary>
    public bool Running => _thread is not null;

    /// <summary>True when any controller answered on the last reading.</summary>
    public bool AnyConnected
    {
        get
        {
            lock (_lock)
            {
                return _anyConnected;
            }
        }
    }

    /// <summary>What is held on the last reading.</summary>
    public GamepadButtons Current
    {
        get
        {
            lock (_lock)
            {
                return _current;
            }
        }
    }

    /// <summary>One reading. A reading that fails counts as "nothing held": a button stuck down by a
    /// failed reading would be worse than a missed one.</summary>
    /// <param name="now">Any clock that only moves forward (the empty slots are asked again once a second).</param>
    public void Pump(TimeSpan now)
    {
        GamepadButtons held;
        bool connected;
        try
        {
            held = _poller.Read(now);
            connected = _poller.AnyConnected;
        }
        catch (Exception ex)
        {
            held = GamepadButtons.None;
            connected = false;
            Report(ex);
        }

        lock (_lock)
        {
            GamepadButtons wentDown = held & ~_current;
            if (wentDown != GamepadButtons.None && _wentDownCount < MaxPresses)
            {
                _wentDown[_wentDownCount++] = wentDown;
            }

            _current = held;
            _seen |= held;
            _anyConnected = connected;
        }
    }

    /// <summary>The buttons held since the last call, even for an instant, and the ones held now.
    /// What is still held counts again on the next call; what was let go does not.</summary>
    public GamepadButtons Take() => Take(out _);

    /// <summary>Same as <see cref="Take()"/>; <paramref name="changes"/> tells what is held now and every time a button went
    /// down since the last call, even one that was held at that call, let go and pressed again.</summary>
    public GamepadButtons Take(out GamepadChanges changes)
    {
        lock (_lock)
        {
            var taken = _seen | _current;
            _seen = _current;
            changes = new GamepadChanges(_current, _wentDown.AsSpan(0, _wentDownCount).ToArray());
            _wentDownCount = 0;
            return taken;
        }
    }

    /// <summary>Reads once on the caller's thread, so <see cref="Take()"/> has an answer right away,
    /// then starts the thread. Does nothing when it already runs.</summary>
    public void Start()
    {
        if (_thread is not null)
        {
            return;
        }

        Pump(_clock.Elapsed);
        var stop = new CancellationTokenSource();
        var thread = new Thread(() => Loop(stop.Token))
        {
            IsBackground = true,
            Name = "SunshineHelper.OverlayInput",
        };
        _stop = stop;
        _thread = thread;
        thread.Start();
    }

    /// <summary>Stops the thread and waits for it (at most half a second). Does nothing when it is not running.</summary>
    public void Stop()
    {
        var thread = _thread;
        var stop = _stop;
        _thread = null;
        _stop = null;
        if (thread is null || stop is null)
        {
            return;
        }

        stop.Cancel();

        // A thread stuck in a reader keeps its token: it is only disposed once the thread is gone.
        if (thread.Join(_stopTimeout))
        {
            stop.Dispose();
        }
    }

    public void Dispose() => Stop();

    private void Loop(CancellationToken token)
    {
        try
        {
            while (!token.WaitHandle.WaitOne(Interval))
            {
                Pump(_clock.Elapsed);
            }
        }
        catch (Exception ex)
        {
            // Pump already catches the readings; this is only so no thread of ours can end the app.
            Report(ex);
        }
    }

    private void Report(Exception error)
    {
        if (_reported)
        {
            return;
        }

        _reported = true;
        try
        {
            _onError?.Invoke(error);
        }
        catch (Exception)
        {
            // The log is not the reason to lose the controller.
        }
    }
}
