namespace SunshineHelper.Domain.Settings;

/// <summary>
/// The Playnite extension that tells the app the name of the game that is running
/// (docs/adr/0022-nome-do-jogo-pela-extensao-do-playnite.md). Optional in the file: a file
/// without the section means no folder chosen yet, and nothing changes in how the app works.
/// </summary>
public sealed record PlayniteSettings
{
    /// <summary>Playnite's data folder (the one with <c>config.json</c> and <c>library</c>): in
    /// the installed version <c>%AppData%\Playnite</c>, in the portable one the program's own
    /// folder. Null until the person installs the extension from the General screen.</summary>
    public string? Folder { get; init; }
}
