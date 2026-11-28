using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Controller;

/// <summary>The three rows of the overlay's Adjust screen.</summary>
public enum AdjustField
{
    Resolution,
    Hdr,
    FpsLimit,
}

/// <summary>What the window must do after a press on the Adjust screen.</summary>
public enum AdjustRequest
{
    None,

    /// <summary>Go back to the home screen; what was not applied is dropped.</summary>
    Back,

    /// <summary>Put <see cref="AdjustModel.Change"/> in place now.</summary>
    Apply,
}

/// <summary>
/// The overlay's Adjust screen as a state machine (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md).
/// Left and right change the value of the selected row without applying it (the row is marked as
/// pending); A applies every pending row in one go, so HDR and resolution still go in the right
/// order; Y puts the values of the profile in use back as pending; B leaves and drops what was not
/// applied. The first option of every row is "Original": leave it as it was before the stream.
/// Pure, so every press is tested without a window.
/// </summary>
public sealed class AdjustModel
{
    private static readonly int[] _fpsSteps = [30, 40, 45, 60, 90, 120, 144];

    private readonly IReadOnlyList<ClientProfile> _profiles;
    private readonly ClientRequest? _client;
    private readonly List<Resolution?> _resolutions;
    private readonly List<bool?> _hdrs = [null, true, false];
    private readonly List<int?> _fps;
    private readonly int[] _current = new int[3];
    private readonly int[] _pending = new int[3];
    private ActiveEnvironment _active;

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

    /// <summary>The row differs from what is in effect.</summary>
    public bool IsPending(AdjustField field) => _pending[(int)field] != _current[(int)field];

    public bool HasPending => IsPending(AdjustField.Resolution) || IsPending(AdjustField.Hdr) || IsPending(AdjustField.FpsLimit);

    public AdjustRequest Handle(NavInput input)
    {
        Change = null;

        switch (input)
        {
            case NavInput.Up:
                Selected = (AdjustField)Math.Max(0, (int)Selected - 1);
                return AdjustRequest.None;
            case NavInput.Down:
                Selected = (AdjustField)Math.Min(2, (int)Selected + 1);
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
            case NavInput.Back:
                Array.Copy(_current, _pending, _current.Length);
                return AdjustRequest.Back;
            case NavInput.Confirm when HasPending:
                Change = BuildChange();
                return AdjustRequest.Apply;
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

        // Matching the profile exactly means nothing was adjusted by hand, whatever got it there.
        bool adjusted = true;
        if (FindProfile(_active.ProfileId) is { } profile)
        {
            var fromProfile = DesiredEnvironmentResolver.Resolve(profile, _client ?? new ClientRequest());
            adjusted = fromProfile.Resolution != environment.Resolution
                || fromProfile.Hdr != environment.Hdr
                || fromProfile.FpsLimit != environment.FpsLimit;
        }

        return new ActiveEnvironment
        {
            ProfileId = _active.ProfileId,
            Adjusted = adjusted,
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
