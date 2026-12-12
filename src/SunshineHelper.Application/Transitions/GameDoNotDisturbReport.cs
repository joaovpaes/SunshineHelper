using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.Transitions;

/// <summary>
/// Writes in the log whether Windows turns "do not disturb" on by itself while a game runs (E25c, addendum E25 of
/// docs/adr/0034-transicoes-sem-windows.md). There is no official way for an app to set it, so nothing is changed.
/// </summary>
public sealed class GameDoNotDisturbReport
{
    private const string LogArea = "dnd";

    private readonly IGameDoNotDisturbSource _source;
    private readonly IDiagnosticLog _log;

    public GameDoNotDisturbReport(IGameDoNotDisturbSource source, IDiagnosticLog log)
    {
        _source = source;
        _log = log;
    }

    public void Write()
    {
        string state = GameDoNotDisturbRule.Read(_source.ReadRecord()) switch
        {
            GameDoNotDisturbState.On => "on",
            GameDoNotDisturbState.OnByDefault => "on (Windows default)",
            GameDoNotDisturbState.Off => "off",
            _ => "unknown",
        };

        _log.Write(
            DiagnosticLevel.Info,
            LogArea,
            DiagnosticEvents.GameDoNotDisturbRead,
            $"do not disturb: the Windows rule 'when playing a game' is {state}");
    }
}
