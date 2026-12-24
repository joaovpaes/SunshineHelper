using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>One row of the overlay's Profiles screen.</summary>
/// <param name="Profile">The profile from <c>settings.json</c>.</param>
/// <param name="IsActive">The profile whose values are in effect now.</param>
/// <param name="IsForThisDevice">The profile the app picked for this device when the stream began.</param>
public sealed record ProfileEntry(ClientProfile Profile, bool IsActive, bool IsForThisDevice);

/// <summary>What the window must do after a press on the Profiles screen.</summary>
public enum ProfilesRequest
{
    None,

    /// <summary>Go back to the home screen.</summary>
    Back,

    /// <summary>Put <see cref="ProfilesModel.Change"/> in place now.</summary>
    Apply,

    /// <summary>Ask whether to make a profile for this device (I42).</summary>
    Create,
}

/// <summary>
/// The overlay's Profiles screen as a state machine (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md):
/// which profile is selected and what picking it asks for. A confirms with no question (switching
/// destroys nothing and can be undone), B goes back. Pure, so every press is tested without a window.
/// </summary>
public sealed class ProfilesModel
{
    private IReadOnlyList<ClientProfile> _profiles;
    private readonly ClientRequest? _client;
    private string? _deviceProfileId;
    private bool _offersNewProfile;
    private string? _activeProfileId;

    public ProfilesModel(
        IReadOnlyList<ClientProfile> profiles,
        ClientRequest? client,
        string? activeProfileId,
        string? deviceProfileId)
    {
        ArgumentNullException.ThrowIfNull(profiles);

        _profiles = profiles;
        _client = client;
        _activeProfileId = activeProfileId;
        _deviceProfileId = deviceProfileId;
        SelectedIndex = Math.Max(0, IndexOf(activeProfileId));
    }

    public int SelectedIndex { get; private set; }

    /// <summary>The device the last row offers to make a profile for (I42); null when there is no such row: the
    /// switch is off, the device has a profile already or did not say its name.</summary>
    public string? NewProfileDevice =>
        _offersNewProfile && DeviceProfileRule.CanCreate(_profiles, _client) ? _client?.Name?.Trim() : null;

    /// <summary>The row that makes a profile is the one selected.</summary>
    public bool IsCreateSelected => NewProfileDevice is not null && SelectedIndex == _profiles.Count;

    private int LastIndex => Math.Max(0, _profiles.Count - (NewProfileDevice is null ? 1 : 0));

    /// <summary>Draws the row that makes a profile for a device without one. Called only with the switch on.</summary>
    public void OfferNewProfile() => _offersNewProfile = true;

    /// <summary>What <see cref="ProfilesRequest.Apply"/> asked for; null otherwise.</summary>
    public ActiveEnvironment? Change { get; private set; }

    /// <summary>Every profile, in the order of the Profiles screen of the app.</summary>
    public IReadOnlyList<ProfileEntry> Entries
    {
        get
        {
            // With the row that makes one on screen, the default profile is not "of this device".
            string? deviceProfileId = NewProfileDevice is null ? _deviceProfileId : null;
            var entries = new List<ProfileEntry>(_profiles.Count);
            foreach (var profile in _profiles)
            {
                entries.Add(new ProfileEntry(
                    profile,
                    string.Equals(profile.Id, _activeProfileId, StringComparison.Ordinal),
                    string.Equals(profile.Id, deviceProfileId, StringComparison.Ordinal)));
            }

            return entries;
        }
    }

    public ProfilesRequest Handle(NavInput input)
    {
        Change = null;

        switch (input)
        {
            case NavInput.Up:
                SelectedIndex = Math.Max(0, SelectedIndex - 1);
                return ProfilesRequest.None;
            case NavInput.Down:
                SelectedIndex = Math.Min(LastIndex, SelectedIndex + 1);
                return ProfilesRequest.None;
            case NavInput.Back:
                return ProfilesRequest.Back;
            case NavInput.Confirm when IsCreateSelected:
                return ProfilesRequest.Create;
            case NavInput.Confirm when _profiles.Count > 0:
                Change = ActiveEnvironment.FromProfile(_profiles[SelectedIndex], _client);
                return ProfilesRequest.Apply;
            default:
                return ProfilesRequest.None;
        }
    }

    /// <summary>Called once a change went through: the profile in it is the active one now.</summary>
    public void MarkApplied(ActiveEnvironment applied)
    {
        ArgumentNullException.ThrowIfNull(applied);

        _activeProfileId = applied.ProfileId;
    }

    /// <summary>Called once a profile was saved from the Adjust screen: the list is the one now in
    /// the settings, with the same profile selected.</summary>
    public void UpdateProfiles(IReadOnlyList<ClientProfile> profiles)
    {
        ArgumentNullException.ThrowIfNull(profiles);

        _profiles = profiles;
        SelectedIndex = Math.Clamp(SelectedIndex, 0, LastIndex);
    }

    /// <summary>Called once this device got a profile (I42): it is the one of this device from now on.</summary>
    public void MarkDeviceProfile()
    {
        if (ClientProfileSelector.FindByClientName(_profiles, _client?.Name) is { } own)
        {
            _deviceProfileId = own.Id;
        }
    }

    private int IndexOf(string? profileId)
    {
        for (int i = 0; i < _profiles.Count; i++)
        {
            if (string.Equals(_profiles[i].Id, profileId, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
}
