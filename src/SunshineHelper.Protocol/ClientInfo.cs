namespace SunshineHelper.Protocol;

/// <summary>What the connecting client asked for, straight from the
/// <c>SUNSHINE_CLIENT_*</c> variables the auxiliary reads (docs/historico/fase0-resultados.md).
/// Every field is optional — an older Sunshine, or a client that omits something, still
/// produces a valid message.</summary>
public sealed record ClientInfo
{
    public string? Name { get; init; }

    public int? Width { get; init; }

    public int? Height { get; init; }

    public int? Fps { get; init; }

    public bool? Hdr { get; init; }

    /// <summary><c>SUNSHINE_APP_NAME</c>: the Sunshine app being streamed, so the app can tell the Playnite stream from
    /// Desktop (PV14). Not a client value, but it travels with them; an older Trigger leaves it out.</summary>
    public string? App { get; init; }
}
