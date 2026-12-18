using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Application.Playnite;

/// <summary>Where the extension's file is read from (the app's data folder).</summary>
public interface IPlayniteGameSource
{
    /// <summary>The file's text, or null when there is none (the extension is not installed, or
    /// no game it knows is running) or it is too big or cannot be read. Never throws.</summary>
    string? Read();
}

/// <summary>What the resolver needs to know about running programs.</summary>
public interface IGameProcessLookup
{
    /// <summary>The name of process <paramref name="processId"/> when it is running and started
    /// no later than <paramref name="startedNoLaterThan"/> (the id may have been reused), else null.</summary>
    string? NameOfProcess(int processId, DateTimeOffset startedNoLaterThan);

    /// <summary>The executable paths of the programs called <paramref name="processName"/> that
    /// can be read (a program that runs as administrator usually cannot be).</summary>
    IReadOnlyList<string> ExecutablePathsOf(string processName);
}

/// <summary>What the Playnite record says about the running game.</summary>
/// <param name="ConfirmedProcessId">The reported process id when that process exists (see
/// <see cref="GameNameResolver.ConfirmedProcessId"/>); 0 otherwise.</param>
/// <param name="RecordedProcessId">The id as reported, confirmed or not; 0 when none.</param>
/// <param name="InstallDirectory">The game's install folder; empty when unknown.</param>
public sealed record PlayniteTargetHint(int ConfirmedProcessId, int RecordedProcessId, string InstallDirectory);

/// <summary>
/// Turns the name of a process into the name Playnite shows for the game
/// (docs/adr/0022-nome-do-jogo-pela-extensao-do-playnite.md). Without the extension, or when the
/// record is not about that program, the answer is simply "not known" and the caller keeps the
/// process name, as before. The name is for display only.
/// </summary>
public sealed class GameNameResolver
{
    private const string Area = "playnite";

    private readonly IPlayniteGameSource _source;
    private readonly IGameProcessLookup _processes;
    private readonly IDiagnosticLog _log;
    private readonly Dictionary<string, string> _known = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock _gate = new();

    public GameNameResolver(IPlayniteGameSource source, IGameProcessLookup processes, IDiagnosticLog? log = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(processes);

        _source = source;
        _processes = processes;
        _log = log ?? NullDiagnosticLog.Instance;
    }

    /// <summary>The game's name for <paramref name="processName"/>, or null when it is not known.
    /// A name found once is remembered, so it still works after the game is gone (the extension
    /// deletes its file when the game stops, and the closing alert is shown after that).</summary>
    public string? Resolve(string? processName)
    {
        string key = Normalize(processName);
        if (key.Length == 0)
        {
            return null;
        }

        string? fresh = Match(key);
        lock (_gate)
        {
            if (fresh is not null)
            {
                if (!_known.TryGetValue(key, out string? before) || !string.Equals(before, fresh, StringComparison.Ordinal))
                {
                    _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.GameNameResolved, "'" + key + "' is the game '" + fresh + "' in Playnite");
                }

                _known[key] = fresh;
                return fresh;
            }

            return _known.TryGetValue(key, out string? remembered) ? remembered : null;
        }
    }

    /// <summary>Remembers that the program <paramref name="processName"/> is the game <paramref name="gameName"/>, as
    /// Playnite said when it started it. For a game whose program cannot be read (a game of the Xbox store lives in
    /// WindowsApps) and whose name differs from the program's, which nothing else could link (D-CORTINA-FECHAR-SOZINHA).
    /// A name found from the record still wins.</summary>
    public void Remember(string? processName, string? gameName)
    {
        string key = Normalize(processName);
        if (key.Length == 0 || string.IsNullOrWhiteSpace(gameName))
        {
            return;
        }

        lock (_gate)
        {
            _known.TryAdd(key, gameName.Trim());
        }
    }

    /// <summary>The game's name when known, else the process name as given (for text shown to the person).</summary>
    public string Display(string? processName) => Resolve(processName) ?? processName ?? string.Empty;

    /// <summary>The process id the extension reported, only when that process exists and started
    /// no later than the record says (Playnite does not always report a valid one, and ids get
    /// reused). Null otherwise: the caller falls back to the process tree. Data only; nothing
    /// is done to the process here.</summary>
    public int? ConfirmedProcessId() => Confirm(ReadRecord());

    /// <summary>What the extension says about the game that is running, for finding it without
    /// the window in front (ROADMAP Q2a); null when there is no record. Data only.</summary>
    public PlayniteTargetHint? TargetHint()
    {
        PlayniteGameRecord? record = ReadRecord();
        return record is null ? null : new PlayniteTargetHint(Confirm(record) ?? 0, record.ProcessId, record.InstallDirectory);
    }

    private int? Confirm(PlayniteGameRecord? record)
    {
        if (record is null || record.ProcessId <= 0)
        {
            return null;
        }

        return _processes.NameOfProcess(record.ProcessId, record.StartedAt.AddMinutes(1)) is null ? null : record.ProcessId;
    }

    private PlayniteGameRecord? ReadRecord()
    {
        try
        {
            return PlayniteGameRecord.TryParse(_source.Read());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return null;
        }
    }

    private string? Match(string key)
    {
        PlayniteGameRecord? record = ReadRecord();

        if (record is null)
        {
            return null;
        }

        // "ALPHAResonant" for "ALPHA Resonant": the record may point at a store's program, and the
        // folder of a store game does not always match.
        if (string.Equals(LettersAndDigits(key), LettersAndDigits(record.Name), StringComparison.OrdinalIgnoreCase))
        {
            return record.Name;
        }

        if (record.ProcessId > 0
            && _processes.NameOfProcess(record.ProcessId, record.StartedAt.AddMinutes(1)) is { } running
            && string.Equals(Normalize(running), key, StringComparison.OrdinalIgnoreCase))
        {
            return record.Name;
        }

        if (record.InstallDirectory.Length == 0)
        {
            return null;
        }

        string folder = record.InstallDirectory.TrimEnd('\\', '/') + "\\";
        foreach (string path in _processes.ExecutablePathsOf(key))
        {
            if (path.StartsWith(folder, StringComparison.OrdinalIgnoreCase))
            {
                return record.Name;
            }
        }

        return null;
    }

    private static string LettersAndDigits(string text) => string.Concat(text.Where(char.IsLetterOrDigit));

    private static string Normalize(string? processName)
    {
        string name = (processName ?? string.Empty).Trim();
        return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
    }
}
