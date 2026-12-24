using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>Pretend windows and processes. Each game can close when asked, ignore the
/// request, or survive being ended; the foreground window is whatever the test says. It also
/// plays the scheduled task that closes games running as administrator.</summary>
internal sealed class FakeGameEnvironment : IGameWindowController, IProcessController, IElevatedGameCloser
{
    public List<ProcessIdentity> Running { get; } = [];

    public ForegroundWindow Foreground { get; set; } = ForegroundWindow.Nothing;

    /// <summary>PIDs that exit when their window is asked to close.</summary>
    public HashSet<int> ClosesPolitely { get; } = [];

    /// <summary>PIDs that survive being ended.</summary>
    public HashSet<int> Unkillable { get; } = [];

    /// <summary>PIDs whose window refuses the close request (runs as administrator).</summary>
    public HashSet<int> DeniesClose { get; } = [];

    public Dictionary<int, List<ProcessIdentity>> Children { get; } = new();

    /// <summary>Descendants with a visible window, by the PID of the process that started them.</summary>
    public Dictionary<int, List<WindowedProcess>> WindowedChildren { get; } = new();

    /// <summary>Descendants with a window that cannot be inspected, by parent PID.</summary>
    public Dictionary<int, int> HiddenChildren { get; } = new();

    /// <summary>Descendants with a window that run as administrator, by parent PID.</summary>
    public Dictionary<int, List<WindowedProcess>> ElevatedChildren { get; } = new();

    /// <summary>What the scheduled task answers: <see cref="ElevatedCloseStatus.NotAllowed"/>
    /// until a test allows it.</summary>
    public ElevatedCloseStatus TaskStatus { get; set; } = ElevatedCloseStatus.NotAllowed;

    /// <summary>The exit code the task finishes with. With 0 it acts like the app would on a
    /// normal game (a polite close only works on <see cref="ClosesPolitely"/>).</summary>
    public int TaskExitCode { get; set; }

    /// <summary>What the task answers when asked to freeze a game and bring the overlay to the front in one run.</summary>
    public ElevatedCloseAttempt SuspendAndFocusAnswer { get; set; } = new(ElevatedCloseStatus.NotAllowed);

    /// <summary>Runs while the scheduled task runs.</summary>
    public Action? OnTask { get; set; }

    public bool BringToFrontWorks { get; set; } = true;

    /// <summary>When set, <see cref="WaitForExitAsync"/> waits for it before answering.</summary>
    public TaskCompletionSource? WaitGate { get; set; }

    public List<string> Calls { get; } = [];

    public ProcessIdentity Start(int id, string name, DateTimeOffset startedAt)
    {
        var process = new ProcessIdentity(id, name, startedAt);
        Running.Add(process);
        return process;
    }

    public void Focus(ProcessIdentity process) => Foreground = new ForegroundWindow(ForegroundStatus.Found, process, process.Id * 10);

    /// <summary>Puts a window of <paramref name="process"/>, which runs as administrator, in front.</summary>
    public void FocusElevated(ProcessIdentity process) => Foreground = new ForegroundWindow(ForegroundStatus.Elevated, process, process.Id * 10);

    /// <summary>Allows the task and makes it finish with <paramref name="exitCode"/>.</summary>
    public void AllowTask(int exitCode = 0)
    {
        TaskStatus = ElevatedCloseStatus.Finished;
        TaskExitCode = exitCode;
    }

    /// <summary>PIDs that hide their window when asked to close and leave only during the second wait.</summary>
    public HashSet<int> LeavesSlowly { get; } = [];

    /// <summary>PIDs that run without a window a person can see.</summary>
    public HashSet<int> WithoutWindow { get; } = [];

    /// <summary>When set, the waits for a program to leave follow this clock.</summary>
    public SteppedWaits? Waits { get; set; }

    public bool HasShownWindow(ProcessIdentity process) =>
        Running.Contains(process) && !LeavesSlowly.Contains(process.Id) && !WithoutWindow.Contains(process.Id);

    public ForegroundWindow GetForeground()
    {
        Calls.Add("foreground");
        return Foreground;
    }

    /// <summary>Runs when a window is asked to close, before it answers.</summary>
    public Action? OnCloseWindow { get; set; }

    public WindowCloseResult RequestCloseWindow(ProcessIdentity process, nint window)
    {
        Calls.Add($"closeWindow:{process.Id}:{window}");
        OnCloseWindow?.Invoke();
        if (!Running.Contains(process))
        {
            return WindowCloseResult.Gone;
        }

        if (DeniesClose.Contains(process.Id))
        {
            return WindowCloseResult.Denied;
        }

        if (ClosesPolitely.Contains(process.Id))
        {
            Running.Remove(process);
        }

        return WindowCloseResult.Sent;
    }

    public WindowCloseResult ProbeWindow(ProcessIdentity process, nint window)
    {
        Calls.Add($"probe:{process.Id}:{window}");
        if (!Running.Contains(process))
        {
            return WindowCloseResult.Gone;
        }

        return DeniesClose.Contains(process.Id) ? WindowCloseResult.Denied : WindowCloseResult.Sent;
    }

    public IReadOnlyList<ProcessIdentity> GetDescendants(ProcessIdentity process) =>
        Children.TryGetValue(process.Id, out var children) ? children : [];

    public LaunchedWindows GetWindowedDescendants(ProcessIdentity process)
    {
        Calls.Add($"windowedChildren:{process.Id}");
        List<WindowedProcess> windows = WindowedChildren.TryGetValue(process.Id, out var found)
            ? found.Where(child => Running.Contains(child.Process)).ToList()
            : [];
        List<WindowedProcess> elevated = ElevatedChildren.TryGetValue(process.Id, out var admins)
            ? admins.Where(child => Running.Contains(child.Process)).ToList()
            : [];
        return new LaunchedWindows(windows, HiddenChildren.GetValueOrDefault(process.Id), elevated);
    }

    /// <summary>Starts <paramref name="name"/> as a windowed child of <paramref name="parent"/>.</summary>
    public ProcessIdentity StartWindowedChild(ProcessIdentity parent, int id, string name, DateTimeOffset startedAt)
    {
        var child = Start(id, name, startedAt);
        if (!WindowedChildren.TryGetValue(parent.Id, out var list))
        {
            list = [];
            WindowedChildren[parent.Id] = list;
        }

        list.Add(new WindowedProcess(child, id * 10));
        return child;
    }

    public Task<bool> KillProcessAsync(ProcessIdentity process, CancellationToken cancellationToken)
    {
        Calls.Add($"killOne:{process.Id}");
        return Task.FromResult(End(process));
    }

    public bool BringToFront(ProcessIdentity process)
    {
        Calls.Add($"front:{process.Name}");
        return BringToFrontWorks;
    }

    /// <summary>What the layout diagnostic answers; null means the window cannot be read.</summary>
    public string? WindowLayout { get; set; } = "window 0,0 2560x1440";

    public string? DescribeWindowLayout(ProcessIdentity process) => WindowLayout;

    /// <summary>What fitting the launcher to its monitor answers.</summary>
    public LauncherFit Fit { get; set; } = LauncherFit.AlreadyCovers;

    public LauncherFit FitToMonitor(ProcessIdentity process)
    {
        Calls.Add($"fit:{process.Name}");
        return Fit;
    }

    public IReadOnlyList<ProcessIdentity> FindByNames(IReadOnlyCollection<string> names) =>
        [.. Running.Where(process => names.Contains(process.Name, StringComparer.OrdinalIgnoreCase))];

    public bool RequestClose(ProcessIdentity process) => throw new NotSupportedException("o fechar o jogo usa RequestCloseWindow");

    public async Task<bool> WaitForExitAsync(ProcessIdentity process, TimeSpan timeout, CancellationToken cancellationToken)
    {
        Calls.Add($"wait:{process.Id}:{(int)timeout.TotalMilliseconds}");
        if (Waits is not null)
        {
            return await Waits.WaitAsync(process, timeout, cancellationToken).ConfigureAwait(false);
        }

        if (WaitGate is not null)
        {
            await WaitGate.Task.WaitAsync(cancellationToken);
        }

        if (LeavesSlowly.Contains(process.Id) && Calls.Count(call => call.StartsWith($"wait:{process.Id}:", StringComparison.Ordinal)) == 2)
        {
            Running.Remove(process);
        }

        return !Running.Contains(process);
    }

    public Task<bool> KillTreeAsync(ProcessIdentity process, CancellationToken cancellationToken)
    {
        Calls.Add($"killTree:{process.Id}");
        return Task.FromResult(End(process));
    }

    public Task<ElevatedCloseAttempt> RunAsync(ElevatedCloseOperation operation, ProcessIdentity process, CancellationToken cancellationToken)
    {
        string verb = operation switch
        {
            ElevatedCloseOperation.Kill => "kill",
            ElevatedCloseOperation.Suspend => "suspend",
            ElevatedCloseOperation.Resume => "resume",
            _ => "close",
        };
        Calls.Add($"task:{verb}:{process.Id}");
        OnTask?.Invoke();
        if (TaskStatus != ElevatedCloseStatus.Finished)
        {
            if (TaskStatus == ElevatedCloseStatus.Unknown)
            {
                Act(operation, process);
            }

            return Task.FromResult(new ElevatedCloseAttempt(TaskStatus));
        }

        if (TaskExitCode == 0)
        {
            Act(operation, process);
        }

        return Task.FromResult(new ElevatedCloseAttempt(ElevatedCloseStatus.Finished, TaskExitCode));
    }

    public Task<ElevatedCloseAttempt> SuspendAndFocusAsync(ProcessIdentity game, ProcessIdentity app, CancellationToken cancellationToken)
    {
        Calls.Add($"task:suspend-focus:{game.Id}:{app.Id}");
        OnTask?.Invoke();
        return Task.FromResult(SuspendAndFocusAnswer);
    }

    async Task<bool> IElevatedGameCloser.WaitForExitAsync(ProcessIdentity process, TimeSpan timeout, CancellationToken cancellationToken)
    {
        Calls.Add($"waitElevated:{process.Id}:{(int)timeout.TotalMilliseconds}");
        if (Waits is not null)
        {
            return await Waits.WaitAsync(process, timeout, cancellationToken).ConfigureAwait(false);
        }

        if (WaitGate is not null)
        {
            await WaitGate.Task.WaitAsync(cancellationToken);
        }

        return !Running.Contains(process);
    }

    private void Act(ElevatedCloseOperation operation, ProcessIdentity process)
    {
        if (operation == ElevatedCloseOperation.Kill)
        {
            End(process);
        }
        else if (operation == ElevatedCloseOperation.Close && ClosesPolitely.Contains(process.Id))
        {
            Running.Remove(process);
        }
    }

    private bool End(ProcessIdentity process)
    {
        if (!Unkillable.Contains(process.Id))
        {
            Running.Remove(process);
        }

        return !Running.Contains(process);
    }
}
