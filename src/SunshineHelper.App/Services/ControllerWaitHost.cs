using System.Windows.Threading;
using SunshineHelper.Application.Controller;

namespace SunshineHelper.App.Services;

/// <summary>
/// Shows the "waiting for the controller" card and then the "controller disconnected" icon (I33) in its own copy of
/// <see cref="CloseGameAlertWindow"/>, from what <see cref="ControllerWaitNotice"/> says. The stream's events come on a
/// background thread and move to the UI thread; while the notice watches (from the stream's start until a controller is
/// recognized), a timer looks at the controllers once a second. Outside a stream there is no timer and no window.
/// </summary>
internal sealed class ControllerWaitHost
{
    private readonly ControllerWaitNotice _notice;
    private readonly Func<bool> _curtainUp;
    private readonly DispatcherTimer _timer = new() { Interval = ControllerWaitNotice.CheckInterval };
    private CloseGameAlertWindow? _window;

    /// <param name="curtainUp">True while the curtain covers the screen; the card waits for it to leave.</param>
    public ControllerWaitHost(AppHost host, Dispatcher dispatcher, Func<bool> curtainUp)
    {
        _notice = host.CreateControllerWaitNotice();
        _curtainUp = curtainUp;
        _timer.Tick += (_, _) => Refresh(() => _notice.Step(_curtainUp()));
        host.StreamStarting += (_, _, _) => dispatcher.InvokeAsync(() => Refresh(_notice.StreamStarted));
        host.StreamEnded += () => dispatcher.InvokeAsync(() => Refresh(_notice.StreamEnded));
    }

    /// <summary>Closes the window and stops the timer (the app is exiting).</summary>
    public void Close()
    {
        _timer.Stop();
        _window?.Close();
        _window = null;
    }

    private void Refresh(Action change)
    {
        var before = _notice.Look;
        change();
        var now = _notice.Look;

        if (now != before)
        {
            switch (now)
            {
                case ControllerWaitLook.Card:
                    _window ??= new CloseGameAlertWindow();
                    _window.RenderControllerWait(ControllerWaitNotice.Limit);
                    _window.Open();
                    break;
                case ControllerWaitLook.Icon:
                    _window ??= new CloseGameAlertWindow();
                    _window.RenderControllerOff();
                    _window.Open();
                    break;
                default:
                    _window?.Conceal();
                    break;
            }
        }

        if (_notice.IsWatching)
        {
            if (!_timer.IsEnabled)
            {
                _timer.Start();
            }
        }
        else
        {
            _timer.Stop();
        }
    }
}
