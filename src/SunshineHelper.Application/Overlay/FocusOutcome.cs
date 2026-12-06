namespace SunshineHelper.Application.Overlay;

/// <summary>How a window got the focus, or that it did not.</summary>
public enum FocusOutcome
{
    /// <summary>Windows kept another window in front.</summary>
    Refused,

    /// <summary>The window was already in front.</summary>
    AlreadyInFront,

    /// <summary>Windows accepted the first plain request.</summary>
    Direct,

    /// <summary>Accepted after the app sent a key that no program uses (Windows lets the
    /// program that sent the last input change the focus).</summary>
    AfterInput,

    /// <summary>Accepted after the app joined the input of the window in front for a moment.</summary>
    AttachedInput,

    /// <summary>Windows moved the focus a moment after the requests, when the app had already
    /// looked once (the window in front answers first).</summary>
    Delayed,
}
