using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The Controller tab (ROADMAP REF2f): what the recording of a combo needs around it, and saving it. It moved out of
/// <see cref="OverlaySession"/> without changing what it does; the order of the calls and the log lines are the same.
/// Everything here runs on the overlay's thread.
/// </summary>
internal sealed class OverlayControlTab
{
    private readonly IOverlayServices _host;
    private readonly OverlayActionWatch _actions;
    private readonly OverlayPresenter _screen;
    private readonly OverlayInputGate _input;

    public OverlayControlTab(IOverlayServices host, OverlayActionWatch actions, OverlayPresenter screen, OverlayInputGate input)
    {
        _host = host;
        _actions = actions;
        _screen = screen;
        _input = input;
    }

    /// <summary>After a reading fed to a recording: keeps the watcher's combos suspended (or not)
    /// as the recording needs, starts a save when one is asked for and shows how it ended. True
    /// when what is on screen must be drawn again.</summary>
    public bool AfterReading(OverlayRequest request)
    {
        _input.SyncSuspension(_screen.Model.ControlSuspendsCombos);
        if (request == OverlayRequest.SaveControl)
        {
            Save();
        }

        ShowNotice();

        return _input.RecordingChanged(_screen.Model.Control);
    }

    /// <summary>A recording that ended without saving: says why, in the note line.</summary>
    public void ShowNotice()
    {
        var notice = _screen.Model.Control?.TakeNotice() ?? ControlNotice.None;
        if (notice == ControlNotice.None)
        {
            return;
        }

        _screen.Say(notice is ControlNotice.Cancelled or ControlNotice.Aborted ? OverlayNoteKind.Info : OverlayNoteKind.Warn, "Overlay.Control.Notice." + notice);
        _host.Log(DiagnosticLevel.Info, "overlay", "combo recording ended without saving: " + notice);
    }

    /// <summary>Saves what a press or a recording asked for.</summary>
    public void Save() => _actions.Start(SaveAsync, "save control", "Overlay.Control.SaveFailed");

    private async Task SaveAsync()
    {
        var edit = _screen.Model.Control?.PendingEdit;
        string log = _screen.Model.Control?.PendingEditLog ?? "settings";
        if (edit is null)
        {
            _screen.Model.ControlSaveFinished(succeeded: false);
            return;
        }

        _screen.Busy = true;
        _screen.Say(OverlayNoteKind.Info, "Overlay.Control.Saving");
        _screen.Render();

        string? error = null;
        string cause = FailureCause.Unknown;
        try
        {
            await _host.UpdateSettingsAsync(edit, CancellationToken.None);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.IO.IOException or UnauthorizedAccessException)
        {
            error = ex.Message;
            cause = FailureCause.Key(ex);
        }

        _screen.Busy = false;
        _screen.Model.ControlSaveFinished(succeeded: error is null);
        if (error is null)
        {
            _screen.Say(OverlayNoteKind.Ok, "Overlay.Control.Saved");
            _host.Log(DiagnosticLevel.Info, "overlay", "controller settings saved: " + log);
        }
        else
        {
            _screen.Say(OverlayNoteKind.Warn, "Overlay.Control.SaveFailed", _screen.Text(cause));
            _host.Log(DiagnosticLevel.Warning, "overlay", "controller settings not saved (" + log + "): " + error);
        }

        _screen.Model.Control?.Update(_host.Settings.Current, _screen.Model.Control.ProfileId);
        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }
}
