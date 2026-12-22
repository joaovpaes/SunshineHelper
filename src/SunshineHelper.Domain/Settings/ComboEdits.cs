namespace SunshineHelper.Domain.Settings;

/// <summary>
/// The changes the Controller screens make to a combo, global or of one profile
/// (docs/adr/0020-combos-por-perfil-e-gravacao-pelo-overlay.md). Pure: each returns a new
/// <see cref="AppSettings"/> and leaves validation and saving to the caller. A profile id that
/// matches no profile means the global combo.
/// </summary>
public static class ComboEdits
{
    /// <summary>How much one press of "less" or "more" changes the hold time.</summary>
    public const int HoldStepMs = 500;

    /// <summary>The combo in effect for <paramref name="comboId"/>: the profile's own, or the
    /// global one.</summary>
    public static ComboSettings InEffect(AppSettings settings, string comboId, string? profileId)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ClientProfile? profile = Find(settings, profileId);
        return comboId switch
        {
            ControllerSettings.CloseGameComboId => settings.Controller.CloseGameCombo(profile),
            ControllerSettings.OverlayComboId => settings.Controller.OverlayCombo(profile),
            _ => throw new ArgumentOutOfRangeException(nameof(comboId), comboId, "Unknown combo."),
        };
    }

    /// <summary>The other combo in effect (the overlay one for the close-game combo, and the
    /// other way round), which the new combo may not repeat.</summary>
    public static ComboSettings OtherInEffect(AppSettings settings, string comboId, string? profileId) =>
        InEffect(settings, Other(comboId), profileId);

    /// <summary>True when the profile has its own combo for <paramref name="comboId"/>.</summary>
    public static bool HasOwn(AppSettings settings, string comboId, string? profileId) =>
        ControllerSettings.IsFromProfile(Find(settings, profileId), comboId);

    /// <summary>The settings with <paramref name="combo"/> as the combo of the profile
    /// <paramref name="profileId"/>, or as the global one when it is null or matches no profile.</summary>
    public static AppSettings WithCombo(AppSettings settings, string comboId, ComboSettings combo, string? profileId)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(combo);
        CheckId(comboId);

        if (Find(settings, profileId) is { } profile)
        {
            var own = profile.Controller ?? new ProfileControllerSettings();
            own = comboId == ControllerSettings.CloseGameComboId
                ? own with { CloseGameCombo = combo }
                : own with { OverlayCombo = combo };
            return Replace(settings, profile with { Controller = own });
        }

        var controller = settings.Controller;
        controller = comboId == ControllerSettings.CloseGameComboId
            ? controller with { CloseGame = controller.CloseGame with { Combo = combo } }
            : controller with { Overlay = controller.Overlay with { Combo = combo } };
        return settings with { Controller = controller };
    }

    /// <summary>The settings with the profile's own combo removed, so it uses the global one
    /// again. Unchanged when the profile has none or does not exist.</summary>
    public static AppSettings UseGlobal(AppSettings settings, string comboId, string profileId)
    {
        ArgumentNullException.ThrowIfNull(settings);
        CheckId(comboId);

        if (Find(settings, profileId) is not { Controller: { } own } profile)
        {
            return settings;
        }

        own = comboId == ControllerSettings.CloseGameComboId
            ? own with { CloseGameCombo = null }
            : own with { OverlayCombo = null };
        bool empty = own.CloseGameCombo is null && own.OverlayCombo is null;
        return Replace(settings, profile with { Controller = empty ? null : own });
    }

    /// <summary>The settings with the global combo back to the factory one.</summary>
    public static AppSettings ResetGlobal(AppSettings settings, string comboId)
    {
        CheckId(comboId);
        ComboSettings factory = comboId == ControllerSettings.CloseGameComboId
            ? new CloseGameSettings().Combo
            : new OverlaySettings().Combo;
        return WithCombo(settings, comboId, factory, profileId: null);
    }

    /// <summary>The settings with the hold time of the combo in effect changed by
    /// <paramref name="deltaMs"/>, kept between <see cref="ComboSettings.MinHoldMs"/> and
    /// <see cref="ComboSettings.MaxHoldMs"/>. Changed where that combo lives: the profile's own,
    /// or the global one.</summary>
    public static AppSettings ChangeHold(AppSettings settings, string comboId, string? profileId, int deltaMs)
    {
        ComboSettings current = InEffect(settings, comboId, profileId);
        int hold = Math.Clamp(current.HoldMs + deltaMs, ComboSettings.MinHoldMs, ComboSettings.MaxHoldMs);
        string? owner = HasOwn(settings, comboId, profileId) ? profileId : null;
        return WithCombo(settings, comboId, current with { HoldMs = hold }, owner);
    }

    /// <summary>The profile with this id, or null.</summary>
    public static ClientProfile? Find(AppSettings settings, string? profileId)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (profileId is null)
        {
            return null;
        }

        foreach (ClientProfile profile in settings.Profiles)
        {
            if (string.Equals(profile.Id, profileId, StringComparison.Ordinal))
            {
                return profile;
            }
        }

        return null;
    }

    private static string Other(string comboId)
    {
        CheckId(comboId);
        return comboId == ControllerSettings.CloseGameComboId
            ? ControllerSettings.OverlayComboId
            : ControllerSettings.CloseGameComboId;
    }

    private static void CheckId(string comboId)
    {
        if (comboId is not (ControllerSettings.CloseGameComboId or ControllerSettings.OverlayComboId))
        {
            throw new ArgumentOutOfRangeException(nameof(comboId), comboId, "Unknown combo.");
        }
    }

    /// <summary>The settings with <paramref name="changed"/> in the place of the profile with its id.</summary>
    internal static AppSettings Replace(AppSettings settings, ClientProfile changed)
    {
        var profiles = new List<ClientProfile>(settings.Profiles.Count);
        foreach (ClientProfile profile in settings.Profiles)
        {
            profiles.Add(string.Equals(profile.Id, changed.Id, StringComparison.Ordinal) ? changed : profile);
        }

        return settings with { Profiles = profiles };
    }
}
