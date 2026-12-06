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
/// the profile in use (with whether it was adjusted by hand) for the Adjust screen.</summary>
public sealed record OverlayView(
    string StatusText,
    bool StatusIdle,
    string? Note,
    OverlayNoteKind NoteKind,
    bool Busy,
    string? ActiveProfileName = null,
    bool Adjusted = false);
