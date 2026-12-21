using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Controller;

/// <summary>How a <see cref="ProfileCreateEdit"/> ended.</summary>
public enum ProfileCreateOutcome
{
    /// <summary>Not run yet.</summary>
    NotRun,

    /// <summary>The settings returned have the new profile, after the others.</summary>
    Created,

    /// <summary>The device got a profile in the meantime.</summary>
    AlreadyExists,

    /// <summary>The profile it would copy is not in the settings any more.</summary>
    BaseGone,
}

/// <summary>The settings edit behind "Create profile" (I42, addendum of docs/adr/0023-salvar-no-perfil-pelo-overlay.md).
/// Like <see cref="ProfileSaveEdit"/>, it checks everything again at the moment of saving; the other profiles and the
/// default one never change.</summary>
public sealed class ProfileCreateEdit(ClientRequest? client, ActiveEnvironment active)
{
    public ProfileCreateOutcome Outcome { get; private set; }

    /// <summary>What was written; null when nothing was.</summary>
    public DeviceProfilePlan? Plan { get; private set; }

    /// <summary>The edit itself, to give to the settings update.</summary>
    public AppSettings Apply(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var plan = DeviceProfileRule.Build(settings.Profiles, client, active.Environment, active.ProfileId);
        if (plan is null)
        {
            Outcome = ProfileCreateOutcome.AlreadyExists;
            return settings;
        }

        if (active.ProfileId is not null && plan.BaseName is null)
        {
            Outcome = ProfileCreateOutcome.BaseGone;
            return settings;
        }

        Plan = plan;
        Outcome = ProfileCreateOutcome.Created;
        return settings with { Profiles = [.. settings.Profiles, plan.Save.Profile] };
    }
}
