namespace SunshineHelper.Application.CloseGame;

/// <summary>Which program the scheduled task runs
/// (docs/adr/0061-auxiliar-elevado-separado-do-trigger.md, section 2).</summary>
public enum ElevatedCloseTaskTarget
{
    /// <summary>The auxiliary in the protected install folder; the only one the app uses.</summary>
    Current,

    /// <summary>The Trigger that older versions copied to the protected folder.</summary>
    Legacy,

    /// <summary>Anything else, or an action that could not be read.</summary>
    Other,
}

/// <summary>Classifies the program of the scheduled task.</summary>
public static class ElevatedCloseTaskTargets
{
    /// <summary>Compares the task's program (quoted or not) with the two known copies. The text must
    /// be the full path itself: nothing is resolved or normalized, so any other spelling is
    /// <see cref="ElevatedCloseTaskTarget.Other"/>.</summary>
    public static ElevatedCloseTaskTarget Classify(string? actionPath, string installedPath, string legacyPath)
    {
        string? path = actionPath?.Trim().Trim('"');
        if (string.Equals(path, installedPath, StringComparison.OrdinalIgnoreCase))
        {
            return ElevatedCloseTaskTarget.Current;
        }

        return string.Equals(path, legacyPath, StringComparison.OrdinalIgnoreCase)
            ? ElevatedCloseTaskTarget.Legacy
            : ElevatedCloseTaskTarget.Other;
    }
}
