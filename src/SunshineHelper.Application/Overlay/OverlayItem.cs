namespace SunshineHelper.Application.Overlay;

/// <summary>The quick actions of the overlay, in the order they are drawn: the ones of the home screen first,
/// then the ones of the Problem tab (I30, addendum of docs/adr/0015-overlay-pelo-controle.md). The other screens are tabs (<see cref="OverlayScreen"/>), reached with LB and RB.</summary>
public enum OverlayItem
{
    /// <summary>RTSS is closed and the profile caps the frame rate (E27b): the warning, first in the list and
    /// only drawn while there is something to say.</summary>
    OpenRtss,

    /// <summary>Bring Playnite to the front, the game kept frozen (E19c-1); behind a release switch.</summary>
    BackToPlaynite,

    /// <summary>Close the game from the overlay, after a question (E19c-2); behind a release switch.</summary>
    CloseGame,

    /// <summary>Close the game and Playnite so that the stream ends, after a question (I43a); only drawn with its release
    /// switch on, and greyed out when the stream did not start through the launch-wait gate.</summary>
    EndSession,

    /// <summary>Put the screen back to how it was before the stream, now, with the stream going on.</summary>
    Restore,

    /// <summary>Show Windows for a while, to fix an error, after a question (CE5, ADR 0070); only drawn with its release switch on,
    /// in a stream started through the launch-wait gate.</summary>
    DesktopMode,

    /// <summary>Make a diagnostic package, without leaving the stream (ADR 0038).</summary>
    Package,

    /// <summary>Keep the evidence of a problem (T3, ADR 0037); only drawn with its release switch on.</summary>
    MarkProblem,
}
