using System.Globalization;
using System.Text;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Session;

/// <summary>
/// The one line written at the end of a session (M19c, addendum of 2026-12-09 to ADR 0044):
/// device, profile, duration, whether the profile was applied and whether everything went back.
/// Fields come as <c>name=value;</c> so the diagnostic package (E43) reads them without parsing prose.
/// </summary>
public static class SessionSummary
{
    public const string Prefix = "session summary: ";

    public static string Format(SessionSnapshot snapshot, DateTimeOffset end, RestoreStatus restore, bool rebootDetected)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        int applied = 0;
        int failed = 0;
        foreach (CapturedModule module in snapshot.Modules)
        {
            if (module.ApplyState == ModuleApplyState.Applied)
            {
                applied++;
            }
            else if (module.ApplyState is ModuleApplyState.Failed or ModuleApplyState.RolledBack)
            {
                failed++;
            }
        }

        string appliedText = snapshot.State == SessionState.Applied && failed == 0
            ? "ok"
            : applied > 0 ? "partial" : "no";
        TimeSpan duration = end - snapshot.StreamStart;
        long seconds = duration < TimeSpan.Zero ? 0 : (long)duration.TotalSeconds;

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{Prefix}device={Clean(snapshot.ClientName)};profile={Clean(snapshot.ProfileId)};duration_s={seconds};applied={appliedText};modules_applied={applied};modules_failed={failed};reverted={Describe(restore)};reboot={(rebootDetected ? "yes" : "no")};");
    }

    private static string Describe(RestoreStatus status) => status switch
    {
        RestoreStatus.Restored => "ok",
        RestoreStatus.Incomplete => "incomplete",
        RestoreStatus.Failed => "failed",
        _ => "none",
    };

    /// <summary>A name can hold anything the user typed: separators and line breaks would break the line.</summary>
    private static string Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "-";
        }

        var text = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            text.Append(c is ';' or '=' || char.IsControl(c) ? '_' : c);
        }

        return text.ToString();
    }
}
