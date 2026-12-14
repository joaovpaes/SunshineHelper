using System.Windows.Threading;
using SunshineHelper.Application.Controller;

namespace SunshineHelper.App.Services;

/// <summary>
/// Shows the "waiting for the controller" card (I33) in its own copy of <see cref="CloseGameAlertWindow"/>, from what
/// <see cref="ControllerWaitNotice"/> says. The stream's events come on a background thread and move to the UI thread;
/// while the notice watches, a timer looks at the controllers once a second. Outside that there is no timer and no
/// window, so the idle cost is nil.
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
        bool wasVisible = _notice.IsVisible;
        change();

        if (_notice.IsVisible && !wasVisible)
        {
            _window ??= new CloseGameAlertWindow();
            _window.RenderControllerWait();
            _window.Open();
        }
        else if (!_notice.IsVisible && wasVisible)
        {
            _window?.Conceal();
        }

        if (_notice.IsWatching)
        {
            _timer.Start();
        }
        else
        {
            _timer.Stop();
        }
    }
}
