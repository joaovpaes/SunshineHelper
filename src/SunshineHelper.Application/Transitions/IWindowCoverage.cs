namespace SunshineHelper.Application.Transitions;

/// <summary>What the curtain reads of a window. Read-only.</summary>
public interface IWindowCoverage
{
    /// <summary>Whether the window fills the screen it is on.</summary>
    bool CoversItsMonitor(nint window);

    /// <summary>Whether the window is a standard question box of Windows (Playnite's safe-mode question is one).</summary>
    bool IsQuestion(nint window);
}
