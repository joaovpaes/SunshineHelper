using SunshineHelper.Elevated.ElevatedClose;

namespace SunshineHelper.Elevated.Tests.ElevatedClose;

/// <summary>A made-up process list for the rules: the target, its ancestors, and how opening goes.</summary>
internal sealed class FakeProcessSystem : IElevatedProcessSystem
{
    public Dictionary<int, ProcessNode> Nodes { get; } = [];

    public FakeTarget? Target { get; set; }

    /// <summary>Targets by process id, for the operation with two of them; checked before <see cref="Target"/>.</summary>
    public Dictionary<int, FakeTarget> Targets { get; } = [];

    public OpenStatus OpenResult { get; set; } = OpenStatus.Opened;

    public ElevatedCloseOperation? OpenedFor { get; private set; }

    public bool? OpenedForKill => OpenedFor is { } operation ? operation == ElevatedCloseOperation.Kill : null;

    public OpenStatus Open(int processId, ElevatedCloseOperation operation, out ITargetProcess? process)
    {
        OpenedFor = operation;
        process = null;
        if (OpenResult != OpenStatus.Opened)
        {
            return OpenResult;
        }

        FakeTarget? target = Targets.GetValueOrDefault(processId) ?? Target;
        if (target is null || target.Node.ProcessId != processId)
        {
            return OpenStatus.NotFound;
        }

        process = target;
        return OpenStatus.Opened;
    }

    public ProcessNode? Describe(int processId) => Nodes.TryGetValue(processId, out ProcessNode? node) ? node : null;

    public void Add(ProcessNode node) => Nodes[node.ProcessId] = node;
}

/// <summary>A target that passes every rule unless a test says otherwise, and records what was done.</summary>
internal sealed class FakeTarget(ProcessNode node) : ITargetProcess
{
    public ProcessNode Node { get; } = node;

    public bool IsElevated { get; set; } = true;

    public bool BelongsToCaller { get; set; } = true;

    public bool IsCritical { get; set; }

    public bool HasVisibleWindow { get; set; } = true;

    public bool HasSingleTopmostWindow { get; set; } = true;

    public bool ActionSucceeds { get; set; } = true;

    public List<string> Actions { get; } = [];

    public bool Disposed { get; private set; }

    public bool RequestClose()
    {
        Actions.Add("close");
        return ActionSucceeds;
    }

    public bool Kill()
    {
        Actions.Add("kill");
        return ActionSucceeds;
    }

    public bool Freeze()
    {
        Actions.Add("suspend");
        return ActionSucceeds;
    }

    public bool Unfreeze()
    {
        Actions.Add("resume");
        return ActionSucceeds;
    }

    public bool WaitForSingleTopmostWindow()
    {
        Actions.Add("wait-window");
        return HasSingleTopmostWindow;
    }

    public bool BringTopmostWindowToFront()
    {
        Actions.Add("focus");
        return ActionSucceeds;
    }

    public void Dispose() => Disposed = true;
}
