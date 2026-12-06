using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.App;

/// <summary>The overlay's Controle screen (docs/adr/0020-combos-por-perfil-e-gravacao-pelo-overlay.md):
/// the combos in effect and where each comes from, and the recording of a new one.</summary>
public partial class OverlayWindow
{
    private void RenderControl(ControlModel control, OverlayView view)
    {
        if (control.Recording is { } recording)
        {
            RenderRecording(recording);
            return;
        }

        AddHeader(Text("Overlay.Control.Title"), Text("Overlay.Control.Subtitle"));
        string inUse = control.ProfileName is { } name
            ? Fill("Overlay.Control.InUse", name)
            : Text("Overlay.Control.InUseNone");
        PanelHost.Children.Add(Block(inUse, 17, _dim, margin: new Thickness(32, 0, 32, 12)));

        for (int i = 0; i < control.Rows.Count; i++)
        {
            PanelHost.Children.Add(BuildControlRow(control, control.Rows[i], i == control.SelectedIndex));
        }

        AddNote(view);

        var hints = new WrapPanel { Margin = new Thickness(32, 24, 32, 20) };
        if (!view.Busy)
        {
            hints.Children.Add(Hint("↕", _dim, Text("Overlay.Hint.Move")));
            if (control.SelectedRow.Kind == ControlRowKind.HoldTime)
            {
                hints.Children.Add(Hint("↔", _dim, Text("Overlay.Hint.Change")));
            }
            else
            {
                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.Select")));
            }

            hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Back")));
        }

        PanelHost.Children.Add(FooterBar(hints));
    }

    private Border BuildControlRow(ControlModel control, ControlRow row, bool selected)
    {
        if (row.Kind == ControlRowKind.HoldTime && row.ComboId is { } comboId)
        {
            return BuildHoldRow(control, comboId, selected);
        }

        string label = Text("Overlay.Control.Row." + row.Kind);
        var content = new DockPanel();
        if (row.Kind == ControlRowKind.ToggleCloseGame)
        {
            bool on = control.CloseGameEnabled;
            var state = Badge(Text(on ? "Overlay.Control.On" : "Overlay.Control.Off"), on ? _ok : _dim, new Thickness(12, 0, 0, 0));
            DockPanel.SetDock(state, Dock.Right);
            content.Children.Add(state);
        }

        content.Children.Add(Block(label, 21, _text));
        var card = RowCard(content, selected, available: true);
        card.Margin = new Thickness(56, 0, 32, 8);
        return card;
    }

    private Border BuildHoldRow(ControlModel control, string comboId, bool selected)
    {
        var combo = control.InEffect(comboId);
        bool closeGameOff = comboId == ControllerSettings.CloseGameComboId && !control.CloseGameEnabled;

        string origin = control.IsOwn(comboId) && control.ProfileName is { } profile
            ? Fill("Overlay.Control.FromProfile", profile)
            : Text("Overlay.Control.FromGlobal");

        var title = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
        title.Children.Add(Block(Text("Overlay.Control.Combo." + comboId), 24, _text, bold: true));
        title.Children.Add(Badge(origin, control.IsOwn(comboId) ? _accent : _dim, new Thickness(12, 0, 0, 0)));
        if (closeGameOff)
        {
            title.Children.Add(Badge(Text("Overlay.Control.Off"), _warn, new Thickness(8, 0, 0, 0)));
        }

        var texts = new StackPanel();
        texts.Children.Add(title);
        texts.Children.Add(Block(DescribeButtons(combo.ToMask()), 22, _accent, bold: true, margin: new Thickness(0, 4, 0, 0)));

        var hold = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        hold.Children.Add(Arrow("‹", combo.HoldMs > ComboSettings.MinHoldMs));
        var seconds = Block(HoldSeconds(combo.HoldMs), 22, _text, bold: true, margin: new Thickness(10, 0, 10, 0));
        seconds.MinWidth = 90;
        seconds.TextAlignment = TextAlignment.Center;
        hold.Children.Add(seconds);
        hold.Children.Add(Arrow("›", combo.HoldMs < ComboSettings.MaxHoldMs));

        var content = new DockPanel();
        DockPanel.SetDock(hold, Dock.Right);
        content.Children.Add(hold);
        content.Children.Add(texts);

        var card = RowCard(content, selected, available: true);
        card.Margin = new Thickness(32, 12, 32, 8);
        return card;
    }

    private void RenderRecording(ComboRecording recording)
    {
        string combo = Text("Overlay.Control.Combo." + recording.ComboId);
        AddHeader(Fill("Overlay.Control.Record.Title", combo), Text(recording.ProfileId is null ? "Overlay.Control.Record.ForAll" : "Overlay.Control.Record.ForProfile"));

        var card = new StackPanel();
        string seconds = recording.TimeLeft is { } left ? SecondsText(left) : string.Empty;
        var hints = new WrapPanel { Margin = new Thickness(32, 24, 32, 20) };

        switch (recording.Stage)
        {
            case ComboRecordingStage.Releasing:
                card.Children.Add(Block(Text("Overlay.Control.Record.Releasing"), 24, _text, bold: true));
                card.Children.Add(Block(Fill("Overlay.Control.Record.TimeLeft", seconds), 17, _dim, margin: new Thickness(0, 8, 0, 0)));
                break;
            case ComboRecordingStage.Waiting:
                card.Children.Add(Block(Text("Overlay.Control.Record.Waiting"), 24, _text, bold: true));
                card.Children.Add(Block(Text("Overlay.Control.Record.WaitingHelp"), 17, _dim, margin: new Thickness(0, 8, 0, 0)));
                card.Children.Add(Block(Fill("Overlay.Control.Record.TimeLeft", seconds), 17, _dim, margin: new Thickness(0, 8, 0, 0)));
                break;
            case ComboRecordingStage.Pressing:
                card.Children.Add(Block(Text("Overlay.Control.Record.Pressing"), 24, _text, bold: true));
                card.Children.Add(Block(DescribeButtons(recording.Recorded), 30, _accent, bold: true, margin: new Thickness(0, 12, 0, 0)));
                break;
            case ComboRecordingStage.Proposed:
                card.Children.Add(Block(Text("Overlay.Control.Record.Proposed"), 24, _text, bold: true));
                card.Children.Add(Block(DescribeButtons(recording.Recorded), 30, _accent, bold: true, margin: new Thickness(0, 12, 0, 0)));
                card.Children.Add(Block(HoldSeconds(recording.HoldMs), 19, _dim, margin: new Thickness(0, 4, 0, 0)));
                if (recording.ComboId == ControllerSettings.OverlayComboId)
                {
                    card.Children.Add(Block(Text("Overlay.Control.Record.ConfirmNext"), 17, _warn, margin: new Thickness(0, 12, 0, 0)));
                }

                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.Save")));
                hints.Children.Add(Hint("X", _accent, Text("Overlay.Hint.RecordAgain")));
                hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Cancel")));
                break;
            case ComboRecordingStage.Rejected:
                card.Children.Add(Block(Text("Overlay.Control.Record.Rejected"), 24, _warn, bold: true));
                card.Children.Add(Block(DescribeButtons(recording.Recorded), 26, _accent, bold: true, margin: new Thickness(0, 12, 0, 0)));
                card.Children.Add(Block(DescribeIssues(recording), 18, _dim, margin: new Thickness(0, 12, 0, 0)));
                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.RecordAgain")));
                hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Cancel")));
                break;
            case ComboRecordingStage.Confirming:
                card.Children.Add(Block(Text("Overlay.Control.Record.Confirming"), 24, _text, bold: true));
                card.Children.Add(Block(DescribeButtons(recording.Recorded), 30, _accent, bold: true, margin: new Thickness(0, 12, 0, 0)));
                card.Children.Add(new System.Windows.Controls.ProgressBar
                {
                    Minimum = 0,
                    Maximum = 1,
                    Value = recording.ConfirmProgress,
                    Height = 12,
                    Margin = new Thickness(0, 14, 0, 0),
                    Foreground = _ok,
                    Background = _ground,
                    BorderThickness = new Thickness(0),
                });
                card.Children.Add(Block(Text("Overlay.Control.Record.ConfirmHelp"), 17, _dim, margin: new Thickness(0, 12, 0, 0)));
                card.Children.Add(Block(Fill("Overlay.Control.Record.TimeLeft", seconds), 17, _dim, margin: new Thickness(0, 8, 0, 0)));
                break;
            default:
                break;
        }

        PanelHost.Children.Add(new Border
        {
            Margin = new Thickness(32, 8, 32, 0),
            Padding = new Thickness(24, 20, 24, 20),
            Background = _surface,
            BorderBrush = _line,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Child = card,
        });
        PanelHost.Children.Add(FooterBar(hints));
    }

    private string DescribeButtons(GamepadButtons mask)
    {
        var names = new List<string>();
        foreach (var button in ComboCheck.Split(mask))
        {
            names.Add(Text("Button." + button));
        }

        return names.Count == 0 ? "…" : string.Join(" + ", names);
    }

    private string DescribeIssues(ComboRecording recording)
    {
        var texts = new List<string>();
        foreach (var issue in recording.Issues)
        {
            string text = Text("Controller.Issue." + issue);
            if (issue == ComboIssue.SameAsOtherInProfile && recording.ConflictProfileName is { } name)
            {
                text = Fill("Overlay.Control.Issue.SameAsOtherInProfile", name);
            }

            texts.Add(text.Length > 0 ? char.ToUpper(text[0], CultureInfo.CurrentCulture) + text[1..] : text);
        }

        return string.Join(" ", texts);
    }

    private static string HoldSeconds(int holdMs) =>
        (holdMs / 1000.0).ToString("0.0", CultureInfo.CurrentCulture) + " s";

    private static string SecondsText(TimeSpan time) =>
        Math.Ceiling(time.TotalSeconds).ToString("0", CultureInfo.CurrentCulture);
}
