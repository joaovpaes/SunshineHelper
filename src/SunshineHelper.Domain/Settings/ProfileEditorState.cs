namespace SunshineHelper.Domain.Settings;

/// <summary>What the profile editor shows about the form on screen: whether there is something
/// not saved yet, what is wrong with it and whether "Save" is on (ADR 0060, E18).</summary>
public sealed record ProfileEditorState(bool IsDirty, IReadOnlyList<ProfileFormError> Errors)
{
    public bool CanSave => IsDirty && Errors.Count == 0;

    /// <param name="unsavedCopy">A new profile that opened already filled (a copy, or a device's
    /// draft): it has something to save before any edit.</param>
    /// <remarks>Errors only show once there is something to save, so a blank new profile does not
    /// open already complaining.</remarks>
    public static ProfileEditorState Evaluate(
        ProfileFormInput input,
        bool makeDefault,
        ProfileFormInput saved,
        bool wasDefault,
        bool unsavedCopy)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(saved);

        bool dirty = unsavedCopy || makeDefault != wasDefault || input != saved;
        return new ProfileEditorState(dirty, dirty ? ProfileForm.Build(input, null, []).Errors : []);
    }
}

/// <summary>What deleting a profile does, so the confirmation can say it first.</summary>
/// <param name="Allowed">False for the last profile (and for one that does not exist).</param>
/// <param name="Devices">The device names the profile has now.</param>
/// <param name="MovesTo">Name of the profile those devices will use; null when they are left
/// without one (the deleted profile was the default, or there is no default).</param>
public sealed record ProfileRemoval(bool Allowed, IReadOnlyList<string> Devices, string? MovesTo)
{
    public static ProfileRemoval Plan(AppSettings settings, string profileId)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var profile = settings.Profiles.FirstOrDefault(p => string.Equals(p.Id, profileId, StringComparison.Ordinal));
        if (profile is null || settings.Profiles.Count < 2)
        {
            return new ProfileRemoval(false, [], null);
        }

        var fallback = settings.Profiles.FirstOrDefault(p =>
            !ReferenceEquals(p, profile) && string.Equals(p.Id, settings.DefaultProfileId, StringComparison.Ordinal));
        return new ProfileRemoval(true, profile.Match.ClientNames, fallback?.Name);
    }
}
