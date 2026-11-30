using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Infrastructure.CloseGame;

/// <summary>This app's own process as the administrator task sees it: the start time comes from the
/// same process list the task's answer is checked against, to the exact 100 ns
/// (docs/adr/0017-fechar-jogo-de-administrador.md, section 7).</summary>
public static class OwnProcess
{
    /// <summary>PID, name and start time of this process; null when the list cannot be read.</summary>
    public static ProcessIdentity? Identity() => SystemProcessList.Find(Environment.ProcessId)?.ToIdentity();
}
