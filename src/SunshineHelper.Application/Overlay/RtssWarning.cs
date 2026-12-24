namespace SunshineHelper.Application.Overlay;

/// <summary>What the home screen says about RTSS (E27b).</summary>
public enum RtssWarning
{
    /// <summary>Nothing to say: RTSS is open, or the profile does not cap the frame rate.</summary>
    None,

    /// <summary>RTSS is closed and the overlay can start it.</summary>
    CanOpen,

    /// <summary>RTSS is closed and there is no way to start it without administrator.</summary>
    CannotOpen,
}
