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
            RenderRecording(recording, view);
            return;
        }

        RenderControlHeader(control, view);
        for (int i = 0; i < control.Rows.Count; i++)
        {
            PanelHost.Children.Add(BuildControlRow(control, control.Rows[i], i == control.SelectedIndex));
        }

        AddNote(view);

        var hints = Hints();
        if (!view.Busy)
        {
            if (control.SelectedRow.Kind == ControlRowKind.HoldTime)
            {
                hints.Children.Add(Hint("✚", _dim, Text("Overlay.Hint.Change")));
            }
            else
            {
                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.Select")));
            }

            hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Back")));
        }

        SetFooter(hints);
    }

    /// <summary>The page's name, and under it what it is about: the profile in use on the cards, the
    /// combo's buttons on its page.</summary>
    private void RenderControlHeader(ControlModel control, OverlayView view)
    {
        string inUse = control.ProfileName is { } name
            ? Fill("Overlay.Control.InUse", name)
            : Text("Overlay.Control.InUseNone");

        string title = Text("Overlay.Control.Title");
        string about = inUse;
        if (control.ComboId is { } comboId)
        {
            string combo = Text("Overlay.Control.Combo." + comboId);
            bool scope = control.Page == ControlPage.Scope;
            title = scope ? Text("Overlay.Control.Row.Record") : combo;
            about = scope ? combo : DescribeButtons(control.InEffect(comboId).ToMask()) + " · " + inUse;
        }

        AddHeader(title, view);
        PanelHost.Children.Add(Block(about, FS.Body, _dim, margin: Mar(24, 0, 24, 12)));
    }

    private Border BuildControlRow(ControlModel control, ControlRow row, bool selected)
    {
        if (row.Kind == ControlRowKind.Open && row.ComboId is { } card)
        {
            return BuildComboCard(control, card, selected);
        }

        bool enabled = control.IsEnabled(row);
        if (row.Kind == ControlRowKind.ToggleCloseGame)
        {
            bool on = control.CloseGameEnabled;
            var toggle = new DockPanel();
            var state = Badge(Text(on ? "Overlay.Control.On" : "Overlay.Control.Off"), on ? _ok : _dim, Mar(12, 0, 0, 0));
            DockPanel.SetDock(state, Dock.Right);
            toggle.Children.Add(state);
            toggle.Children.Add(Block(Text("Overlay.Control.Row." + row.Kind), FS.Item, _text));
            return RowCard(toggle, selected, enabled);
        }

        string comboId = row.ComboId!;
        var texts = new StackPanel();
        texts.Children.Add(Block(Text("Overlay.Control.Row." + row.Kind), FS.Item, _text, bold: true));
        texts.Children.Add(Block(ControlRowHelp(control, row.Kind, comboId), FS.Body, _dim));
        if (row.Kind != ControlRowKind.HoldTime)
        {
            return RowCard(texts, selected, enabled);
        }

        var combo = control.InEffect(comboId);
        var hold = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        hold.Children.Add(Arrow("‹", combo.HoldMs > ComboSettings.MinHoldMs));
        var seconds = Block(HoldSeconds(combo.HoldMs), FS.Item, _text, bold: true, margin: Mar(10, 0, 10, 0));
        seconds.SetResourceReference(MinWidthProperty, "Size.FieldValue");
        seconds.TextAlignment = TextAlignment.Center;
        seconds.VerticalAlignment = System.Windows.VerticalAlignment.Center;
        hold.Children.Add(seconds);
        hold.Children.Add(Arrow("›", combo.HoldMs < ComboSettings.MaxHoldMs));

        var content = new DockPanel();
        DockPanel.SetDock(hold, Dock.Right);
        content.Children.Add(hold);
        content.Children.Add(texts);
        return RowCard(content, selected, enabled);
    }

    /// <summary>The line under a row's name that says what it changes, and for whom.</summary>
    private string ControlRowHelp(ControlModel control, ControlRowKind kind, string comboId)
    {
        string? profile = control.ProfileName;
        switch (kind)
        {
            case ControlRowKind.HoldTime:
                return control.IsOwn(comboId) && profile is not null
                    ? Fill("Overlay.Control.Help.HoldProfile", profile)
                    : Text("Overlay.Control.Help.HoldAll");
            case ControlRowKind.Record:
                return Text(profile is null ? "Overlay.Control.Help.RecordAll" : "Overlay.Control.Help.RecordAsk");
            case ControlRowKind.RecordForProfile:
                return Fill("Overlay.Control.Help.ForProfile", profile ?? string.Empty);
            case ControlRowKind.RecordForAll:
                return control.IsOwn(comboId) && profile is not null
                    ? Fill("Overlay.Control.Help.ForAllOwn", profile)
                    : Text("Overlay.Control.Help.ForAll");
            case ControlRowKind.UseGlobal:
                var global = ComboEdits.InEffect(control.Settings, comboId, null);
                return Fill("Overlay.Control.Help.UseGlobal", DescribeButtons(global.ToMask()));
            case ControlRowKind.ResetGlobal:
                return Text("Overlay.Control.Help.ResetGlobal");
            default:
                return string.Empty;
        }
    }

    private Border BuildComboCard(ControlModel control, string comboId, bool selected)
    {
        var combo = control.InEffect(comboId);
        bool closeGame = comboId == ControllerSettings.CloseGameComboId;

        var title = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
        title.Children.Add(Block(Text("Overlay.Control.Combo." + comboId), FS.Item, _text, bold: true));
        if (control.IsOwn(comboId))
        {
            title.Children.Add(Badge(Text("Overlay.Control.Own"), _accent, Mar(12, 0, 0, 0)));
        }

        if (closeGame && !control.CloseGameEnabled)
        {
            title.Children.Add(Badge(Text("Overlay.Control.Off"), _warn, Mar(8, 0, 0, 0)));
        }

        var texts = new StackPanel();
        texts.Children.Add(title);
        texts.Children.Add(Block(DescribeButtons(combo.ToMask()), FS.Item, _accent, bold: true, margin: Mar(0, 4, 0, 0)));
        texts.Children.Add(Block(Fill("Overlay.Control.HoldFor", HoldSeconds(combo.HoldMs)), FS.Body, _dim));

        return closeGame
            ? RowCard(texts, selected, available: true, ItemIcon(OverlayItem.CloseGame), danger: true)
            : RowCard(texts, selected, available: true, "Icon.Controller");
    }

    private void RenderRecording(ComboRecording recording, OverlayView view)
    {
        string combo = Text("Overlay.Control.Combo." + recording.ComboId);
        AddHeader(Fill("Overlay.Control.Record.Title", combo), view, Text(recording.ProfileId is null ? "Overlay.Control.Record.ForAll" : "Overlay.Control.Record.ForProfile"));

        var card = new StackPanel();
        string seconds = recording.TimeLeft is { } left ? SecondsText(left) : string.Empty;
        var hints = Hints();

        switch (recording.Stage)
        {
            case ComboRecordingStage.Releasing:
                card.Children.Add(Block(Text("Overlay.Control.Record.Releasing"), FS.Item, _text, bold: true));
                card.Children.Add(Block(Fill("Overlay.Control.Record.TimeLeft", seconds), FS.Body, _dim, margin: Mar(0, 8, 0, 0)));
                break;
            case ComboRecordingStage.Waiting:
                card.Children.Add(Block(Text("Overlay.Control.Record.Waiting"), FS.Item, _text, bold: true));
                card.Children.Add(Block(Text("Overlay.Control.Record.WaitingHelp"), FS.Body, _dim, margin: Mar(0, 8, 0, 0)));
                card.Children.Add(Block(Fill("Overlay.Control.Record.TimeLeft", seconds), FS.Body, _dim, margin: Mar(0, 8, 0, 0)));
                break;
            case ComboRecordingStage.Pressing:
                card.Children.Add(Block(Text("Overlay.Control.Record.Pressing"), FS.Item, _text, bold: true));
                card.Children.Add(Block(DescribeButtons(recording.Recorded), FS.Title, _accent, bold: true, margin: Mar(0, 12, 0, 0)));
                break;
            case ComboRecordingStage.Proposed:
                card.Children.Add(Block(Text("Overlay.Control.Record.Proposed"), FS.Item, _text, bold: true));
                card.Children.Add(Block(DescribeButtons(recording.Recorded), FS.Title, _accent, bold: true, margin: Mar(0, 12, 0, 0)));
                card.Children.Add(Block(HoldSeconds(recording.HoldMs), FS.Body, _dim, margin: Mar(0, 4, 0, 0)));
                if (recording.ComboId == ControllerSettings.OverlayComboId)
                {
                    card.Children.Add(Block(Text("Overlay.Control.Record.ConfirmNext"), FS.Body, _warn, margin: Mar(0, 12, 0, 0)));
                }

                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.Save")));
                hints.Children.Add(Hint("X", _info, Text("Overlay.Hint.RecordAgain")));
                hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Cancel")));
                break;
            case ComboRecordingStage.Rejected:
                card.Children.Add(Block(Text("Overlay.Control.Record.Rejected"), FS.Item, _warn, bold: true));
                card.Children.Add(Block(DescribeButtons(recording.Recorded), FS.Item, _accent, bold: true, margin: Mar(0, 12, 0, 0)));
                card.Children.Add(Block(DescribeIssues(recording), FS.Body, _dim, margin: Mar(0, 12, 0, 0)));
                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.RecordAgain")));
                hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Cancel")));
                break;
            case ComboRecordingStage.Confirming:
                card.Children.Add(Block(Text("Overlay.Control.Record.Confirming"), FS.Item, _text, bold: true));
                card.Children.Add(Block(DescribeButtons(recording.Recorded), FS.Title, _accent, bold: true, margin: Mar(0, 12, 0, 0)));
                var progress = new System.Windows.Controls.ProgressBar
                {
                    Minimum = 0,
                    Maximum = 1,
                    Value = recording.ConfirmProgress,
                    Margin = Mar(0, 16, 0, 0),
                    Foreground = _ok,
                    Background = _ground,
                    BorderThickness = new Thickness(0),
                };
                progress.SetResourceReference(HeightProperty, "Space.3");
                card.Children.Add(progress);
                card.Children.Add(Block(Text("Overlay.Control.Record.ConfirmHelp"), FS.Body, _dim, margin: Mar(0, 12, 0, 0)));
                card.Children.Add(Block(Fill("Overlay.Control.Record.TimeLeft", seconds), FS.Body, _dim, margin: Mar(0, 8, 0, 0)));
                break;
            default:
                break;
        }

        PanelHost.Children.Add(new Border
        {
            Margin = Mar(24, 8, 24, 0),
            Padding = Mar(24, 20, 24, 20),
            Background = _surface,
            BorderBrush = _line,
            BorderThickness = (Thickness)FindResource("Line.Thickness"),
            CornerRadius = Rad("Radius.Large"),
            Child = card,
        });
        SetFooter(hints);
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
