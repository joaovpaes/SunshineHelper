using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Controller;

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
    private readonly string? _deviceProfileId;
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

    /// <summary>What <see cref="ProfilesRequest.Apply"/> asked for; null otherwise.</summary>
    public ActiveEnvironment? Change { get; private set; }

    /// <summary>Every profile, in the order of the Profiles screen of the app.</summary>
    public IReadOnlyList<ProfileEntry> Entries
    {
        get
        {
            var entries = new List<ProfileEntry>(_profiles.Count);
            foreach (var profile in _profiles)
            {
                entries.Add(new ProfileEntry(
                    profile,
                    string.Equals(profile.Id, _activeProfileId, StringComparison.Ordinal),
                    string.Equals(profile.Id, _deviceProfileId, StringComparison.Ordinal)));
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
                SelectedIndex = Math.Max(0, Math.Min(_profiles.Count - 1, SelectedIndex + 1));
                return ProfilesRequest.None;
            case NavInput.Back:
                return ProfilesRequest.Back;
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
        SelectedIndex = Math.Clamp(SelectedIndex, 0, Math.Max(0, profiles.Count - 1));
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
