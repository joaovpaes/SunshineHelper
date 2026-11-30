using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Domain.Session;

/// <summary>One item of a profile that a save changes: what the profile had and what it gets.</summary>
public sealed record ProfileValueChange<T>(ProfileValue<T> From, ProfileValue<T> To);

/// <summary>
/// What "Save to profile" from the overlay's Adjust screen writes
/// (docs/adr/0023-salvar-no-perfil-pelo-overlay.md): the profile with only the items that were
/// changed by hand, and the list of those items for the question.
/// </summary>
public sealed record ProfileSavePlan
{
    /// <summary>The profile as it is to be saved: everything outside the changed items is untouched.</summary>
    public required ClientProfile Profile { get; init; }

    public ProfileValueChange<Resolution>? ResolutionChange { get; init; }

    public ProfileValueChange<bool>? HdrChange { get; init; }

    public ProfileValueChange<int>? FpsChange { get; init; }

    /// <summary>The FPS cap in use is "no limit", which a profile cannot hold (a fixed cap is 1 or
    /// more), so that item stays out of the save.</summary>
    public bool FpsNoLimitSkipped { get; init; }

    /// <summary>Something will be written.</summary>
    public bool HasChanges => ResolutionChange is not null || HdrChange is not null || FpsChange is not null;
}

/// <summary>
/// Works out what to save into a profile from the values in use: only the items that differ from
/// what the profile asks for now (read against what the client asked for at the start). A value
/// becomes a fixed value; "Original" (null) becomes "leave as it is". Pure, so it is tested alone.
/// </summary>
public static class ProfileSaveRule
{
    public static ProfileSavePlan Build(ClientProfile profile, ClientRequest? client, DesiredEnvironment inUse)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(inUse);

        var wanted = DesiredEnvironmentResolver.Resolve(profile, client ?? new ClientRequest());
        var display = profile.Display;

        ProfileValueChange<Resolution>? resolutionChange = null;
        if (wanted.Resolution != inUse.Resolution)
        {
            var to = Of(inUse.Resolution);
            resolutionChange = new ProfileValueChange<Resolution>(display.Resolution, to);
        }

        ProfileValueChange<bool>? hdrChange = null;
        if (wanted.Hdr != inUse.Hdr)
        {
            var to = inUse.Hdr is { } enabled
                ? new ProfileValue<bool> { Mode = ProfileValueMode.Fixed, FixedValue = enabled }
                : new ProfileValue<bool> { Mode = ProfileValueMode.Leave };
            hdrChange = new ProfileValueChange<bool>(display.Hdr, to);
        }

        ProfileValueChange<int>? fpsChange = null;
        bool noLimitSkipped = false;
        if (wanted.FpsLimit != inUse.FpsLimit)
        {
            if (inUse.FpsLimit is 0)
            {
                noLimitSkipped = true;
            }
            else
            {
                var to = inUse.FpsLimit is { } cap
                    ? new ProfileValue<int> { Mode = ProfileValueMode.Fixed, FixedValue = cap }
                    : new ProfileValue<int> { Mode = ProfileValueMode.Leave };
                fpsChange = new ProfileValueChange<int>(display.FpsLimit, to);
            }
        }

        var updated = profile with
        {
            Display = display with
            {
                Resolution = resolutionChange?.To ?? display.Resolution,
                Hdr = hdrChange?.To ?? display.Hdr,
                FpsLimit = fpsChange?.To ?? display.FpsLimit,
            },
        };

        return new ProfileSavePlan
        {
            Profile = updated,
            ResolutionChange = resolutionChange,
            HdrChange = hdrChange,
            FpsChange = fpsChange,
            FpsNoLimitSkipped = noLimitSkipped,
        };
    }

    private static ProfileValue<Resolution> Of(Resolution? resolution) => resolution is { } value
        ? new ProfileValue<Resolution> { Mode = ProfileValueMode.Fixed, FixedValue = value }
        : new ProfileValue<Resolution> { Mode = ProfileValueMode.Leave };
}
