using SunshineHelper.Application.DesktopMode;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Infrastructure.DesktopWindows;

namespace SunshineHelper.App.Services;

/// <summary>Shows the card of the desktop mode (<see cref="DesktopModeCardWindow"/>) on the UI thread and hands over what is clicked
/// on it. A window for each time the mode opens: outside it there is none, so the idle cost is nil (P13).</summary>
internal sealed class DesktopModeCardHost : IDesktopModeCard
{
    private const string Area = "desktop";

    private readonly IProgress<bool> _wanted;
    private readonly IDiagnosticLog _log;
    private readonly WindowsTaskManager _taskManager;
    private DesktopModeCardWindow? _window;

    /// <summary>Made on the UI thread: whoever shows or hides the card later, from any other one, the window is only touched
    /// there.</summary>
    public DesktopModeCardHost(IDiagnosticLog log, WindowsTaskManager taskManager)
    {
        _wanted = new Progress<bool>(shown => SafeFire.Run(shown ? Open : Close, log, Area, "show or hide the card"));
        _log = log;
        _taskManager = taskManager;
    }

    /// <summary>What "Back to Playnite" does. It runs away from the UI thread.</summary>
    public Func<Task>? GoBack { get; set; }

    public void Show() => _wanted.Report(true);

    public void Hide() => _wanted.Report(false);

    /// <summary>Takes the card down at once; for the UI thread (the app is exiting).</summary>
    public void Close()
    {
        _window?.Close();
        _window = null;
    }

    private void Open()
    {
        if (_window is not null)
        {
            return;
        }

        _window = new DesktopModeCardWindow();
        _window.BackChosen += () => Task.Run(() => GoBack?.Invoke() ?? Task.CompletedTask).Observe(_log, Area, "go back to Playnite from the card");
        _window.TaskManagerChosen += () => OpenTaskManagerAsync().Observe(_log, Area, "open the Task Manager from the card");
        _window.Show();
    }

    private async Task OpenTaskManagerAsync()
    {
        if (!await Task.Run(_taskManager.Open))
        {
            _window?.SayTaskManagerFailed();
        }
    }
}
