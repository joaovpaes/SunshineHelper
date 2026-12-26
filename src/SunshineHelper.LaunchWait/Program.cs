using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Infrastructure.Diagnostics;
using SunshineHelper.Infrastructure.Launcher;

// SunshineHelper.LaunchWait: the command of a Sunshine app, in place of the program itself
// (docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md).
//   SunshineHelper.LaunchWait.exe "<path>\Playnite.FullscreenApp.exe" [arguments of the program]
// Sunshine ends the stream when this process exits. It always exits 0.

// Disposed on the way out: the queue is written before the process ends.
using var log = new FileDiagnosticLog(FileDiagnosticLog.DefaultPath);
try
{
    if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]))
    {
        log.Write(DiagnosticLevel.Error, "launchWait", DiagnosticEvents.LaunchNoProgram, "ending: failed to start (no program given)");
        return 0;
    }

    using var target = new WindowsLaunchWaitTarget(args[0], args[1..]);
    // Only the fullscreen Playnite is ever reopened (P7); any other program just gets the plain gate.
    bool playnite = target.Name.Equals("Playnite.FullscreenApp.exe", StringComparison.OrdinalIgnoreCase);
    IPlayniteRestartProbe? restart = playnite
        ? new WindowsPlayniteRestartProbe(args[0], WindowsPlayniteRestartProbe.DefaultGameRecordPath, WindowsPlayniteRestartProbe.DefaultDesktopMarkPath)
        : null;
    IPlayniteSafeStart? safeStart = playnite
        ? new WindowsPlayniteSafeStart(args[0], WindowsPlayniteSafeStart.DefaultAppDataFolder)
        : null;
    using LaunchWaitRelease? release = playnite ? LaunchWaitRelease.TryCreate() : null;
    IStreamGroupReport? group = playnite ? new WindowsStreamGroupReport(StreamGroupFile.DefaultPath) : null;
    await new LaunchWaitService(target, log, TimeProvider.System, Task.Delay, restart, safeStart, release, group)
        .RunAsync(CancellationToken.None)
        .ConfigureAwait(false);
}
catch (Exception ex)
{
    // The edge of the program: whatever happens, record it and let Sunshine carry on.
    log.Write(DiagnosticLevel.Error, "launchWait", DiagnosticEvents.LaunchUnexpected, $"ending: unexpected {ex.GetType().Name}: {ex.Message}");
}

return 0;
