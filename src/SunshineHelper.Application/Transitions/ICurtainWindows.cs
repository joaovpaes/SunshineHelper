using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Transitions;

/// <summary>What the curtain does to other programs' windows. It never closes one.</summary>
public interface ICurtainWindows
{
    /// <summary>Asks without waiting for the program; false when Windows refuses (a program run as administrator).</summary>
    bool Minimize(nint window);

    /// <summary>Brings back a minimized window and puts it in front, away from the caller's thread like
    /// <see cref="FocusAsync"/>; false when Windows refuses or it is gone.</summary>
    Task<bool> RestoreAsync(nint window);

    /// <summary>Puts the main window of <paramref name="process"/> in front, with the overlay's ways of getting past
    /// Windows refusing a background app (ADR 0034: the simple request is not enough). Away from the caller's thread: a
    /// refused request takes ~0.3 s, and the curtain would stop moving at each one.</summary>
    Task<bool> FocusAsync(ProcessIdentity process);
}
