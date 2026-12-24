using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.CloseGame;

/// <summary>Ends a game that does not run as administrator, with the programs it started when none of them must stay.</summary>
internal static class GameEnding
{
    /// <param name="alone">Leave the programs it started, whatever they are.</param>
    /// <returns>True when the game is gone.</returns>
    public static async Task<bool> EndAsync(
        IGameWindowController windows,
        IProcessController processes,
        ProcessIdentity process,
        AppSettings settings,
        IDiagnosticLog log,
        bool alone,
        CancellationToken cancellationToken)
    {
        if (!alone && windows.GetDescendants(process).FirstOrDefault(child => CloseGameProtection.CheckName(child.Name, settings) != CloseGameProtectionReason.None) is { } kept)
        {
            alone = true;
            log.Write(DiagnosticLevel.Warning, "closeGame", DiagnosticEvents.CloseProtected, "'" + process.Name + "' started the protected program '" + kept.Name + "'; ending only the game itself");
        }

        return alone
            ? await windows.KillProcessAsync(process, cancellationToken).ConfigureAwait(false)
            : await processes.KillTreeAsync(process, cancellationToken).ConfigureAwait(false);
    }
}
