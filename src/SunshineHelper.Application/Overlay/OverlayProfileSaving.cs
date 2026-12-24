using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// What the overlay writes in the settings about profiles (ROADMAP REF2d): "Save to profile" and "Create profile". It
/// moved out of <see cref="OverlaySession"/> without changing what it does. Everything here runs on the overlay's thread.
///
/// "Create profile" for a device that has none (I42, addendum of docs/adr/0023-salvar-no-perfil-pelo-overlay.md): the
/// profile is saved first, then the session starts to use it with the same values (the picture taken before the stream
/// is not taken again, ADR 0018).
/// </summary>
internal sealed class OverlayProfileSaving
{
    private readonly IOverlayServices _host;
    private readonly OverlayPresenter _screen;
    private readonly OverlaySessionChanges _changes;

    public OverlayProfileSaving(IOverlayServices host, OverlayPresenter screen, OverlaySessionChanges changes)
    {
        _host = host;
        _screen = screen;
        _changes = changes;
    }

    /// <summary>X on the Adjust screen did nothing: says why, in the note line.</summary>
    public void ShowSaveRefusal()
    {
        var refusal = _screen.Model.Adjust?.TakeRefusal() ?? AdjustSaveBlock.None;
        if (refusal == AdjustSaveBlock.None)
        {
            return;
        }

        _screen.Say(OverlayNoteKind.Info, "Overlay.Adjust.Block." + refusal);
    }

    /// <summary>
    /// A on the "Save to profile?" question (docs/adr/0023-salvar-no-perfil-pelo-overlay.md). The
    /// profile is read again from the settings at the moment of saving, so one edited from the app
    /// in the meantime is not overwritten with old values; the session itself is not touched.
    /// </summary>
    public async Task SaveAsync()
    {
        if (_screen.Model.Adjust is not { } adjust || adjust.Active.ProfileId is not { } profileId)
        {
            return;
        }

        var edit = new ProfileSaveEdit(profileId, adjust.Client, adjust.Active.Environment);
        _screen.Busy = true;
        _screen.Say(OverlayNoteKind.Info, "Overlay.Adjust.Saving");
        _screen.Render();

        string? error = null;
        string cause = FailureCause.Unknown;
        try
        {
            await _host.UpdateSettingsAsync(edit.Apply, CancellationToken.None);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.IO.IOException or UnauthorizedAccessException)
        {
            error = ex.Message;
            cause = FailureCause.Key(ex);
        }

        _screen.Busy = false;
        string profileName = edit.Plan?.Profile.Name ?? profileId;
        if (error is not null)
        {
            _screen.Say(OverlayNoteKind.Warn, "Overlay.Adjust.SaveFailed", _screen.Text(cause));
            _host.Log(DiagnosticLevel.Warning, "overlay", "adjust: not saved to profile '" + profileName + "': " + error);
        }
        else if (edit.Outcome == ProfileSaveOutcome.Saved)
        {
            _screen.Model.ProfileSaved(_host.Settings.Current.Profiles);
            _screen.Say(OverlayNoteKind.Ok, "Overlay.Adjust.Saved", profileName);
            _host.Log(DiagnosticLevel.Info, "overlay", "adjust: saved to profile '" + profileName + "': " + edit.Describe());
        }
        else if (edit.Outcome == ProfileSaveOutcome.ProfileGone)
        {
            _screen.Say(OverlayNoteKind.Warn, "Overlay.Adjust.SaveGone");
            _host.Log(DiagnosticLevel.Warning, "overlay", "adjust: not saved: the profile is gone from the settings");
        }
        else
        {
            // Somebody saved the same values meanwhile: nothing was written.
            _screen.Model.ProfileSaved(_host.Settings.Current.Profiles);
            _screen.Say(OverlayNoteKind.Info, "Overlay.Adjust.SaveNothing");
            _host.Log(DiagnosticLevel.Info, "overlay", "adjust: nothing to save, the profile already asks for these values");
        }

        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }

    /// <summary>A on the "Create profile?" question.</summary>
    public async Task CreateAsync()
    {
        if (_screen.Model.Adjust is not { } adjust)
        {
            return;
        }

        var active = adjust.Active;
        var edit = new ProfileCreateEdit(adjust.Client, active);
        _screen.Busy = true;
        _screen.Say(OverlayNoteKind.Info, "Overlay.NewProfile.Creating");
        _screen.Render();

        string? error = null;
        string cause = FailureCause.Unknown;
        try
        {
            await _host.UpdateSettingsAsync(edit.Apply, CancellationToken.None);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.IO.IOException or UnauthorizedAccessException)
        {
            error = ex.Message;
            cause = FailureCause.Key(ex);
        }

        if (error is not null)
        {
            _screen.Say(OverlayNoteKind.Warn, "Overlay.NewProfile.Failed", _screen.Text(cause));
            LogNotCreated(error);
        }
        else if (edit.Outcome == ProfileCreateOutcome.Created && edit.Plan is { } plan)
        {
            await UseNewProfileAsync(plan.Save.Profile, active with { ProfileId = plan.Save.Profile.Id, Adjusted = plan.Save.FpsNoLimitSkipped }, active.ProfileId);
        }
        else
        {
            bool exists = edit.Outcome == ProfileCreateOutcome.AlreadyExists;
            _screen.Model.ProfileCreated(_host.Settings.Current.Profiles, inUse: null);
            _screen.Say(exists ? OverlayNoteKind.Info : OverlayNoteKind.Warn, exists ? "Overlay.NewProfile.Exists" : "Overlay.NewProfile.BaseGone");
            LogNotCreated(exists ? "the device already has one" : "the profile in use is gone from the settings");
        }

        _screen.Busy = false;
        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }

    private async Task UseNewProfileAsync(ClientProfile profile, Domain.Session.ActiveEnvironment inUse, string? baseId)
    {
        _host.Log(DiagnosticLevel.Info, "overlay", DiagnosticEvents.ProfileCreated, "profile created from '" + (baseId ?? "-") + "' for the device of this session");

        string? refused = "no session";
        _changes.ChangingDisplay = true;
        try
        {
            if (_changes.SessionId is not null)
            {
                var result = await _host.ChangeEnvironmentAsync(_changes.SessionId, inUse, CancellationToken.None);
                refused = result.Status == SessionChangeStatus.Changed ? null : result.ErrorMessage ?? result.Status.ToString();
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Whatever it was, the profile is already saved: it is never told as one that was not made.
            refused = ex.Message;
        }
        finally
        {
            _changes.ChangingDisplay = false;
        }

        _screen.Model.ProfileCreated(_host.Settings.Current.Profiles, refused is null ? inUse : null);
        _screen.Say(OverlayNoteKind.Ok, refused is null ? "Overlay.NewProfile.Created" : "Overlay.NewProfile.CreatedForNext", profile.Name);
        if (refused is not null)
        {
            _host.Log(DiagnosticLevel.Warning, "overlay", DiagnosticEvents.ProfileCreated, "the session keeps the profile it had: " + refused);
        }
    }

    private void LogNotCreated(string reason) =>
        _host.Log(DiagnosticLevel.Warning, "overlay", DiagnosticEvents.ProfileNotCreated, "profile not created: " + reason);
}
