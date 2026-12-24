using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// What the overlay shows (ROADMAP REF2a): the window on screen, the menu, the line at the top, the note under
/// the list and whether an action is running. One for the life of the app, never one per opening: an action that
/// ends after the overlay closed and opened again writes on the new opening. Everything here runs on the UI thread.
/// </summary>
internal sealed class OverlayPresenter
{
    private readonly IOverlayServices _host;
    private readonly IOverlayDesktop _desktop;
    private string _statusText = string.Empty;
    private bool _statusIdle;

    public OverlayPresenter(IOverlayServices host, IOverlayDesktop desktop)
    {
        _host = host;
        _desktop = desktop;
    }

    /// <summary>The window on screen; null while the overlay is closed, closing or not shown yet.</summary>
    public IOverlaySurface? Window { get; private set; }

    /// <summary>The menu of this opening.</summary>
    public OverlayModel Model { get; private set; } = new();

    /// <summary>An action is running: the controller presses are left out until it ends.</summary>
    public bool Busy { get; set; }

    public string? Note { get; private set; }

    public OverlayNoteKind NoteKind { get; private set; }

    /// <summary>What did not work at the start of the stream (PV10), apart from the note.</summary>
    public string? StartNote { get; private set; }

    /// <summary>The card of the home screen (E27a); null hides it.</summary>
    public OverlayNowPlaying? NowPlaying { get; set; }

    /// <summary>A new opening: a new menu, with nothing said yet. The window is not touched.</summary>
    public void Begin()
    {
        Model = new OverlayModel();
        Busy = false;
        ClearNote();
        TellStartNotices();
        ShowStatus(Text("Overlay.Status.Streaming"), idle: false);
        NowPlaying = null;
    }

    public void Attach(IOverlaySurface window) => Window = window;

    public void Detach() => Window = null;

    /// <summary>The line at the top.</summary>
    public void ShowStatus(string text, bool idle)
    {
        _statusText = text;
        _statusIdle = idle;
    }

    /// <summary>The note under the list, by the key of its text.</summary>
    public void Say(OverlayNoteKind kind, string key) => SayText(kind, Text(key));

    /// <summary>Same as <see cref="Say(OverlayNoteKind, string)"/>, with the <c>{0}</c> of the text filled in.</summary>
    public void Say(OverlayNoteKind kind, string key, string first) => SayText(kind, Fill(key, first));

    /// <summary>The note under the list, with the text already made.</summary>
    public void SayText(OverlayNoteKind kind, string text)
    {
        Note = text;
        NoteKind = kind;
    }

    public void ClearNote()
    {
        Note = null;
        NoteKind = OverlayNoteKind.None;
    }

    /// <summary>What the start could not do no longer describes the PC.</summary>
    public void ClearStartNote() => StartNote = null;

    /// <summary>Draws all of it; nothing while there is no window.</summary>
    public void Render()
    {
        Window?.Render(
            Model,
            new OverlayView(_statusText, _statusIdle, Note, NoteKind, Busy, _host.Pause.IsPaused, _host.PlayniteMuted, NowPlaying, _host.Pause.FrozenProcess, StartNote));
    }

    /// <summary>A text with its <c>{0}</c> and <c>{1}</c> filled in.</summary>
    public string Fill(string key, string first, string second = "") =>
        Text(key)
            .Replace("{0}", first, StringComparison.Ordinal)
            .Replace("{1}", second, StringComparison.Ordinal);

    public string Text(string key) => _desktop.Text(key);

    /// <summary>PV10 (I29): what did not work at the start of the stream, the first time the overlay opens; the app
    /// hands it over once, so the next opening is quiet. Apart from the note, which other messages replace.</summary>
    private void TellStartNotices()
    {
        IReadOnlyList<UserNotice> notices = _host.TakeStartNotices();
        if (notices.Count == 0)
        {
            StartNote = null;
            return;
        }

        StartNote = Fill("Overlay.StartWarnings", UserNotice.Join(notices, Text));
        _host.Log(DiagnosticLevel.Warning, "overlay", "start notices shown: " + string.Join(", ", notices.Select(notice => notice.Key)));
    }
}
