using System.Windows.Threading;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.App.Services;

/// <summary>
/// Shows the close-game alert (<see cref="CloseGameAlertWindow"/>) from what
/// <see cref="CloseGameAlertModel"/> says. The model changes on the controller's thread; this
/// moves to the UI thread, draws, and while something is on screen reads it again about 20
/// times a second (the timeouts move with time; the bar animates on its own). With nothing on screen there is
/// no window and no timer, so the idle cost is nil.
/// </summary>
internal sealed class CloseGameAlertHost
{
    private readonly CloseGameAlertModel _model;
    private readonly LiveSessionOwner _live;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _timer = StreamTimer.Every(TimeSpan.FromMilliseconds(50));
    private CloseGameAlertWindow? _window;

    public CloseGameAlertHost(CloseGameAlertModel model, LiveSessionOwner live, IDiagnosticLog log, Dispatcher dispatcher)
    {
        _model = model;
        _live = live;
        _dispatcher = dispatcher;
        _timer.Tick += (_, _) => Refresh();
        _model.Changed += () => _dispatcher.InvokeAsync(Refresh).Task.Observe(log, "closeGame", "show the alert");
    }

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

    private void Refresh()
    {
        var view = _model.Snapshot();
        _live.ScreenChanged(LiveScreens.CloseGameAlert, shown: view.Kind != CloseGameAlertKind.Hidden);
        if (view.Kind == CloseGameAlertKind.Hidden)
        {
            TakeDown();

            // A hold in its first half second shows nothing yet but must keep the timer
            // running, or the alert would never appear while the combo is held.
            if (_model.IsActive)
            {
                StartTimer();
            }
            else
            {
                _timer.Stop();
            }

            return;
        }

        _window ??= new CloseGameAlertWindow();
        _window.Render(view);
        _window.Open();
        StartTimer();
    }

    private void StartTimer()
    {
        if (!_timer.IsEnabled)
        {
            _timer.Start();
        }
    }
}
