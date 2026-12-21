using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Domain.Session;

/// <summary>The profile about to be made for a device.</summary>
/// <param name="Save">The new profile, and what was changed by hand compared with the one it copies.</param>
/// <param name="BaseName">The name of the profile it copies, which does not change; null when it starts blank.</param>
public sealed record DeviceProfilePlan(ProfileSavePlan Save, string? BaseName);

/// <summary>
/// Makes a profile for a device that has none, from the overlay (I42, addendum of
/// docs/adr/0023-salvar-no-perfil-pelo-overlay.md): a copy of the profile in use with the device's name, for that device
/// only, plus what was changed by hand during the stream. Pure, so it is tested alone.
/// </summary>
public static class DeviceProfileRule
{
    /// <summary>The device said its name and no profile lists it.</summary>
    public static bool CanCreate(IReadOnlyList<ClientProfile> profiles, ClientRequest? client) =>
        !string.IsNullOrWhiteSpace(client?.Name) && ClientProfileSelector.FindByClientName(profiles, client.Name) is null;

    /// <summary>The profile to add; null when the device cannot get one (<see cref="CanCreate"/>).</summary>
    public static DeviceProfilePlan? Build(
        IReadOnlyList<ClientProfile> profiles,
        ClientRequest? client,
        DesiredEnvironment inUse,
        string? baseProfileId)
    {
        ArgumentNullException.ThrowIfNull(profiles);
        ArgumentNullException.ThrowIfNull(inUse);

        if (client?.Name?.Trim() is not { Length: > 0 } name || !CanCreate(profiles, client))
        {
            return null;
        }

        var source = profiles.FirstOrDefault(profile => string.Equals(profile.Id, baseProfileId, StringComparison.Ordinal));
        var profile = (source ?? ProfileForm.BlankForDevice(name)) with
        {
            Id = ProfileForm.NewId(name, profiles.Select(existing => existing.Id)),
            Name = name,
            Match = new ClientMatchRule { ClientNames = [name] },
        };

        return new DeviceProfilePlan(ProfileSaveRule.Build(profile, client, inUse), source?.Name);
    }
}
