using System.Windows.Threading;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;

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
    private readonly LiveSessionOwner _live;
    private readonly DispatcherTimer _timer = StreamTimer.Every(ControllerWaitNotice.CheckInterval);
    private CloseGameAlertWindow? _window;

    public ControllerWaitHost(AppHost host, Dispatcher dispatcher)
        : this(host.CreateControllerWaitNotice(), host.Live)
    {
        host.StreamStarting += (_, _, _) => host.Fire(dispatcher.InvokeAsync(StreamStarted).Task, "controller", "start waiting for the controller");
        host.StreamEnded += () => host.Fire(dispatcher.InvokeAsync(StreamEnded).Task, "controller", "stop waiting for the controller");
    }

    /// <summary>Without the app's events: the tests say when a stream starts and ends.</summary>
    internal ControllerWaitHost(ControllerWaitNotice notice, LiveSessionOwner live)
    {
        _notice = notice;
        _live = live;
        _timer.Tick += (_, _) => Step();
    }

    internal void StreamStarted() => Refresh(_notice.StreamStarted);

    internal void StreamEnded() => Refresh(_notice.StreamEnded);

    /// <summary>One look at the controllers. The card waits for the curtain to leave.</summary>
    internal void Step() => Refresh(() => _notice.Step(curtainUp: _live.Current.Screens.HasFlag(LiveScreens.Curtain)));

    /// <summary>Closes the window and stops the timer (the app is exiting).</summary>
    public void Close()
    {
        _timer.Stop();
        TakeDown();
    }

    /// <summary>Closed, not hidden: see <see cref="CloseGameAlertWindow"/>.</summary>
    private void TakeDown()
    {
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
                    TakeDown();
                    break;
            }

            _live.ScreenChanged(LiveScreens.ControllerWait, _notice.IsVisible);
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
