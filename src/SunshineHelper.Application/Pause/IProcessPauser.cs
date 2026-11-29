using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Application.Pause;

/// <summary>How freezing or unfreezing a process went.</summary>
public enum ProcessPauseResult
{
    /// <summary>Done.</summary>
    Done,

    /// <summary>The process is gone, or the PID now belongs to another process.</summary>
    Gone,

    /// <summary>Windows refused (a program running as administrator, or a protected one such as
    /// some anti-cheat).</summary>
    Denied,

    /// <summary>Anything else went wrong.</summary>
    Failed,
}

/// <summary>
/// Freezes and unfreezes every thread of one process (the Windows one is in Infrastructure),
/// kept behind an interface so the rules of the pause are tested without Windows
/// (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md). Both methods first confirm that
/// <see cref="ProcessIdentity"/> still names the same process (same PID and start time) and do
/// nothing otherwise.
/// </summary>
public interface IProcessPauser
{
    /// <summary>Freezes every thread of the process.</summary>
    ProcessPauseResult Freeze(ProcessIdentity process);

    /// <summary>Unfreezes the process.</summary>
    ProcessPauseResult Unfreeze(ProcessIdentity process);
}
