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
}

/// <param name="Argument">The value some lines show: the resolution, the FPS or the launcher's name.</param>
public sealed record CurtainStepView(CurtainStepText Text, CurtainStepState State, string? Argument = null);

/// <summary>
/// What the curtain draws (E23, docs/adr/0034-transicoes-sem-windows.md): data only, the window writes the texts in the
/// app's language.
/// </summary>
/// <param name="Device">The device the stream goes to.</param>
/// <param name="Profile">The profile being applied (connection only).</param>
/// <param name="Game">The game's name (null when unknown).</param>
/// <param name="Source">Where the game comes from (Steam, EA…), as Playnite says it.</param>
/// <param name="Cover">The picture of the game's card; null draws the generated one.</param>
/// <param name="Attention">The store that keeps coming to the front: the curtain asks about it (A or B).</param>
public sealed record CurtainView(
    CurtainKind Kind,
    string Device,
    string? Profile,
    string? Game,
    string? Source,
    IReadOnlyList<CurtainStepView> Steps,
    CurtainLauncher? Attention = null,
    CurtainCover? Cover = null);
