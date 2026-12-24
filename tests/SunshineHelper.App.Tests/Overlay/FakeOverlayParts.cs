using System.Globalization;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.App.Tests.Overlay;

internal sealed class JournalPauser(List<string> journal) : IProcessPauser
{
    /// <summary>What Windows answers to a request to freeze.</summary>
    public ProcessPauseResult FreezeResult { get; set; } = ProcessPauseResult.Done;

    /// <summary>What Windows answers to a request to let run again.</summary>
    public ProcessPauseResult UnfreezeResult { get; set; } = ProcessPauseResult.Done;

    /// <summary>When set, freezing and letting run fail with it (something nobody expects).</summary>
    public Exception? Error { get; set; }

    public ProcessPauseResult Freeze(ProcessIdentity process)
    {
        journal.Add("freeze:" + process.Id.ToString(CultureInfo.InvariantCulture));
        return Error is { } error ? throw error : FreezeResult;
    }

    /// <summary>What happens when the game is asked to run again, before it does.</summary>
    public Action? OnUnfreeze { get; set; }

    public ProcessPauseResult Unfreeze(ProcessIdentity process)
    {
        journal.Add("unfreeze:" + process.Id.ToString(CultureInfo.InvariantCulture));
        OnUnfreeze?.Invoke();
        return Error is { } error ? throw error : UnfreezeResult;
    }
}

/// <summary>The administrator task, which does whatever it is asked.</summary>
internal sealed class JournalElevatedTask(List<string> journal) : IElevatedGameCloser
{
    /// <summary>When set, the task answers only after this is completed (a slow task).</summary>
    public TaskCompletionSource? Hold { get; set; }

    /// <summary>What the Task Scheduler says; anything but finished means the task did not answer.</summary>
    public ElevatedCloseStatus Status { get; set; } = ElevatedCloseStatus.Finished;

    /// <summary>When set, asking for the front fails with it.</summary>
    public Exception? FocusError { get; set; }

    public async Task<ElevatedCloseAttempt> RunAsync(ElevatedCloseOperation operation, ProcessIdentity process, CancellationToken cancellationToken)
    {
        journal.Add("task:" + operation + ":" + process.Id.ToString(CultureInfo.InvariantCulture));
        if (FocusError is { } error && operation == ElevatedCloseOperation.Focus)
        {
            throw error;
        }

        if (Hold is { } hold && operation == ElevatedCloseOperation.Suspend)
        {
            await hold.Task;
        }

        return new ElevatedCloseAttempt(Status, 0);
    }

    /// <summary>What the one run that freezes and brings forward answers.</summary>
    public ElevatedCloseReason OneRunAnswer { get; set; } = ElevatedCloseReason.Done;

    public async Task<ElevatedCloseAttempt> SuspendAndFocusAsync(ProcessIdentity game, ProcessIdentity app, CancellationToken cancellationToken)
    {
        journal.Add("task:SuspendAndFocus:" + game.Id.ToString(CultureInfo.InvariantCulture) + ":" + app.Id.ToString(CultureInfo.InvariantCulture));
        if (Hold is { } hold)
        {
            await hold.Task;
        }

        return new ElevatedCloseAttempt(Status, (int)OneRunAnswer);
    }

    public Task<bool> WaitForExitAsync(ProcessIdentity process, TimeSpan timeout, CancellationToken cancellationToken) =>
        Task.FromResult(true);
}

/// <summary>One controller in the first slot, holding whatever the test says.</summary>
internal sealed class FakeGamepad : IGamepadReader
{
    public GamepadButtons Held { get; set; }

    /// <summary>False: the controller went away.</summary>
    public bool Connected { get; set; } = true;

    public GamepadSample Read(int index) => index == 0 && Connected ? new GamepadSample(true, Held) : new GamepadSample(false, GamepadButtons.None);
}

internal sealed class JournalKeyboard(List<string> journal) : IKeyboardSender
{
    /// <summary>How many key events Windows takes; null = all of them.</summary>
    public int? Accepted { get; set; }

    public int Send(IReadOnlyList<int> virtualKeys)
    {
        journal.Add("keys");
        return Accepted ?? virtualKeys.Count * 2;
    }
}

internal sealed class NoPlaynite : IPlayniteGameReader, IGameProcessLookup
{
    public bool GameIsOpen() => false;

    public PlayniteGameRecord? GameThatMayBeOpen() => null;

    public IDisposable Watch(Action changed) => throw new NotSupportedException();

    public string? NameOfProcess(int processId, DateTimeOffset startedNoLaterThan) => null;

    public IReadOnlyList<string> ExecutablePathsOf(string processName) => [];
}

/// <summary>The store of <c>paused.json</c>, which can be made slow: a write waits for <see cref="Hold"/>.</summary>
internal sealed class HoldableStore : SunshineHelper.Application.Session.ISessionSnapshotStore
{
    private readonly SunshineHelper.Application.Tests.Session.FakeSessionSnapshotStore _inner = new();

    public TaskCompletionSource? Hold { get; set; }

    /// <summary>When set, reading the file fails with it.</summary>
    public Exception? ReadError { get; set; }

    public Task<string?> ReadAsync(CancellationToken cancellationToken) =>
        ReadError is { } error ? Task.FromException<string?>(error) : _inner.ReadAsync(cancellationToken);

    public async Task WriteAtomicAsync(string content, CancellationToken cancellationToken)
    {
        if (Hold is { } hold)
        {
            await hold.Task;
        }

        await _inner.WriteAtomicAsync(content, cancellationToken);
    }

    public Task DeleteAsync(CancellationToken cancellationToken) => _inner.DeleteAsync(cancellationToken);

    public bool Exists() => _inner.Exists();
}
