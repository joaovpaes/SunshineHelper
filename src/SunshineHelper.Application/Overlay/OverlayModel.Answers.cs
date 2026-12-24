using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>What the window answers after doing what a press asked for (<see cref="OverlayRequest"/>): the presses count
/// again.</summary>
public sealed partial class OverlayModel
{
    /// <summary>Called by the window once the device has a profile, or once it turned out not to be possible: both
    /// screens show the profiles now in the settings.</summary>
    /// <param name="inUse">What the session uses now; null when it kept the profile it had.</param>
    public void ProfileCreated(IReadOnlyList<ClientProfile> profiles, ActiveEnvironment? inUse)
    {
        ProfileSaved(profiles);
        Profiles?.MarkDeviceProfile();
        if (inUse is not null)
        {
            Profiles?.MarkApplied(inUse);
            Adjust?.MarkApplied(inUse);
        }
    }

    /// <summary>Called by the window when the save it was asked for finished.</summary>
    public void ControlSaveFinished(bool succeeded) => Control?.EditFinished(succeeded);

    /// <summary>Called by the window once the profile was saved: the Profiles and Adjust screens
    /// show the profiles now in the settings.</summary>
    public void ProfileSaved(IReadOnlyList<ClientProfile> profiles)
    {
        Profiles?.UpdateProfiles(profiles);
        Adjust?.MarkSaved(profiles);
    }

    /// <summary>Called by the window when the change it was asked for finished. When it went
    /// through, both screens show the new values; when it did not, what was picked stays pending.</summary>
    public void ChangeFinished(bool succeeded)
    {
        IsBusy = false;
        if (succeeded && PendingChange is { } applied)
        {
            Profiles?.MarkApplied(applied);
            Adjust?.MarkApplied(applied);
        }

        PendingChange = null;
    }

    /// <summary>Called by the window when what it was asked for stopped halfway: nothing is waited for any more, and what
    /// was picked stays pending.</summary>
    public void RequestStopped()
    {
        ChangeFinished(succeeded: false);
        ControlSaveFinished(succeeded: false);
        Windows?.ActionFinished();
    }

    /// <summary>Called by the window once the restore finished.</summary>
    public void MarkRestored()
    {
        Restored = true;
        Confirming = false;
        NewProfile = null;
        Adjust?.SetAvailable(AdjustField.RtssOsd, false);
        Adjust?.SetAvailable(AdjustField.Mouse, false);
        if (Screen is not (OverlayScreen.Shortcuts or OverlayScreen.Windows or OverlayScreen.Problem))
        {
            Screen = OverlayScreen.Home;
        }

        Selected = FirstAvailable();
    }
}
