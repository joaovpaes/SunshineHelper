using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.Transitions;

public enum CurtainStepState
{
    Pending,
    Running,
    Done,
}

/// <summary>The short lines under the progress bar (screens 35, 37 and 40 of the prototype).</summary>
public enum CurtainStepText
{
    Resolution,
    HdrOn,
    HdrOff,
    FpsLimit,
    PlayniteFullScreen,
    PlayniteBehind,
    LauncherInBackground,
    WaitingGameWindow,
    GameInFront,
    CloseRequested,
    GameClosed,
    PlayniteInFront,
    ClosingGame,
    ClosingPlaynite,
    PlayniteClosed,

    /// <summary>With the name of <see cref="CurtainView.HeldBy"/>.</summary>
    ClosingLeftover,
    LeftoversClosed,
    EndingStream,
}

/// <param name="Argument">The value some lines show: the resolution, the FPS or the launcher's name.</param>
public sealed record CurtainStepView(CurtainStepText Text, CurtainStepState State, string? Argument = null);

/// <summary>The device's card of the connection curtain, from the profile (docs/adr/0060).</summary>
/// <param name="IconId">One of <see cref="Domain.Settings.ProfileCurtainSettings.IconIds"/>.</param>
/// <param name="ColorId">One of the theme's card colours, from 1.</param>
/// <param name="ImagePath">The picture the user chose; null draws the icon over the colour.</param>
public sealed record CurtainCard(string IconId, int ColorId, string? ImagePath);

/// <summary>
/// What the curtain draws (E23, docs/adr/0034-transicoes-sem-windows.md): data only, the window writes the texts in the
/// app's language.
/// </summary>
/// <param name="Device">The device the stream goes to.</param>
/// <param name="Profile">The profile being applied (connection only).</param>
/// <param name="Game">The game's name (null when unknown).</param>
/// <param name="Source">Where the game comes from (Steam, EA…), as Playnite says it.</param>
/// <param name="Cover">The picture of the game's card; null draws the generated one.</param>
/// <param name="Card">The device's card (connection and end of the session); null draws the default one.</param>
/// <param name="Attention">The store that keeps coming to the front: the curtain asks about it (A or B).</param>
/// <param name="AboutGame">The game, or what keeps the stream open, does not leave: the curtain asks what to do (A or B).</param>
/// <param name="Exit">Where B leads, alone or in the question about a store; null while there is no way out (CE2).</param>
/// <param name="HeldBy">What keeps the stream open when the session ends; null when nothing does, or nobody knows (CE3).</param>
public sealed record CurtainView(
    CurtainKind Kind,
    string Device,
    string? Profile,
    string? Game,
    string? Source,
    IReadOnlyList<CurtainStepView> Steps,
    CurtainLauncher? Attention = null,
    CurtainCover? Cover = null,
    CurtainCard? Card = null,
    GameQuestion? AboutGame = null,
    CurtainExit? Exit = null,
    LiveHolder? HeldBy = null);
