using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Application.Overlay;

/// <summary>The kind of the line under the list, which sets its color.</summary>
public enum OverlayNoteKind
{
    None,
    Info,
    Ok,
    Warn,
}

/// <summary>What the overlay shows besides the menu: the status line, the note, and the name of
/// the profile in use (with whether it was adjusted by hand) for the Adjust screen, and the two chips
/// of the home screen: the game is frozen, and Playnite was muted by this app. <paramref name="NowPlaying"/>
/// is the card of the open game (E27a); null hides it. <paramref name="FrozenProcess"/> is the game this app froze,
/// for its line on the Windows screen (E19f).</summary>
public sealed record OverlayView(
    string StatusText,
    bool StatusIdle,
    string? Note,
    OverlayNoteKind NoteKind,
    bool Busy,
    string? ActiveProfileName = null,
    bool Adjusted = false,
    bool GameFrozen = false,
    bool PlayniteMuted = false,
    OverlayNowPlaying? NowPlaying = null,
    ProcessIdentity? FrozenProcess = null);

/// <summary>A read-only look at the overlay for the <c>--ui-test</c> mode: the screen on show, the
/// selected row of the home screen, whether the "Restore now?" question is up, and the note.</summary>
public sealed record OverlayProbe(
    Controller.OverlayScreen Screen,
    Controller.OverlayItem? Selected,
    bool Confirming,
    string? Note,
    OverlayNoteKind NoteKind);
