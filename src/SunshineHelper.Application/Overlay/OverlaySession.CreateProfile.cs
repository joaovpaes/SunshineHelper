using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// "Create profile" for a device that has none (I42, addendum of docs/adr/0023-salvar-no-perfil-pelo-overlay.md), behind
/// the switch <c>overlay.createProfile</c>: the profile is saved first, then the session starts to use it with the same
/// values (the picture taken before the stream is not taken again, ADR 0018).
/// </summary>
public sealed partial class OverlaySession
{
    private void OfferNewProfile(AppSettings settings)
    {
        if (new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.CreateProfileKey))
        {
            _model.ConfigureNewProfile(settings.DefaultProfileId);
        }
    }

    private async Task CreateProfileAsync()
    {
        if (_model.Adjust is not { } adjust)
        {
            return;
        }

        var active = adjust.Active;
        var edit = new ProfileCreateEdit(adjust.Client, active);
        _busy = true;
        _note = Text("Overlay.NewProfile.Creating");
        _noteKind = OverlayNoteKind.Info;
        Render();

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
            _note = Fill("Overlay.NewProfile.Failed", Text(cause));
            _noteKind = OverlayNoteKind.Warn;
            LogNotCreated(error);
        }
        else if (edit.Outcome == ProfileCreateOutcome.Created && edit.Plan is { } plan)
        {
            await UseNewProfileAsync(plan.Save.Profile, active with { ProfileId = plan.Save.Profile.Id, Adjusted = plan.Save.FpsNoLimitSkipped }, active.ProfileId);
        }
        else
        {
            bool exists = edit.Outcome == ProfileCreateOutcome.AlreadyExists;
            _model.ProfileCreated(_host.Settings.Current.Profiles, inUse: null);
            _note = Text(exists ? "Overlay.NewProfile.Exists" : "Overlay.NewProfile.BaseGone");
            _noteKind = exists ? OverlayNoteKind.Info : OverlayNoteKind.Warn;
            LogNotCreated(exists ? "the device already has one" : "the profile in use is gone from the settings");
        }

        _busy = false;
        if (_window is not null)
        {
            Render();
        }
    }

    private async Task UseNewProfileAsync(ClientProfile profile, Domain.Session.ActiveEnvironment inUse, string? baseId)
    {
        _host.Log(DiagnosticLevel.Info, "overlay", DiagnosticEvents.ProfileCreated, "profile created from '" + (baseId ?? "-") + "' for the device of this session");

        string? refused = "no session";
        _changingDisplay = true;
        try
        {
            if (_sessionId is not null)
            {
                var result = await _host.ChangeEnvironmentAsync(_sessionId, inUse, CancellationToken.None);
                refused = result.Status == SessionChangeStatus.Changed ? null : result.ErrorMessage ?? result.Status.ToString();
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.IO.IOException or UnauthorizedAccessException)
        {
            refused = ex.Message;
        }
        finally
        {
            _changingDisplay = false;
        }

        _model.ProfileCreated(_host.Settings.Current.Profiles, refused is null ? inUse : null);
        _note = Fill(refused is null ? "Overlay.NewProfile.Created" : "Overlay.NewProfile.CreatedForNext", profile.Name);
        _noteKind = OverlayNoteKind.Ok;
        if (refused is not null)
        {
            _host.Log(DiagnosticLevel.Warning, "overlay", DiagnosticEvents.ProfileCreated, "the session keeps the profile it had: " + refused);
        }
    }

    private void LogNotCreated(string reason) =>
        _host.Log(DiagnosticLevel.Warning, "overlay", DiagnosticEvents.ProfileNotCreated, "profile not created: " + reason);
}
