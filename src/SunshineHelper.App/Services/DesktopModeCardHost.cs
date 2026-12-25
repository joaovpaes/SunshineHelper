using System.Windows.Threading;
using SunshineHelper.Application.DesktopMode;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Infrastructure.DesktopWindows;

namespace SunshineHelper.App.Services;

/// <summary>Shows the card of the desktop mode (<see cref="DesktopModeCardWindow"/>) on the UI thread and hands over what is clicked
/// on it. A window for each time the mode opens: outside it there is none, so the idle cost is nil (P13).</summary>
internal sealed class DesktopModeCardHost : IDesktopModeCard
{
    private const string Area = "desktop";

    private readonly Dispatcher _dispatcher;
    private readonly IDiagnosticLog _log;
    private readonly WindowsTaskManager _taskManager;
    private DesktopModeCardWindow? _window;

    public DesktopModeCardHost(Dispatcher dispatcher, IDiagnosticLog log, WindowsTaskManager taskManager)
    {
        _dispatcher = dispatcher;
        _log = log;
        _taskManager = taskManager;
    }

    /// <summary>What "Back to Playnite" does. It runs away from the UI thread.</summary>
    public Func<Task>? GoBack { get; set; }

    public void Show() => Post(
        () =>
        {
            if (_window is not null)
            {
                return;
            }

            _window = new DesktopModeCardWindow();
            _window.BackChosen += () => Task.Run(() => GoBack?.Invoke() ?? Task.CompletedTask).Observe(_log, Area, "go back to Playnite from the card");
            _window.TaskManagerChosen += () => OpenTaskManagerAsync().Observe(_log, Area, "open the Task Manager from the card");
            _window.Show();
        },
        "show the card");

    public void Hide() => Post(Close, "take the card down");

    /// <summary>Takes the card down at once; for the UI thread (the app is exiting).</summary>
    public void Close()
    {
        _window?.Close();
        _window = null;
    }

    private async Task OpenTaskManagerAsync()
    {
        if (!await Task.Run(_taskManager.Open))
        {
            _window?.SayTaskManagerFailed();
        }
    }

    private void Post(Action work, string what) => _dispatcher.InvokeAsync(work).Task.Observe(_log, Area, what);
}
