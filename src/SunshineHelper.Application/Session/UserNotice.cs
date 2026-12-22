using System.Globalization;

namespace SunshineHelper.Application.Session;

/// <summary>A message for the person using the app: a key in the language files, never the
/// technical detail, which goes to the log only (docs/regras/mensagens-ao-usuario.md).</summary>
/// <param name="ModuleId">When set, the module's everyday name fills <c>{0}</c>, before
/// <paramref name="Args"/>.</param>
public sealed record UserNotice(string Key, string? ModuleId = null, params string[] Args)
{
    public const string NotChanged = "Notice.NotChanged";
    public const string ChangeStuck = "Notice.ChangeStuck";
    public const string NotRestored = "Notice.NotRestored";
    public const string PartlyRestored = "Notice.PartlyRestored";
    public const string ChangeIncomplete = "Notice.ChangeIncomplete";
    public const string StartFailed = "Notice.StartFailed";
    public const string StartFailedNotRestored = "Notice.StartFailedNotRestored";
    public const string ChangeNotRecorded = "Notice.ChangeNotRecorded";
    public const string RecordUnreadable = "Notice.RecordUnreadable";
    public const string RecordNotDeleted = "Notice.RecordNotDeleted";
    public const string SettingsInvalid = "Notice.Settings.Invalid";
    public const string SettingsUnreadable = "Notice.Settings.Unreadable";
    public const string DisplayUnsupported = "Notice.Display.Unsupported";
    public const string DisplayRefused = "Notice.Display.Refused";
    public const string HdrUnsupported = "Notice.Hdr.Unsupported";
    public const string HdrRefused = "Notice.Hdr.Refused";
    public const string FpsNoRtss = "Notice.Fps.NoRtss";
    public const string FpsNoPermission = "Notice.Fps.NoPermission";
    public const string FpsRefused = "Notice.Fps.Refused";

    /// <summary>The notices as one paragraph, in the language of <paramref name="text"/>.</summary>
    public static string Join(IEnumerable<UserNotice> notices, Func<string, string> text)
    {
        ArgumentNullException.ThrowIfNull(notices);
        ArgumentNullException.ThrowIfNull(text);

        return string.Join(" ", notices.Select(notice => notice.Render(text)));
    }

    public string Render(Func<string, string> text)
    {
        ArgumentNullException.ThrowIfNull(text);

        object[] values = ModuleId is null ? [.. Args] : [text("Notice.Module." + ModuleId), .. Args];
        return string.Format(CultureInfo.CurrentCulture, text(Key), values);
    }
}
