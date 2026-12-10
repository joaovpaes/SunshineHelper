using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.App;

/// <summary>
/// The Controller screen (docs/adr/0015-overlay-pelo-controle.md, PR E): for each combo, record
/// its buttons ("hold them and let go"), change the hold time and try it on a bar. The rules
/// live in <see cref="ComboCheck"/>, <see cref="ComboRecorder"/> and <see cref="ComboHoldMeter"/>
/// (tested); this file only draws the screen and reads the controller while it is open.
/// </summary>
public partial class MainWindow
{
    private const int HoldStepMs = 500;

    private readonly DispatcherTimer _controllerTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private readonly Stopwatch _controllerClock = Stopwatch.StartNew();
    private readonly List<ComboPanel> _comboPanels = [];
    private readonly ComboRecorder _recorder = new();
    private readonly System.Windows.Controls.CheckBox _overlayEnableBox = new();
    private readonly System.Windows.Controls.CheckBox _overlayFocusBox = new();
    private readonly System.Windows.Controls.CheckBox _overlayPauseBox = new();
    private GamepadPoller? _controllerPoller;
    private bool _loadingController;
    private ComboPanel? _recording;

    /// <summary>The controls of one combo and how to read and write it in the settings.</summary>
    private sealed class ComboPanel
    {
        public ComboPanel(
            Func<ControllerSettings, ComboSettings> get,
            Func<ControllerSettings, ComboSettings, ControllerSettings> set,
            Func<ControllerSettings, ComboSettings> getOther,
            ComboSettings defaultCombo)
        {
            Get = get;
            Set = set;
            GetOther = getOther;
            DefaultCombo = defaultCombo;
        }

        public Func<ControllerSettings, ComboSettings> Get { get; }

        public Func<ControllerSettings, ComboSettings, ControllerSettings> Set { get; }

        public Func<ControllerSettings, ComboSettings> GetOther { get; }

        public ComboSettings DefaultCombo { get; }

        public TextBlock ButtonsText { get; } = new();

        public TextBlock HoldText { get; } = new();

        public TextBlock BarText { get; } = new();

        public TextBlock Message { get; } = new();

        public System.Windows.Controls.Button RecordButton { get; } = new();

        public Border Track { get; } = new();

        public Border Fill { get; } = new();

        public ComboHoldMeter? Meter { get; set; }

        public GamepadButtons MeterButtons { get; set; }

        public int MeterHoldMs { get; set; }
    }

    private void BuildControllerPanels()
    {
        AddComboPanel(
            "Controller.CloseGame.Title",
            "Controller.CloseGame.Hint",
            new ComboPanel(
                c => c.CloseGame.Combo,
                (c, combo) => c with { CloseGame = c.CloseGame with { Combo = combo } },
                c => c.Overlay.Combo,
                new CloseGameSettings().Combo));
        var overlayCard = AddComboPanel(
            "Controller.Overlay.Title",
            "Controller.Overlay.Hint",
            new ComboPanel(
                c => c.Overlay.Combo,
                (c, combo) => c with { Overlay = c.Overlay with { Combo = combo } },
                c => c.CloseGame.Combo,
                new OverlaySettings().Combo));
        AddOverlayOptions(overlayCard);
    }

    /// <summary>The overlay's switches, right under its combo: on or off, whether it takes the focus
    /// from the game (docs/adr/0015-overlay-pelo-controle.md, "Janela do overlay"), and whether it
    /// pauses the game while open (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md).</summary>
    private void AddOverlayOptions(StackPanel card)
    {
        // ADR 0019, section 5: the app only listens to the controller, so the combo's buttons also
        // reach the game and the launcher the moment they are pressed.
        card.Children.Add(Line("Controller.ComboTip", "Text.Dim", "Space.Top.4"));
        card.Children.Add(Switch(_overlayEnableBox, "Controller.Overlay.Enable", "Space.Top.4"));
        card.Children.Add(Switch(_overlayFocusBox, "Controller.Overlay.TakeFocus", "Space.Top.2"));
        card.Children.Add(Line("Controller.Overlay.TakeFocus.Hint", "Text.Dim", "Space.Top.2"));
        card.Children.Add(Switch(_overlayPauseBox, "Controller.Overlay.PauseGame", "Space.Top.4"));
        card.Children.Add(Line("Controller.Overlay.PauseGame.Hint", "Text.Dim", "Space.Top.2"));
    }

    private System.Windows.Controls.CheckBox Switch(System.Windows.Controls.CheckBox box, string textKey, string marginKey)
    {
        box.SetResourceReference(MarginProperty, marginKey);
        box.SetResourceReference(ContentControl.ContentProperty, textKey);
        box.Checked += OnOverlayOptionsChanged;
        box.Unchecked += OnOverlayOptionsChanged;
        return box;
    }

    private static TextBlock Line(string textKey, string styleKey, string? marginKey = null)
    {
        var line = new TextBlock();
        line.SetResourceReference(TextBlock.TextProperty, textKey);
        line.SetResourceReference(StyleProperty, styleKey);
        if (marginKey is not null)
        {
            line.SetResourceReference(MarginProperty, marginKey);
        }

        return line;
    }

    private static System.Windows.Controls.Button ComboButton(string textKey, string styleKey, string? marginKey = null)
    {
        var button = new System.Windows.Controls.Button();
        button.SetResourceReference(ContentControl.ContentProperty, textKey);
        button.SetResourceReference(StyleProperty, styleKey);
        button.SetResourceReference(PaddingProperty, "Space.Button");
        if (marginKey is not null)
        {
            button.SetResourceReference(MarginProperty, marginKey);
        }

        return button;
    }

    private void OnOverlayOptionsChanged(object sender, RoutedEventArgs e) => _host.Fire(OnOverlayOptionsChangedAsync(sender, e), "ui", "OnOverlayOptionsChanged");


    private async Task OnOverlayOptionsChangedAsync(object sender, RoutedEventArgs e)
    {
        if (_loadingController)
        {
            return;
        }

        bool enabled = _overlayEnableBox.IsChecked == true;
        bool takeFocus = _overlayFocusBox.IsChecked == true;
        bool pauseGame = _overlayPauseBox.IsChecked == true;
        bool saved = await TrySaveAsync(settings => settings with
        {
            Controller = settings.Controller with
            {
                Overlay = settings.Controller.Overlay with { Enabled = enabled, TakeFocus = takeFocus, PauseGame = pauseGame },
            },
        });

        ShowOverlayOptions();
        ControllerMessage.Text = saved ? string.Empty : GeneralMessage.Text;
    }

    /// <summary>Puts the saved overlay switches on screen without counting as the user changing them.</summary>
    private void ShowOverlayOptions()
    {
        _loadingController = true;
        var overlay = _host.Settings.Current.Controller.Overlay;
        _overlayEnableBox.IsChecked = overlay.Enabled;
        _overlayFocusBox.IsChecked = overlay.TakeFocus;
        _overlayPauseBox.IsChecked = overlay.PauseGame;
        _loadingController = false;
    }

    /// <summary>One card per combo, before the shared message line at the end of the screen.</summary>
    private StackPanel AddComboPanel(string titleKey, string hintKey, ComboPanel panel)
    {
        var content = new StackPanel();

        panel.ButtonsText.SetResourceReference(MarginProperty, "Space.Top.4");
        panel.ButtonsText.SetResourceReference(StyleProperty, "Text.Title");

        panel.RecordButton.SetResourceReference(StyleProperty, "Button.Primary");
        panel.RecordButton.SetResourceReference(PaddingProperty, "Space.Button");
        panel.RecordButton.SetResourceReference(ContentControl.ContentProperty, "Controller.Record");
        panel.RecordButton.Click += (_, _) => OnRecordClicked(panel);

        var reset = ComboButton("Controller.Reset", "Button.Secondary", "Space.Left.2");
        reset.Click += async (_, _) => await OnResetComboAsync(panel);

        var buttonRow = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
        buttonRow.SetResourceReference(MarginProperty, "Space.Top.4");
        buttonRow.Children.Add(panel.RecordButton);
        buttonRow.Children.Add(reset);

        var less = ComboButton("Controller.Hold.Less", "Button.Secondary", "Space.Left.3");
        less.SetResourceReference(MinWidthProperty, "Size.Control");
        less.SetResourceReference(System.Windows.Automation.AutomationProperties.NameProperty, "Controller.Hold.Less.Name");
        less.Click += async (_, _) => await OnChangeHoldAsync(panel, -HoldStepMs);
        var more = ComboButton("Controller.Hold.More", "Button.Secondary", "Space.Left.2");
        more.SetResourceReference(MinWidthProperty, "Size.Control");
        more.SetResourceReference(System.Windows.Automation.AutomationProperties.NameProperty, "Controller.Hold.More.Name");
        more.Click += async (_, _) => await OnChangeHoldAsync(panel, HoldStepMs);

        panel.HoldText.VerticalAlignment = System.Windows.VerticalAlignment.Center;
        panel.HoldText.SetResourceReference(StyleProperty, "Text.Body");
        var holdRow = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
        holdRow.SetResourceReference(MarginProperty, "Space.Top.4");
        holdRow.Children.Add(panel.HoldText);
        holdRow.Children.Add(less);
        holdRow.Children.Add(more);

        panel.Track.SetResourceReference(HeightProperty, "Space.2");
        panel.Track.SetResourceReference(MarginProperty, "Space.Top.4");
        panel.Track.SetResourceReference(Border.CornerRadiusProperty, "Radius.Small");
        panel.Track.SetResourceReference(Border.BackgroundProperty, "Brush.Line");
        panel.Fill.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
        panel.Fill.SetResourceReference(Border.CornerRadiusProperty, "Radius.Small");
        panel.Fill.Width = 0;
        panel.Fill.SetResourceReference(Border.BackgroundProperty, "Brush.Accent");
        panel.Track.Child = panel.Fill;

        panel.BarText.SetResourceReference(MarginProperty, "Space.Top.2");
        panel.BarText.SetResourceReference(StyleProperty, "Text.Dim");
        panel.Message.SetResourceReference(MarginProperty, "Space.Top.2");
        panel.Message.SetResourceReference(StyleProperty, "Text.Message");

        foreach (UIElement element in new UIElement[]
        {
            Line(titleKey, "Text.CardTitle"), Line(hintKey, "Text.Dim"), panel.ButtonsText, buttonRow, holdRow,
            panel.Track, panel.BarText, panel.Message,
        })
        {
            content.Children.Add(element);
        }

        var card = new Border { Child = content };
        card.SetResourceReference(StyleProperty, "Card");
        card.SetResourceReference(MarginProperty, "Space.Top.6");
        ControllerHost.Children.Insert(ControllerHost.Children.IndexOf(ControllerMessage), card);

        _comboPanels.Add(panel);
        return content;
    }

    private void StartControllerScreen()
    {
        ControllerMessage.Text = string.Empty;
        _recording = null;
        foreach (var panel in _comboPanels)
        {
            panel.Message.Text = string.Empty;
            panel.Meter = null;
            ShowCombo(panel);
        }

        ShowOverlayOptions();
        ShowControllerProfilesNotice();
        ShowControllerStatus();
        _controllerTimer.Start();
    }

    private void ShowControllerStatus()
    {
        bool connected = _controllerPoller is { AnyConnected: true };
        ControllerStatusText.Text = Text(connected ? "Controller.Status.Connected" : "Controller.Status.None");
        ControllerStatusDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, connected ? "Brush.Ok" : "Brush.TextMute");
    }

    private void StopControllerScreen()
    {
        _controllerTimer.Stop();
        CancelRecording();
    }

    /// <summary>Puts a combo's buttons and hold time on screen, from the saved settings.</summary>
    private void ShowCombo(ComboPanel panel)
    {
        var combo = panel.Get(_host.Settings.Current.Controller);
        panel.ButtonsText.Text = DescribeButtons(combo.ToMask());
        panel.HoldText.Text = string.Format(CultureInfo.CurrentCulture, Text("Controller.Hold"), HoldSeconds(combo.HoldMs));
        panel.BarText.Text = Text("Controller.Hold.Idle");
        panel.RecordButton.SetResourceReference(ContentControl.ContentProperty, "Controller.Record");
    }

    private static string HoldSeconds(int holdMs) =>
        (holdMs / 1000.0).ToString("0.0", CultureInfo.CurrentCulture);

    private string DescribeButtons(GamepadButtons mask)
    {
        var names = ComboCheck.Split(mask).Select(button => Text("Button." + button));
        return string.Join(" + ", names);
    }

    private string DescribeIssues(IReadOnlyList<ComboIssue> issues)
    {
        var texts = issues.Select(issue => Text("Controller.Issue." + issue));
        return Text("Controller.NotSaved") + " " + string.Join(" ", texts);
    }

    private void OnRecordClicked(ComboPanel panel)
    {
        if (_recording == panel)
        {
            CancelRecording();
            return;
        }

        CancelRecording();
        if (_controllerPoller is not { AnyConnected: true })
        {
            panel.Message.Text = Text("Controller.Record.NoController");
            return;
        }

        _recording = panel;
        _recorder.Reset();
        panel.Message.Text = string.Empty;
        panel.ButtonsText.Text = Text("Controller.Record.Prompt");
        panel.RecordButton.SetResourceReference(ContentControl.ContentProperty, "Controller.Record.Cancel");
    }

    private void CancelRecording()
    {
        if (_recording is { } panel)
        {
            _recording = null;
            ShowCombo(panel);
        }
    }

    /// <summary>One look at the controllers every 50 ms while the screen is open: records the
    /// combo, or moves the hold bars.</summary>
    private void OnControllerTick()
    {
        if (!IsVisible || ControllerCard.Visibility != Visibility.Visible)
        {
            return;
        }

        _controllerPoller ??= new GamepadPoller(_host.GamepadReader);
        var held = _controllerPoller.Read(_controllerClock.Elapsed);
        ShowControllerStatus();

        if (_recording is { } recording)
        {
            _recorder.Feed(held);
            if (_recorder.IsFinished)
            {
                _recording = null;
                SaveRecordedCombo(recording, _recorder.Recorded);
            }
            else if (_recorder.Recorded != GamepadButtons.None)
            {
                recording.ButtonsText.Text = DescribeButtons(_recorder.Recorded);
            }

            return;
        }

        foreach (var panel in _comboPanels)
        {
            UpdateHoldBar(panel, held);
        }
    }

    private void UpdateHoldBar(ComboPanel panel, GamepadButtons held)
    {
        var combo = panel.Get(_host.Settings.Current.Controller);
        var mask = combo.ToMask();
        if (panel.Meter is null || panel.MeterButtons != mask || panel.MeterHoldMs != combo.HoldMs)
        {
            panel.MeterButtons = mask;
            panel.MeterHoldMs = combo.HoldMs;
            panel.Meter = combo.HoldMs > 0 ? new ComboHoldMeter(mask, TimeSpan.FromMilliseconds(combo.HoldMs)) : null;
        }

        double progress = panel.Meter?.Update(held, _controllerClock.Elapsed) ?? 0;
        panel.Fill.Width = panel.Track.ActualWidth * progress;
        panel.BarText.Text = Text(panel.Meter is { Reached: true } ? "Controller.Hold.Reached" : "Controller.Hold.Idle");
    }

    /// <summary>Checks the rules and saves a recorded combo; with a problem, nothing is saved
    /// and the old combo stays.</summary>
    private void SaveRecordedCombo(ComboPanel panel, GamepadButtons recorded) => _host.Fire(SaveRecordedComboAsync(panel, recorded), "ui", "SaveRecordedCombo");

    private async Task SaveRecordedComboAsync(ComboPanel panel, GamepadButtons recorded)
    {
        var current = _host.Settings.Current.Controller;
        var combo = panel.Get(current);
        var issues = ComboCheck.Check(recorded, combo.HoldMs, panel.GetOther(current).ToMask());
        if (issues.Count > 0)
        {
            ShowCombo(panel);
            panel.Message.Text = DescribeIssues(issues);
            return;
        }

        var buttons = ComboCheck.Split(recorded);
        bool saved = await TrySaveAsync(settings => settings with
        {
            Controller = panel.Set(settings.Controller, panel.Get(settings.Controller) with { Buttons = buttons }),
        });

        ShowCombo(panel);
        panel.Message.Text = saved
            ? string.Format(CultureInfo.CurrentCulture, Text("Controller.Saved"), DescribeButtons(recorded))
            : GeneralMessage.Text;
    }

    private async Task OnChangeHoldAsync(ComboPanel panel, int deltaMs)
    {
        CancelRecording();
        var current = _host.Settings.Current.Controller;
        int holdMs = Math.Clamp(panel.Get(current).HoldMs + deltaMs, ComboSettings.MinHoldMs, ComboSettings.MaxHoldMs);

        bool saved = await TrySaveAsync(settings => settings with
        {
            Controller = panel.Set(settings.Controller, panel.Get(settings.Controller) with { HoldMs = holdMs }),
        });

        ShowCombo(panel);
        panel.Message.Text = saved ? string.Empty : GeneralMessage.Text;
    }

    private async Task OnResetComboAsync(ComboPanel panel)
    {
        CancelRecording();
        var current = _host.Settings.Current.Controller;
        var issues = ComboCheck.Check(panel.DefaultCombo.ToMask(), panel.DefaultCombo.HoldMs, panel.GetOther(current).ToMask());
        if (issues.Count > 0)
        {
            panel.Message.Text = DescribeIssues(issues);
            return;
        }

        var defaults = panel.DefaultCombo;
        bool saved = await TrySaveAsync(settings => settings with
        {
            Controller = panel.Set(settings.Controller, defaults),
        });

        ShowCombo(panel);
        panel.Message.Text = saved
            ? string.Format(CultureInfo.CurrentCulture, Text("Controller.Saved"), DescribeButtons(defaults.ToMask()))
            : GeneralMessage.Text;
    }
}
