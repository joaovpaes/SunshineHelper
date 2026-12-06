using System.Globalization;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Domain.Gamepad;

namespace SunshineHelper.App.Tests.Overlay;

internal sealed class JournalPauser(List<string> journal) : IProcessPauser
{
    public ProcessPauseResult Freeze(ProcessIdentity process)
    {
        journal.Add("freeze:" + process.Id.ToString(CultureInfo.InvariantCulture));
        return ProcessPauseResult.Done;
    }

    public ProcessPauseResult Unfreeze(ProcessIdentity process)
    {
        journal.Add("unfreeze:" + process.Id.ToString(CultureInfo.InvariantCulture));
        return ProcessPauseResult.Done;
    }
}

/// <summary>The administrator task, which does whatever it is asked.</summary>
internal sealed class JournalElevatedTask(List<string> journal) : IElevatedGameCloser
{
    public Task<ElevatedCloseAttempt> RunAsync(ElevatedCloseOperation operation, ProcessIdentity process, CancellationToken cancellationToken)
    {
        journal.Add("task:" + operation + ":" + process.Id.ToString(CultureInfo.InvariantCulture));
        return Task.FromResult(new ElevatedCloseAttempt(ElevatedCloseStatus.Finished, 0));
    }

    public Task<bool> WaitForExitAsync(ProcessIdentity process, TimeSpan timeout, CancellationToken cancellationToken) =>
        Task.FromResult(true);
}

/// <summary>One controller in the first slot, holding whatever the test says.</summary>
internal sealed class FakeGamepad : IGamepadReader
{
    public GamepadButtons Held { get; set; }

    public GamepadSample Read(int index) => index == 0 ? new GamepadSample(true, Held) : new GamepadSample(false, GamepadButtons.None);
}

internal sealed class JournalKeyboard(List<string> journal) : IKeyboardSender
{
    public int Send(IReadOnlyList<int> virtualKeys)
    {
        journal.Add("keys");
        return virtualKeys.Count * 2;
    }
}

internal sealed class NoPlaynite : IPlayniteGameSource, IGameProcessLookup
{
    public string? Read() => null;

    public string? NameOfProcess(int processId, DateTimeOffset startedNoLaterThan) => null;

    public IReadOnlyList<string> ExecutablePathsOf(string processName) => [];
}
