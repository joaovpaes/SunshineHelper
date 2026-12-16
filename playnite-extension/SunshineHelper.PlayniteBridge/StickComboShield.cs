using System;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Input;
using System.Windows.Threading;
using Playnite.SDK;

namespace SunshineHelper.PlayniteBridge;

/// <summary>
/// D-OVERLAY-PLAYNITE-ENTRADA, adendo 3 do ADR 0035: the WPF side of <see cref="StickComboGate"/>. Playnite's full-screen
/// mode turns each controller button into a WPF input event of its own type (<c>GameControllerInputEventArgs</c>, which is
/// a <see cref="KeyEventArgs"/>) and runs it through <see cref="InputManager"/>; this class sees it first
/// (<see cref="InputManager.PreProcessInput"/>) and cancels the press of LS or RS while it waits to know whether the other
/// stick follows, the overlay's combo. A press that was not part of a combo is replayed unchanged. Only public members of
/// Playnite are used, found by name and checked: when one is not as expected, the shield does nothing (Playnite as it is).
/// It never moves the focus and never touches Playnite's files (P5).
/// </summary>
internal sealed class StickComboShield : IDisposable
{
    private const int WindowMs = 150;
    private static readonly ILogger _log = LogManager.GetLogger();

    private readonly Func<bool> _active;
    private readonly StickComboGate _gate = new(WindowMs);
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly DispatcherTimer _timer;
    private Type? _eventType;
    private PropertyInfo? _button;
    private PropertyInfo? _state;
    private bool _unusable;
    private bool _replaying;
    private bool _logged;

    /// <param name="active">True while the app's switch is on and a stream session is on.</param>
    public StickComboShield(Func<bool> active)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));
        _timer = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(25) };
        _timer.Tick += (_, _) => OnTick();
    }

    /// <summary>Must run on Playnite's UI thread.</summary>
    public void Start() => InputManager.Current.PreProcessInput += OnPreProcessInput;

    public void Dispose()
    {
        InputManager.Current.PreProcessInput -= OnPreProcessInput;
        _timer.Stop();
    }

    private void OnPreProcessInput(object sender, PreProcessInputEventArgs e)
    {
        if (_unusable || _replaying || e.StagingItem?.Input is not KeyEventArgs input)
        {
            return;
        }

        if (!TryRead(input, out StickKey key, out bool pressed))
        {
            return;
        }

        if (!_active())
        {
            _gate.Reset();
            return;
        }

        long now = _clock.ElapsedMilliseconds;
        if (pressed)
        {
            if (_gate.Press(key, now) == GateVerdict.Swallow)
            {
                e.Cancel();
                _timer.Start();
            }

            return;
        }

        switch (_gate.Release(key))
        {
            case ReleaseAction.Swallow:
                e.Cancel();
                break;
            case ReleaseAction.SwallowAndReplayTap:
                e.Cancel();
                Replay(input, pressed: true);
                Replay(input, pressed: false);
                break;
        }
    }

    private void OnTick()
    {
        foreach (StickKey due in _gate.Expire(_clock.ElapsedMilliseconds))
        {
            Replay(null, pressed: true, due);
        }

        if (!_gate.HasPending)
        {
            _timer.Stop();
        }
    }

    /// <summary>Recognizes the event by its type name and reads which button and which state it carries.</summary>
    private bool TryRead(KeyEventArgs input, out StickKey key, out bool pressed)
    {
        key = StickKey.Left;
        pressed = false;
        Type type = input.GetType();
        if (type.Name != "GameControllerInputEventArgs")
        {
            return false;
        }

        if (_eventType != type)
        {
            _eventType = type;
            _button = type.GetProperty("Button", BindingFlags.Public | BindingFlags.Instance);
            _state = type.GetProperty("ButtonState", BindingFlags.Public | BindingFlags.Instance);
            bool shapeIsKnown = _button is { PropertyType.IsEnum: true } && _state is { PropertyType.IsEnum: true };
            if (!shapeIsKnown || !HasPublicConstructor(type))
            {
                _unusable = true;
                _log.Info("SunshineHelper bridge: stick shield off (Playnite's controller event is not the known shape).");
                return false;
            }
        }

        string? button = _button?.GetValue(input)?.ToString();
        string? state = _state?.GetValue(input)?.ToString();
        if (button == "LeftStick")
        {
            key = StickKey.Left;
        }
        else if (button == "RightStick")
        {
            key = StickKey.Right;
        }
        else
        {
            return false;
        }

        pressed = state == "Pressed";
        return pressed || state == "Released";
    }

    private static bool HasPublicConstructor(Type type) =>
        type.GetConstructor([typeof(Key), type.GetProperty("ButtonState")!.PropertyType, type.GetProperty("Button")!.PropertyType]) is not null;

    /// <summary>Gives Playnite the event it was not given, built like its own (same constructor, same values).</summary>
    private void Replay(KeyEventArgs? like, bool pressed, StickKey? stick = null)
    {
        if (_eventType is null || _button is null || _state is null)
        {
            return;
        }

        string button = (stick ?? KeyOf(like)) == StickKey.Left ? "LeftStick" : "RightStick";
        try
        {
            object[] arguments =
            [
                Key.None,
                Enum.Parse(_state.PropertyType, pressed ? "Pressed" : "Released"),
                Enum.Parse(_button.PropertyType, button),
            ];
            if (Activator.CreateInstance(_eventType, arguments) is InputEventArgs replay)
            {
                _replaying = true;
                InputManager.Current.ProcessInput(replay);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or MissingMethodException or TargetInvocationException
            or InvalidOperationException or MemberAccessException)
        {
            _log.Error($"SunshineHelper bridge: stick replay failed ({ex.GetType().Name}).");
        }
        finally
        {
            _replaying = false;
        }

        if (!_logged && pressed)
        {
            _logged = true;
            _log.Info("SunshineHelper bridge: a stick press held back for the combo was given back to Playnite.");
        }
    }

    private StickKey KeyOf(KeyEventArgs? input) =>
        input is not null && _button?.GetValue(input)?.ToString() == "RightStick" ? StickKey.Right : StickKey.Left;
}
