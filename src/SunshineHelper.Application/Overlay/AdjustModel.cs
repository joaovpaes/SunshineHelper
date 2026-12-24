using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>The rows of the overlay's "Settings and features" tab: the three of the Screen part, then the Resources
/// part (I41b), each drawn only with its switch on.</summary>
public enum AdjustField
{
    Resolution,
    Hdr,
    FpsLimit,

    /// <summary>RTSS telemetry (I32): A shows or hides RTSS's statistics at once.</summary>
    RtssOsd,

    /// <summary>The mouse pointer (I41b): A shows or hides it at once, for this session only.</summary>
    Mouse,
}

/// <summary>What the window must do after a press on the Adjust screen.</summary>
public enum AdjustRequest
{
    None,

    /// <summary>Go back to the home screen; what was not applied is dropped.</summary>
    Back,

    /// <summary>Put <see cref="AdjustModel.Change"/> in place now.</summary>
    Apply,

    /// <summary>The user confirmed "Save to profile": write it to the profile in use now
    /// (docs/adr/0023-salvar-no-perfil-pelo-overlay.md).</summary>
    Save,

    /// <summary>X for a device without a profile that streams with the default one: ask whether to make it a
    /// profile, instead of changing the default (I42).</summary>
    CreateProfile,

    /// <summary>A on the RTSS telemetry row: show the statistics if hidden, hide them if shown (I32).</summary>
    ToggleRtssOsd,

    /// <summary>A on the Mouse row: show the pointer if hidden, hide it if shown (I41b).</summary>
    ToggleMouse,
}

/// <summary>Why "Save to profile" does not work right now (the button is dimmed and X says why).</summary>
public enum AdjustSaveBlock
{
    /// <summary>It works.</summary>
    None,

    /// <summary>A change is still pending: apply it with A first.</summary>
    Pending,

    /// <summary>There is no profile in use, or it is gone from the settings.</summary>
    NoProfile,

    /// <summary>The values in use are the ones the profile already asks for.</summary>
    NothingToSave,

    /// <summary>The only difference is "no limit" for FPS, which a profile cannot hold.</summary>
    NoLimitOnly,
}

/// <summary>
/// The overlay's Adjust screen as a state machine (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md).
/// Left and right change the value of the selected row without applying it (the row is marked as
/// pending); A applies every pending row in one go, so HDR and resolution still go in the right
/// order; Y puts the values of the profile in use back as pending; X asks to save what was changed
/// by hand into the profile in use (a question with A Confirm and B Cancel, ADR 0023); B leaves and
/// drops what was not applied. The first option of every row is "Original": leave it as it was before the stream.
/// Under them, the Resources rows (I41b) switch at once with A and ignore the arrows, X and Y; a greyed-out one
/// (nothing would undo the change) cannot be reached. Pure, so every press is tested without a window.
/// </summary>
public sealed class AdjustModel
{
    private static readonly int[] _fpsSteps = [30, 40, 45, 60, 90, 120, 144];

    private IReadOnlyList<ClientProfile> _profiles;
    private readonly ClientRequest? _client;
    private readonly List<Resolution?> _resolutions;
    private readonly List<bool?> _hdrs = [null, true, false];
    private readonly List<int?> _fps;
    private readonly int[] _current = new int[3];
    private readonly int[] _pending = new int[3];
    private readonly bool[] _hasFeature = new bool[2];
    private readonly bool[] _featureAvailable = new bool[2];
    private ActiveEnvironment _active;
    private AdjustSaveBlock _refusal;
    private bool _offersNewProfile;
    private string? _defaultProfileId;

    public AdjustModel(
        ActiveEnvironment active,
        IReadOnlyList<ClientProfile> profiles,
        ClientRequest? client,
        IReadOnlyList<Resolution> screenResolutions)
    {
        ArgumentNullException.ThrowIfNull(active);
        ArgumentNullException.ThrowIfNull(profiles);
        ArgumentNullException.ThrowIfNull(screenResolutions);

        _active = active;
        _profiles = profiles;
        _client = client;

        var resolutionValues = new List<Resolution>(screenResolutions);
        var fpsValues = new List<int>(_fpsSteps);
        if (client is { Width: { } width, Height: { } height })
        {
            resolutionValues.Add(new Resolution(width, height));
        }

        if (client is { Fps: > 0 })
        {
            fpsValues.Add(client.Fps.Value);
        }

        Collect(active.Environment, resolutionValues, fpsValues);
        foreach (var profile in profiles)
        {
            Collect(DesiredEnvironmentResolver.Resolve(profile, client ?? new ClientRequest()), resolutionValues, fpsValues);
        }

        _resolutions = [null];
        foreach (var resolution in resolutionValues.Distinct().OrderByDescending(item => item.Width).ThenByDescending(item => item.Height))
        {
            _resolutions.Add(resolution);
        }

        // "No limit" (0) comes right after "Original", then the caps from the lowest up.
        _fps = [null, 0];
        foreach (int fps in fpsValues.Where(value => value > 0).Distinct().OrderBy(value => value))
        {
            _fps.Add(fps);
        }

        Sync(active.Environment);
    }

    /// <summary>The selected row.</summary>
    public AdjustField Selected { get; private set; }

    /// <summary>What <see cref="AdjustRequest.Apply"/> asked for; null otherwise.</summary>
    public ActiveEnvironment? Change { get; private set; }

    /// <summary>What the client asked for when the stream began; null for a session from an old version.</summary>
    public ClientRequest? Client => _client;

    /// <summary>The "Save to profile?" question on screen: what is about to be written. Null when
    /// no question is on screen.</summary>
    public ProfileSavePlan? SavePlan { get; private set; }

    /// <summary>X makes a profile for this device instead of saving (I42): the switch is on, the device has no
    /// profile and the default one (or none) is in use.</summary>
    public bool CreatesProfile =>
        _offersNewProfile
        && DeviceProfileRule.CanCreate(_profiles, _client)
        && (FindProfile(_active.ProfileId) is not { } inUse || string.Equals(inUse.Id, _defaultProfileId, StringComparison.Ordinal));

    /// <summary>Lets X make a profile. Called on every opening.</summary>
    public void OfferNewProfile(string? defaultProfileId)
    {
        _offersNewProfile = true;
        _defaultProfileId = defaultProfileId;
    }

    /// <summary>The profile this device would get from what is in effect now; null when it has one already.</summary>
    public DeviceProfilePlan? PlanNewProfile() =>
        DeviceProfileRule.Build(_profiles, _client, _active.Environment, _active.ProfileId);

    /// <summary>Why X does nothing right now, or <see cref="AdjustSaveBlock.None"/> when it works.</summary>
    public AdjustSaveBlock SaveBlock
    {
        get
        {
            if (HasPending)
            {
                return AdjustSaveBlock.Pending;
            }

            if (CreatesProfile)
            {
                return AdjustSaveBlock.None;
            }

            if (FindProfile(_active.ProfileId) is not { } profile)
            {
                return AdjustSaveBlock.NoProfile;
            }

            var plan = ProfileSaveRule.Build(profile, _client, _active.Environment);
            if (plan.HasChanges)
            {
                return AdjustSaveBlock.None;
            }

            return plan.FpsNoLimitSkipped ? AdjustSaveBlock.NoLimitOnly : AdjustSaveBlock.NothingToSave;
        }
    }

    /// <summary>The reason the last press on X was refused, once; <see cref="AdjustSaveBlock.None"/>
    /// when there is nothing to tell.</summary>
    public AdjustSaveBlock TakeRefusal()
    {
        var refusal = _refusal;
        _refusal = AdjustSaveBlock.None;
        return refusal;
    }

    /// <summary>Every resolution that can be picked; the first (null) is "Original".</summary>
    public IReadOnlyList<Resolution?> ResolutionOptions => _resolutions;

    /// <summary>The HDR choices: Original (null), on, off.</summary>
    public IReadOnlyList<bool?> HdrOptions => _hdrs;

    /// <summary>The FPS caps that can be picked: Original (null), no limit (0), then the caps.</summary>
    public IReadOnlyList<int?> FpsOptions => _fps;

    public Resolution? PendingResolution => _resolutions[_pending[(int)AdjustField.Resolution]];

    public bool? PendingHdr => _hdrs[_pending[(int)AdjustField.Hdr]];

    public int? PendingFpsLimit => _fps[_pending[(int)AdjustField.FpsLimit]];

    /// <summary>The value in effect now, apart from what is pending.</summary>
    public ActiveEnvironment Active => _active;

    /// <summary>The row differs from what is in effect; a Resources row never waits.</summary>
    public bool IsPending(AdjustField field) => !IsFeature(field) && _pending[(int)field] != _current[(int)field];

    public bool HasPending => IsPending(AdjustField.Resolution) || IsPending(AdjustField.Hdr) || IsPending(AdjustField.FpsLimit);

    /// <summary>True for the rows of the Resources part.</summary>
    public static bool IsFeature(AdjustField field) => field >= AdjustField.RtssOsd;

    /// <summary>Whether the row is drawn: the Screen rows always, a Resources row only with its switch on.</summary>
    public bool Has(AdjustField field) => !IsFeature(field) || _hasFeature[FeatureSlot(field)];

    /// <summary>Whether the row can be chosen: a Resources row only while a change can be undone.</summary>
    public bool IsAvailable(AdjustField field) => !IsFeature(field) || (Has(field) && _featureAvailable[FeatureSlot(field)]);

    /// <summary>Draws a Resources row, greyed out until <see cref="SetAvailable"/>.</summary>
    public void AddFeature(AdjustField field)
    {
        if (IsFeature(field))
        {
            _hasFeature[FeatureSlot(field)] = true;
        }
    }

    /// <summary>Lights a Resources row up or greys it out; a row greyed out under the selection gives it to the last
    /// Screen row.</summary>
    public void SetAvailable(AdjustField field, bool available)
    {
        if (!IsFeature(field))
        {
            return;
        }

        _featureAvailable[FeatureSlot(field)] = available;
        if (!available && Selected == field)
        {
            Selected = AdjustField.FpsLimit;
        }
    }

    public AdjustRequest Handle(NavInput input)
    {
        Change = null;
        _refusal = AdjustSaveBlock.None;

        if (SavePlan is not null)
        {
            return HandleQuestion(input);
        }

        switch (input)
        {
            case NavInput.Up:
                Move(-1);
                return AdjustRequest.None;
            case NavInput.Down:
                Move(1);
                return AdjustRequest.None;
            case NavInput.Back:
                Array.Copy(_current, _pending, _current.Length);
                return AdjustRequest.Back;
            case NavInput.Confirm when Selected == AdjustField.RtssOsd:
                return AdjustRequest.ToggleRtssOsd;
            case NavInput.Confirm when Selected == AdjustField.Mouse:
                return AdjustRequest.ToggleMouse;
            case NavInput.Confirm when HasPending:
                Change = BuildChange();
                return AdjustRequest.Apply;
        }

        if (IsFeature(Selected))
        {
            // The arrows, X and Y are about the Screen rows; the footer does not offer them here.
            return AdjustRequest.None;
        }

        switch (input)
        {
            case NavInput.X when CreatesProfile && !HasPending:
                return AdjustRequest.CreateProfile;
            case NavInput.X:
                AskToSave();
                return AdjustRequest.None;
            case NavInput.Left:
                Step(-1);
                return AdjustRequest.None;
            case NavInput.Right:
                Step(1);
                return AdjustRequest.None;
            case NavInput.Y:
                BackToProfile();
                return AdjustRequest.None;
            default:
                return AdjustRequest.None;
        }
    }

    /// <summary>Called once a change went through: it is what is in effect now, and nothing is
    /// pending. The profile it came from may be another one than before.</summary>
    public void MarkApplied(ActiveEnvironment applied)
    {
        ArgumentNullException.ThrowIfNull(applied);

        _active = applied;
        Sync(applied.Environment);
    }

    /// <summary>Called once the profile was saved: the profiles are the ones now in the settings, and
    /// the values in use count as adjusted only while they still differ from the profile.</summary>
    public void MarkSaved(IReadOnlyList<ClientProfile> profiles)
    {
        ArgumentNullException.ThrowIfNull(profiles);

        _profiles = profiles;
        _active = _active with { Adjusted = IsAdjusted(_active.Environment) };
    }

    private void AskToSave()
    {
        var block = SaveBlock;
        if (block != AdjustSaveBlock.None)
        {
            _refusal = block;
            return;
        }

        SavePlan = ProfileSaveRule.Build(FindProfile(_active.ProfileId)!, _client, _active.Environment);
    }

    private AdjustRequest HandleQuestion(NavInput input)
    {
        switch (input)
        {
            case NavInput.Confirm:
                SavePlan = null;
                return AdjustRequest.Save;
            case NavInput.Back:
                SavePlan = null;
                return AdjustRequest.None;
            default:
                return AdjustRequest.None;
        }
    }

    private bool IsAdjusted(DesiredEnvironment environment)
    {
        // Matching the profile exactly means nothing was adjusted by hand, whatever got it there.
        if (FindProfile(_active.ProfileId) is not { } profile)
        {
            return true;
        }

        var fromProfile = DesiredEnvironmentResolver.Resolve(profile, _client ?? new ClientRequest());
        return fromProfile.Resolution != environment.Resolution
            || fromProfile.Hdr != environment.Hdr
            || fromProfile.FpsLimit != environment.FpsLimit;
    }

    private static void Collect(DesiredEnvironment environment, List<Resolution> resolutions, List<int> fps)
    {
        if (environment.Resolution is { } resolution)
        {
            resolutions.Add(resolution);
        }

        if (environment.FpsLimit is { } limit)
        {
            fps.Add(limit);
        }
    }

    private void Sync(DesiredEnvironment environment)
    {
        _current[(int)AdjustField.Resolution] = Math.Max(0, _resolutions.IndexOf(environment.Resolution));
        _current[(int)AdjustField.Hdr] = Math.Max(0, _hdrs.IndexOf(environment.Hdr));
        _current[(int)AdjustField.FpsLimit] = Math.Max(0, _fps.IndexOf(environment.FpsLimit));
        Array.Copy(_current, _pending, _current.Length);
    }

    /// <summary>Whether the row has another value one step to the left (-1) or right (+1), so the
    /// window can dim the arrow at the end of the row.</summary>
    public bool CanStep(AdjustField field, int step)
    {
        if (IsFeature(field))
        {
            return false;
        }

        int row = (int)field;
        int next = _pending[row] + step;
        return next >= 0 && next < Count(row);
    }

    private int Count(int row) => row switch
    {
        (int)AdjustField.Resolution => _resolutions.Count,
        (int)AdjustField.Hdr => _hdrs.Count,
        _ => _fps.Count,
    };

    private void Step(int step)
    {
        int row = (int)Selected;
        _pending[row] = Math.Clamp(_pending[row] + step, 0, Count(row) - 1);
    }

    private static int FeatureSlot(AdjustField field) => (int)field - (int)AdjustField.RtssOsd;

    /// <summary>Up and down: to the next row that is drawn and can be chosen; they stop at the ends.</summary>
    private void Move(int step)
    {
        for (var next = Selected + step; next >= AdjustField.Resolution && next <= AdjustField.Mouse; next += step)
        {
            if (IsAvailable(next))
            {
                Selected = next;
                return;
            }
        }
    }

    private void BackToProfile()
    {
        var profile = FindProfile(_active.ProfileId);
        if (profile is null)
        {
            // Nothing to go back to but the way it was before the stream.
            Array.Clear(_pending);
            return;
        }

        var wanted = DesiredEnvironmentResolver.Resolve(profile, _client ?? new ClientRequest());
        _pending[(int)AdjustField.Resolution] = Math.Max(0, _resolutions.IndexOf(wanted.Resolution));
        _pending[(int)AdjustField.Hdr] = Math.Max(0, _hdrs.IndexOf(wanted.Hdr));
        _pending[(int)AdjustField.FpsLimit] = Math.Max(0, _fps.IndexOf(wanted.FpsLimit));
    }

    private ActiveEnvironment BuildChange()
    {
        var environment = _active.Environment with
        {
            Resolution = PendingResolution,
            Hdr = PendingHdr,
            FpsLimit = PendingFpsLimit,
        };

        return new ActiveEnvironment
        {
            ProfileId = _active.ProfileId,
            Adjusted = IsAdjusted(environment),
            Environment = environment,
        };
    }

    private ClientProfile? FindProfile(string? profileId)
    {
        if (profileId is null)
        {
            return null;
        }

        for (int i = 0; i < _profiles.Count; i++)
        {
            if (string.Equals(_profiles[i].Id, profileId, StringComparison.Ordinal))
            {
                return _profiles[i];
            }
        }

        return null;
    }
}
