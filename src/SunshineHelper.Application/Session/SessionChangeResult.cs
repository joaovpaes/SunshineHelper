namespace SunshineHelper.Application.Session;

public enum SessionChangeStatus
{
    /// <summary>The new environment was put in place, possibly with warnings in
    /// <see cref="SessionChangeResult.Problems"/> for modules that could not follow.</summary>
    Changed,

    /// <summary>Nothing was touched: there is no session in progress, it is another
    /// session than the one the caller meant, it is not fully applied, or the snapshot
    /// could not be written before the first change.</summary>
    Refused,
}

/// <summary>The outcome of changing the environment in the middle of a session
/// (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md).</summary>
public sealed record SessionChangeResult
{
    public required SessionChangeStatus Status { get; init; }

    /// <summary>Why the change was refused; null when it went ahead.</summary>
    public string? ErrorMessage { get; init; }

    public required TimeSpan Elapsed { get; init; }

    /// <summary>What went wrong along the way without stopping the session, with the
    /// technical detail: for the log, never for the screen.</summary>
    public IReadOnlyList<string> Problems { get; init; } = [];

    /// <summary>The same, in words for the person using the app.</summary>
    public IReadOnlyList<UserNotice> Notices { get; init; } = [];
}
