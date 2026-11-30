using System.Globalization;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Controller;

/// <summary>How a <see cref="ProfileSaveEdit"/> ended.</summary>
public enum ProfileSaveOutcome
{
    /// <summary>Not run yet.</summary>
    NotRun,

    /// <summary>The profile was changed in the settings returned.</summary>
    Saved,

    /// <summary>The profile is not in the settings any more.</summary>
    ProfileGone,

    /// <summary>The profile already asks for what is in use.</summary>
    NothingToSave,
}

/// <summary>
/// The settings edit behind "Save to profile" (docs/adr/0023-salvar-no-perfil-pelo-overlay.md).
/// It reads the profile from the settings it is given, at the moment of saving, and works out again
/// what differs: so a profile edited in the meantime (from the app's Profiles screen) is never
/// overwritten with old values, and only the items that differ are touched. When there is nothing
/// to write the settings come back unchanged and <see cref="Outcome"/> says why.
/// </summary>
public sealed class ProfileSaveEdit
{
    private readonly string _profileId;
    private readonly ClientRequest? _client;
    private readonly DesiredEnvironment _inUse;

    public ProfileSaveEdit(string profileId, ClientRequest? client, DesiredEnvironment inUse)
    {
        ArgumentException.ThrowIfNullOrEmpty(profileId);
        ArgumentNullException.ThrowIfNull(inUse);

        _profileId = profileId;
        _client = client;
        _inUse = inUse;
    }

    public ProfileSaveOutcome Outcome { get; private set; }

    /// <summary>What was (or would have been) written; null when the profile was not found.</summary>
    public ProfileSavePlan? Plan { get; private set; }

    /// <summary>The edit itself, to give to the settings update.</summary>
    public AppSettings Apply(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        int index = -1;
        for (int i = 0; i < settings.Profiles.Count; i++)
        {
            if (string.Equals(settings.Profiles[i].Id, _profileId, StringComparison.Ordinal))
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            Outcome = ProfileSaveOutcome.ProfileGone;
            return settings;
        }

        Plan = ProfileSaveRule.Build(settings.Profiles[index], _client, _inUse);
        if (!Plan.HasChanges)
        {
            Outcome = ProfileSaveOutcome.NothingToSave;
            return settings;
        }

        var profiles = settings.Profiles.ToList();
        profiles[index] = Plan.Profile;
        Outcome = ProfileSaveOutcome.Saved;
        return settings with { Profiles = profiles };
    }

    /// <summary>The line for the log, e.g. <c>resolution 2560x1440, hdr off</c>. No window title,
    /// no client name: only the values.</summary>
    public string Describe()
    {
        if (Plan is not { } plan)
        {
            return string.Empty;
        }

        var parts = new List<string>(3);
        if (plan.ResolutionChange is { } resolution)
        {
            string value = resolution.To.Mode == ProfileValueMode.Fixed && resolution.To.FixedValue is { } size
                ? string.Create(CultureInfo.InvariantCulture, $"{size.Width}x{size.Height}")
                : "original";
            parts.Add("resolution " + value);
        }

        if (plan.HdrChange is { } hdr)
        {
            string value = hdr.To.Mode != ProfileValueMode.Fixed ? "original" : hdr.To.FixedValue ? "on" : "off";
            parts.Add("hdr " + value);
        }

        if (plan.FpsChange is { } fps)
        {
            string value = fps.To.Mode == ProfileValueMode.Fixed
                ? fps.To.FixedValue.ToString(CultureInfo.InvariantCulture)
                : "original";
            parts.Add("fps " + value);
        }

        return string.Join(", ", parts);
    }
}
