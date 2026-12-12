namespace SunshineHelper.Domain.Settings;

/// <summary>What the connection curtain's card is made of (docs/adr/0060-identidade-visual-icone-e-cartoes-da-cortina.md).</summary>
public enum CurtainCardKind
{
    /// <summary>One of <see cref="ProfileCurtainSettings.IconIds"/> over a colour.</summary>
    Icon,

    /// <summary>A picture the user chose; the app keeps only its own reduced copy.</summary>
    Image,
}

/// <summary>The curtain of one profile: whether it shows and which card the connection curtain draws.</summary>
public sealed record ProfileCurtainSettings
{
    public const string DefaultIconId = "tv";

    public const string DefaultColorHex = "#107C10";

    /// <summary>The six icons of the card.</summary>
    public static IReadOnlyList<string> IconIds { get; } = [DefaultIconId, "phone", "laptop", "pc", "controller", "monitor"];

    /// <summary>False: this profile's device gets no curtain at all.</summary>
    public bool Show { get; init; } = true;

    public CurtainCardKind Kind { get; init; } = CurtainCardKind.Icon;

    public string IconId { get; init; } = DefaultIconId;

    /// <summary><c>#RRGGBB</c>.</summary>
    public string ColorHex { get; init; } = DefaultColorHex;

    /// <summary>File name (never a path) of the reduced copy in the app's data folder; required when
    /// <see cref="Kind"/> is <see cref="CurtainCardKind.Image"/>.</summary>
    public string? ImageFile { get; init; }
}
