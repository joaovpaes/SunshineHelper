using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Pause;

/// <summary>Where the game to pause was found (goes to the log and to the line of each opening of the overlay).</summary>
public static class PauseTargetSources
{
    /// <summary>The process id the Playnite extension reported.</summary>
    public const string Extension = "extension";

    /// <summary>The programs in the game's install folder, or started by the game's process.</summary>
    public const string Tree = "tree";

    /// <summary>The window in front when the overlay opened (how it always worked).</summary>
    public const string Front = "front";
}

/// <summary>What <see cref="PauseTargetResolver"/> decided when Playnite knows the game.</summary>
/// <param name="Game">The program to pause; null when <paramref name="Refused"/> says why not.</param>
/// <param name="Refused">Why nothing is paused (protection, or more than one candidate).</param>
/// <param name="Source">One of <see cref="PauseTargetSources"/>.</param>
/// <param name="Prepared">Found while the overlay combo was held and only checked when it opened (PV2).</param>
public sealed record PauseTargetResult(GameCandidate? Game, PauseOutcome? Refused, string Source, bool Prepared = false);

/// <summary>
/// Finds the game to pause from what Playnite says about it, so the app does not depend on which
/// window is in front (docs/adr/0029-overlay-congela-antes-de-aparecer.md, ROADMAP Q2a). Order: the process id
/// the extension reported when it has a window (or runs as administrator), then the programs in the
/// install folder or started by that process (exactly one with a window; more than one is ambiguous,
/// never a guess), then the reported program without a window (F-12). Null means Playnite
/// does not know the game and the caller falls back to the window in front.
/// </summary>
/// <remarks>A game found this way may have been open before the stream began (that is the point:
/// the person started it from Playnite), so only that protection is skipped. Windows, Sunshine,
/// this app, the launcher, the user's list and known anti-cheat programs are still refused.</remarks>
public sealed class PauseTargetResolver
{
    /// <summary>How long a game found while the combo was held stays good: the longest hold plus some margin.</summary>
    public static readonly TimeSpan PreparedFor = TimeSpan.FromSeconds(5);

    private readonly GameNameResolver _names;
    private readonly IGameProcessSearch _search;
    private readonly TimeProvider _time;

    /// <summary>What <see cref="Prepare"/> found; read and replaced from different threads, so swapped whole.</summary>
    private Prepared? _prepared;

    private sealed record Prepared(PlayniteTargetHint Hint, PauseTargetResult Result, DateTimeOffset At);

    public PauseTargetResolver(GameNameResolver names, IGameProcessSearch search, TimeProvider? time = null)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(search);

        _names = names;
        _search = search;
        _time = time ?? TimeProvider.System;
    }

    /// <summary>
    /// PV2 (D-OVERLAY-PRIMEIRA-ABERTURA, switch <c>overlay.prepareWhileHeld</c>): finds the game while the overlay
    /// combo is held, so the opening only checks it (<see cref="Resolve(AppSettings, bool)"/> with
    /// <c>usePrepared</c>). Only a game that may be paused is kept; a refusal is decided again at the opening.
    /// </summary>
    public void Prepare(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        PlayniteTargetHint? hint = _names.TargetHint();
        PauseTargetResult? result = hint is null ? null : Resolve(hint, settings);
        Interlocked.Exchange(ref _prepared, result?.Game is null ? null : new Prepared(hint!, result, _time.GetUtcNow()));
    }

    /// <summary>The combo was let go before it fired: what <see cref="Prepare"/> found is dropped.</summary>
    public void Forget() => Interlocked.Exchange(ref _prepared, null);

    /// <summary>Keeps the name Playnite gave a game for its program (see <see cref="GameNameResolver.Remember"/>).</summary>
    public void RememberName(string processName, string gameName) => _names.Remember(processName, gameName);

    /// <summary>The target Playnite points at, or null when it does not know the game.</summary>
    /// <param name="settings">The settings in effect.</param>
    /// <param name="usePrepared">Only the opening of the overlay: takes what <see cref="Prepare"/> found when it is
    /// recent, Playnite still says the same and the program is still the same one with a window (or as
    /// administrator); otherwise searches again, as before.</param>
    public PauseTargetResult? Resolve(AppSettings settings, bool usePrepared = false)
    {
        ArgumentNullException.ThrowIfNull(settings);

        Prepared? prepared = usePrepared ? Interlocked.Exchange(ref _prepared, null) : null;
        PlayniteTargetHint? hint = _names.TargetHint();
        if (hint is null)
        {
            return null;
        }

        return Confirmed(prepared, hint) ?? Resolve(hint, settings);
    }

    private PauseTargetResult? Confirmed(Prepared? prepared, PlayniteTargetHint hint)
    {
        if (prepared is null || prepared.Hint != hint || _time.GetUtcNow() - prepared.At > PreparedFor
            || prepared.Result.Game is not { } game)
        {
            return null;
        }

        FoundProcess? now = _search.Find(game.Process.Id);
        return now is not null && now.Process == game.Process && (now.Window != 0 || now.Elevated)
            ? prepared.Result with { Game = new GameCandidate(now.Process, now.Window, now.Elevated), Prepared = true }
            : null;
    }

    private PauseTargetResult? Resolve(PlayniteTargetHint hint, AppSettings settings)
    {
        FoundProcess? reported = hint.ConfirmedProcessId > 0 ? _search.Find(hint.ConfirmedProcessId) : null;
        if (reported is not null && (reported.Window != 0 || reported.Elevated))
        {
            return Judge(reported, settings, PauseTargetSources.Extension);
        }

        // No window on the reported program: it may be only the starter of the game
        // (a windowless 'game-launcher' starts 'game-shipping', which owns the window; F-12). Look for the one
        // with the window; when there is none, keep the reported program, as before.
        PauseTargetResult? fromTree = FromTree(hint, settings);
        return fromTree is null && reported is not null
            ? Judge(reported, settings, PauseTargetSources.Extension)
            : fromTree;
    }

    private PauseTargetResult? FromTree(PlayniteTargetHint hint, AppSettings settings)
    {
        var candidates = new List<FoundProcess>();
        if (hint.InstallDirectory.Length > 0)
        {
            AddNew(candidates, _search.WindowedInFolder(hint.InstallDirectory));
        }

        if (hint.RecordedProcessId > 0)
        {
            AddNew(candidates, _search.WindowedDescendantsOf(hint.RecordedProcessId));
        }

        List<FoundProcess> allowed = [.. candidates.Where(candidate => Refusal(candidate.Process.Name, settings) is null)];
        return allowed.Count switch
        {
            0 => null,
            1 => Found(allowed[0], PauseTargetSources.Tree),
            _ => new PauseTargetResult(null, new PauseOutcome(PauseResult.AmbiguousTarget), PauseTargetSources.Tree),
        };
    }

    /// <summary>The launcher programs (<c>launcher.processNames</c>) running now; empty when none
    /// is named or none runs (ROADMAP Q3b).</summary>
    public IReadOnlyList<FoundProcess> RunningLaunchers(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return settings.Launcher.ProcessNames.Count == 0 ? [] : _search.ByName(settings.Launcher.ProcessNames);
    }

    /// <summary>Why <paramref name="processName"/> may not be paused, or null when it may (the
    /// start time is not looked at here).</summary>
    private static string? Refusal(string processName, AppSettings settings)
    {
        if (AntiCheatProcesses.Contains(processName))
        {
            return "anti-cheat";
        }

        CloseGameProtectionReason reason = CloseGameProtection.CheckName(processName, settings);
        return reason switch
        {
            CloseGameProtectionReason.None => null,
            CloseGameProtectionReason.Launcher => "the launcher",
            _ => GamePauseService.Describe(reason),
        };
    }

    private static PauseTargetResult Judge(FoundProcess process, AppSettings settings, string source) =>
        Refusal(process.Process.Name, settings) is { } why
            ? new PauseTargetResult(null, new PauseOutcome(PauseResult.Protected, why), source)
            : Found(process, source);

    private static PauseTargetResult Found(FoundProcess process, string source) =>
        new(new GameCandidate(process.Process, process.Window, process.Elevated), null, source);

    private static void AddNew(List<FoundProcess> into, IReadOnlyList<FoundProcess> more)
    {
        foreach (FoundProcess process in more)
        {
            if (!into.Exists(known => known.Process.Id == process.Process.Id))
            {
                into.Add(process);
            }
        }
    }
}
