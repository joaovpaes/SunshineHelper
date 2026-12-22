namespace SunshineHelper.Domain.Settings;

/// <summary>
/// The combos on the profile editor before "Save" (docs/adr/0020-combos-por-perfil-e-gravacao-pelo-overlay.md,
/// addendum E18). The rules of the combos (<see cref="ComboEdits"/>, the recording, the validator) work on whole
/// settings, so this gives them the settings as they would be with the combos on screen. Nothing here is saved.
/// </summary>
/// <param name="Settings">The saved settings with the combos of the form in the profile.</param>
/// <param name="ProfileId">The profile on screen; for one that was never saved, the stand-in in
/// <paramref name="Settings"/>.</param>
public sealed record ProfileComboDraft(AppSettings Settings, string ProfileId)
{
    private const string StandInName = "new";

    /// <param name="settings">The settings in use now.</param>
    /// <param name="profileId">The profile on screen; null while a new one is being written.</param>
    /// <param name="combos">The combos on the form; null when the profile uses the global ones.</param>
    public static ProfileComboDraft Of(AppSettings settings, string? profileId, ProfileControllerSettings? combos)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (ComboEdits.Find(settings, profileId) is { } saved)
        {
            return new ProfileComboDraft(ComboEdits.Replace(settings, saved with { Controller = combos }), saved.Id);
        }

        var standIn = ProfileForm.BlankForDevice(StandInName) with
        {
            Id = ProfileForm.NewId(StandInName, settings.Profiles.Select(profile => profile.Id)),
            Match = new ClientMatchRule(),
            Controller = combos,
        };
        return new ProfileComboDraft(settings with { Profiles = [.. settings.Profiles, standIn] }, standIn.Id);
    }

    /// <summary>The combos of the profile on screen in <paramref name="changed"/>, which came from
    /// <see cref="Settings"/>: what the form holds after that change.</summary>
    public ProfileControllerSettings? CombosIn(AppSettings changed) => ComboEdits.Find(changed, ProfileId)?.Controller;
}
