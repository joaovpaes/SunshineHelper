using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Monitoring;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.App;

/// <summary>The Panel screen: the state of the session, the problems found and the two buttons.</summary>
public partial class MainWindow
{
    private async Task RefreshPanelAsync()
    {
        // A slow disk must not stack up ticks, and a hidden window has nobody to show it to.
        if (_refreshing || !IsVisible)
        {
            return;
        }

        _refreshing = true;
        try
        {
            ShowPanel(await _host.Status.ReadAsync(CancellationToken.None));
        }
        finally
        {
            _refreshing = false;
        }
    }

    /// <summary>Puts a session status on the dashboard. Apart from the reading, so the L2 pictures can show any state.</summary>
    internal void ShowPanel(SessionStatus status)
    {
        var (chipText, dotBrush) = status.Kind switch
        {
            SessionStatusKind.Active => ("Panel.Chip.Active", "Brush.Info"),
            SessionStatusKind.NeedsAttention => ("Panel.Chip.NeedsAttention", "Brush.Warn"),
            _ => ("Panel.Chip.Idle", "Brush.TextMute"),
        };
        // The foot of the menu says the same on every page; idle reads as "ready".
        bool idle = chipText == "Panel.Chip.Idle";
        FootStatusText.SetResourceReference(TextBlock.TextProperty, idle ? "Nav.Foot.Ready" : chipText);
        FootDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, idle ? "Brush.Ok" : dotBrush);

        bool active = status.Kind == SessionStatusKind.Active;
        StatusChipText.Text = Text(active ? "Panel.Chip.Streaming" : chipText);
        StatusDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, dotBrush);
        HeroCard.SetResourceReference(Border.BackgroundProperty, active ? "Brush.AccentTint" : "Brush.Surface");

        string? shownProfile = status.Active?.ProfileId ?? status.ProfileId;
        StatusText.Text = status.Kind switch
        {
            SessionStatusKind.Active => string.IsNullOrEmpty(status.ClientName) ? Text("Panel.Chip.Streaming") : status.ClientName,
            SessionStatusKind.NeedsAttention => Text("Panel.Status.NeedsAttention"),
            _ => Text("Panel.Hero.Idle"),
        };
        List<string> detail = [];
        if (active)
        {
            if (Formatted("Panel.Profile", shownProfile) is { Length: > 0 } profileLine)
            {
                detail.Add(profileLine);
            }

            if (status.Since is { } since)
            {
                detail.Add(string.Format(CultureInfo.CurrentCulture, Text("Panel.Hero.Since"), since.ToLocalTime()));
            }
        }
        else if (status.Kind == SessionStatusKind.Idle)
        {
            detail.Add(Text("Panel.Hero.Idle.Detail"));
        }

        ShowOrHide(HeroDetail, HeroDetail, string.Join(" · ", detail));
        HeroActions.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        ShowBlocks(status);
        ShowOrHide(NotAppliedCallout, NotAppliedText, status.NotAppliedModules.Count == 0
            ? string.Empty
            : string.Format(
                CultureInfo.CurrentCulture,
                Text("Panel.NotApplied"),
                string.Join(", ", status.NotAppliedModules.Select(id => Text("Module." + id)))));
        ShowOrHide(RtssClosedCallout, RtssClosedText, status.Kind == SessionStatusKind.Active
            && ProfileUsesFps(shownProfile)
            && !_environment.IsRtssRunning()
                ? Text("Panel.RtssClosed")
                : string.Empty);
        LogText.Text = Text(_host.LogMonitorRunning ? "Panel.Log.On" : "Panel.Log.Off");
        if (_host.LogLevel == LogLevelVerdict.Insufficient)
        {
            LogText.Text += " " + Text("Panel.Log.LowLevel");
        }

        ShowOrHide(ProblemsCallout, ProblemsText, PanelProblems());
    }

    /// <summary>The four blocks: what is in effect now. Before a stream they show a dash.</summary>
    private void ShowBlocks(SessionStatus status)
    {
        var effect = status.Kind == SessionStatusKind.Active ? status.Active?.Environment : null;
        if (effect is null)
        {
            string dash = Text("Panel.Value.None");
            string idle = Text("Panel.Note.Idle");
            (ResolutionValue.Text, ResolutionNote.Text) = (dash, idle);
            (HdrValue.Text, HdrNote.Text) = (dash, idle);
            (FpsValue.Text, FpsNote.Text) = (dash, idle);
            (PlayniteValue.Text, PlayniteNote.Text) = (dash, idle);
            return;
        }

        (ResolutionValue.Text, ResolutionNote.Text) = effect.Resolution is { } size
            ? ($"{size.Width} × {size.Height}", Text("Panel.Note.Profile"))
            : (Text("Panel.Value.Unchanged"), Text("Panel.Note.Untouched"));
        (HdrValue.Text, HdrNote.Text) = effect.Hdr is { } hdr
            ? (Text(hdr ? "Panel.Value.On" : "Panel.Value.Off"), Text("Panel.Note.Back"))
            : (Text("Panel.Value.Unchanged"), Text("Panel.Note.Untouched"));
        (FpsValue.Text, FpsNote.Text) = effect.FpsLimit is { } fps
            ? (string.Format(CultureInfo.CurrentCulture, Text("Panel.Value.Fps"), fps), Text("Panel.Note.Rtss"))
            : (Text("Panel.Value.NoLimit"), Text("Panel.Note.Untouched"));
        (PlayniteValue.Text, PlayniteNote.Text) = _host.Settings.Current.Features.IsEnabled(FeatureCatalog.MutePlayniteDuringGameKey)
            ? (Text("Panel.Value.Muted"), Text("Panel.Note.Music"))
            : (Text("Panel.Value.Unchanged"), Text("Panel.Note.Untouched"));
    }

    private void OnOpenOverlay(object sender, RoutedEventArgs e) => _host.RequestOverlay();

    private void OnRestoreNow(object sender, RoutedEventArgs e) =>
        _host.Fire(_host.RestoreNowAsync(CancellationToken.None), "ui", "panel restore now");

    /// <summary>Sets a text and hides its place on the screen while there is nothing to say.</summary>
    private static void ShowOrHide(UIElement place, TextBlock block, string text)
    {
        block.Text = text;
        place.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>A missing Trigger first (it keeps streams from opening), then what went wrong
    /// at startup.</summary>
    private string PanelProblems()
    {
        List<string> blocks = [];
        var missing = _host.MissingTrigger.Missing;
        if (missing.Count > 0)
        {
            blocks.Add(Formatted("Panel.TriggerMissing", string.Join(", ", missing)));
        }

        string gamepad = GamepadProblems(_host.VirtualGamepad.Current.Problems);
        if (gamepad.Length > 0)
        {
            blocks.Add(gamepad);
        }

        List<string> problems = [.. _host.SettingsNotices.Concat(_host.RestoreNotices).Select(notice => notice.Render(Text))];
        if (problems.Count > 0)
        {
            blocks.Add($"{Text("Panel.Problems")}\n{string.Join('\n', problems)}");
        }

        return string.Join("\n\n", blocks);
    }

    /// <summary>CT1 (ADR 0042): what is wrong with the controller Sunshine creates, one sentence
    /// per problem, then what to do. Empty when nothing is wrong or nothing could be read.</summary>
    private string GamepadProblems(VirtualGamepadProblems problems)
    {
        if (problems == VirtualGamepadProblems.None)
        {
            return string.Empty;
        }

        List<string> lines = [Text("Panel.Gamepad.Title")];
        if (problems.HasFlag(VirtualGamepadProblems.DriverMissing))
        {
            lines.Add(Text("Panel.Gamepad.DriverMissing"));
        }

        if (problems.HasFlag(VirtualGamepadProblems.DriverOptionNotViGEm))
        {
            lines.Add(Text("Panel.Gamepad.DriverOption"));
        }

        if (problems.HasFlag(VirtualGamepadProblems.GamepadNotX360))
        {
            lines.Add(Text("Panel.Gamepad.GamepadOption"));
        }

        lines.Add(Text("Panel.Gamepad.Untouched"));
        return string.Join('\n', lines);
    }

    private bool ProfileUsesFps(string? profileId)
    {
        var profile = FindProfile(_host.Settings.Current, profileId);
        return profile is not null && profile.Display.FpsLimit.Mode != ProfileValueMode.Leave;
    }
}
