namespace SunshineHelper.Application.Session;

/// <summary>Which of the four notification-area icons to show (ADR 0060, decision 1).</summary>
public enum TrayState
{
    /// <summary>Nothing to report: no stream, no warning.</summary>
    Normal,

    /// <summary>A session is on.</summary>
    Streaming,

    /// <summary>There is a warning on the dashboard (a module not applied, a Trigger missing, a startup problem).</summary>
    Attention,

    /// <summary>A revert failed or the snapshot cannot be read: the PC may still be modified.</summary>
    Error,
}

public static class TrayStates
{
    /// <summary>Error wins over attention, attention over streaming; it goes back to normal when the cause is gone.</summary>
    public static TrayState From(SessionStatus status, bool hasWarnings)
    {
        if (status.Kind == SessionStatusKind.NeedsAttention)
        {
            return TrayState.Error;
        }

        if (hasWarnings || status.NotAppliedModules.Count > 0)
        {
            return TrayState.Attention;
        }

        return status.Kind == SessionStatusKind.Active ? TrayState.Streaming : TrayState.Normal;
    }
}
