using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;
using Button = System.Windows.Controls.Button;
using Panel = System.Windows.Controls.Panel;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>E18: the Controller tab of the profile editor follows "Save" and "Cancel" like the other tabs
/// (ADR 0020, addendum E18) and is drawn as in the prototype (tela 14).</summary>
[Collection(Sta.Collection)]
public sealed class ProfileCombosTabTests : IDisposable
{
    private const string CloseGame = ControllerSettings.CloseGameComboId;
    private const string Overlay = ControllerSettings.OverlayComboId;
    private const GamepadButtons ShouldersY = GamepadButtons.LeftShoulder | GamepadButtons.RightShoulder | GamepadButtons.Y;

    private static readonly ComboSettings _own = new() { Buttons = ComboCheck.Split(ShouldersY), HoldMs = 4000 };

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-combos-" + Guid.NewGuid().ToString("N"));

    public ProfileCombosTabTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private Task<AppHost> StartAsync(ProfileControllerSettings? combos)
    {
        var profile = ProfileForm.BlankForDevice("Phone") with { Controller = combos };
        return AppHost.StartOfflineAsync(AppSettings.CreateDefault() with { Profiles = [profile], DefaultProfileId = profile.Id }, _folder);
    }

    private static FrameworkElement OpenEditor(AppHost host)
    {
        var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Profiles");
        Click((Button)content.FindName("EditProfileButton"));
        return content;
    }

    private static void Click(Button button) =>
        button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

    private static Button ComboButton(FrameworkElement content, string action, string comboId) =>
        All<Button>(content).Single(button => AutomationProperties.GetAutomationId(button) == action + "." + comboId);

    private static TextBlock Note(FrameworkElement content, string comboId) =>
        All<TextBlock>(content).Single(line => AutomationProperties.GetAutomationId(line) == "ProfileComboNote." + comboId);

    /// <summary>Everything of one type inside the rows of the tab, from top to bottom.</summary>
    private static List<T> All<T>(FrameworkElement content)
        where T : DependencyObject
    {
        var found = new List<T>();
        var pending = new Queue<DependencyObject>([(Panel)content.FindName("ProfileCombosHost")]);
        while (pending.TryDequeue(out var item))
        {
            if (item is T match)
            {
                found.Add(match);
            }

            foreach (var child in LogicalTreeHelper.GetChildren(item).OfType<DependencyObject>())
            {
                pending.Enqueue(child);
            }
        }

        return found;
    }

    private static bool Shown(FrameworkElement content, string name) => ((UIElement)content.FindName(name)).Visibility == Visibility.Visible;

    private static bool CanSave(FrameworkElement content) => ((Button)content.FindName("SaveProfileButton")).IsEnabled;

    /// <summary>Lets the screen's timers run until <paramref name="done"/> or the time is up.</summary>
    private static bool Pump(Func<bool> done)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!done() && DateTime.UtcNow < deadline)
        {
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) };
            timer.Tick += (_, _) => frame.Continue = false;
            timer.Start();
            Dispatcher.PushFrame(frame);
            timer.Stop();
        }

        return done();
    }

    /// <summary>Clicks "Record" and does with the controller what a person does: hold the buttons and let go.</summary>
    private static bool Record(FrameworkElement content, ScriptedGamepadReader pad, string comboId, GamepadButtons buttons)
    {
        string Message() => string.Concat(All<TextBlock>(content).Select(line => line.Text));
        var app = Sta.EnsureApplication();
        Click(ComboButton(content, "ProfileComboRecord", comboId));
        bool waiting = Pump(() => Message().Contains((string)app.FindResource("Overlay.Control.Record.Waiting"), StringComparison.Ordinal));
        pad.Hold(buttons);
        bool pressing = Pump(() => Message().Contains((string)app.FindResource("Overlay.Control.Record.Pressing"), StringComparison.Ordinal));
        pad.Release();
        return waiting && pressing && Pump(() => Message().Contains((string)app.FindResource("Profiles.Combos.Pending"), StringComparison.Ordinal));
    }

    private static async Task WaitUntilAsync(Func<bool> done)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!done() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task Each_combo_shows_its_buttons_its_time_and_whether_it_is_the_default_one()
    {
        var host = await StartAsync(new ProfileControllerSettings { CloseGameCombo = _own });
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = OpenEditor(host);
                return (
                    Order: All<Button>(content).Select(AutomationProperties.GetAutomationId).Where(id => id.StartsWith("ProfileComboRecord", StringComparison.Ordinal)).ToList(),
                    Glyphs: All<FrameworkElement>(content).Select(item => item.ToolTip).OfType<string>().ToList(),
                    Overlay: Note(content, Overlay).Text,
                    CloseGame: Note(content, CloseGame).Text,
                    Spoken: AutomationProperties.GetName(Note(content, CloseGame)));
            });

            seen.Order.ShouldBe(["ProfileComboRecord." + Overlay, "ProfileComboRecord." + CloseGame]);
            seen.Glyphs.ShouldBe(["LS", "RS", "Y", "LB", "RB"]);
            seen.Overlay.ShouldBe("hold 3 s · default");
            seen.CloseGame.ShouldBe("hold 4 s");
            seen.Spoken.ShouldBe("Y + LB + RB · hold 4 s");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Theory]
    [InlineData("Dark", false)]
    [InlineData("Light", false)]
    [InlineData("Dark", true)]
    public async Task The_tab_cuts_no_text_and_names_every_button(string theme, bool longerTexts)
    {
        var host = await StartAsync(new ProfileControllerSettings { CloseGameCombo = _own });
        try
        {
            var (clipped, unnamed, small, messages) = Sta.Run(() =>
            {
                Sta.UseTexts(longerTexts);
                try
                {
                    var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Profiles", theme);
                    Click((Button)content.FindName("EditProfileButton"));
                    ((System.Windows.Controls.ListBox)content.FindName("ProfileTabs")).SelectedItem = content.FindName("TabController");
                    content.UpdateLayout();
                    var page = (FrameworkElement)content.FindName("ControllerPage");
                    return (
                        VisualRules.ClippedTexts(page),
                        VisualRules.UnnamedTargets(page),
                        VisualRules.SmallTargets(page, VisualRules.MinimumTarget),
                        All<TextBlock>(content).Count(line => line.Text.Length == 0 && line.Visibility == Visibility.Visible));
                }
                finally
                {
                    Sta.UseTexts(longer: false);
                }
            });

            clipped.ShouldBeEmpty();
            unnamed.ShouldBeEmpty();
            small.ShouldBeEmpty();
            messages.ShouldBe(0);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task Going_back_to_the_global_combo_waits_for_save_and_cancel_keeps_the_own_one()
    {
        var host = await StartAsync(new ProfileControllerSettings { CloseGameCombo = _own });
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = OpenEditor(host);
                bool before = CanSave(content);
                Click(ComboButton(content, "ProfileComboUseGlobal", CloseGame));
                var changed = (Chip: Shown(content, "UnsavedChip"), Save: CanSave(content), Own: ComboButton(content, "ProfileComboUseGlobal", CloseGame).IsEnabled);
                Click((Button)content.FindName("CancelProfileButton"));
                bool asked = Shown(content, "ModalLayer");
                Click((Button)content.FindName("ModalConfirmButton"));
                Click((Button)content.FindName("EditProfileButton"));
                return (before, changed, asked, Back: ComboButton(content, "ProfileComboUseGlobal", CloseGame).IsEnabled);
            });

            seen.before.ShouldBeFalse();
            seen.changed.ShouldBe((true, true, false));
            seen.asked.ShouldBeTrue();
            seen.Back.ShouldBeTrue();
            host.Settings.Current.Profiles[0].Controller!.CloseGameCombo.ShouldBe(_own);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task Save_writes_the_change_of_the_combo()
    {
        var host = await StartAsync(new ProfileControllerSettings { CloseGameCombo = _own });
        try
        {
            Sta.Run(() =>
            {
                var content = OpenEditor(host);
                Click(ComboButton(content, "ProfileComboUseGlobal", CloseGame));
                Click((Button)content.FindName("SaveProfileButton"));
                return true;
            });

            await WaitUntilAsync(() => host.Settings.Current.Profiles[0].Controller is null);
            host.Settings.Current.Profiles[0].Controller.ShouldBeNull();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task A_recorded_combo_waits_for_save_and_recording_can_be_undone()
    {
        var host = await StartAsync(combos: null);
        var pad = new ScriptedGamepadReader();
        host.GamepadReader = pad;
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = OpenEditor(host);
                bool recorded = Record(content, pad, CloseGame, ShouldersY);
                var after = (recorded, Save: CanSave(content), Saved: host.Settings.Current.Profiles[0].Controller is not null);
                Click(ComboButton(content, "ProfileComboUseGlobal", CloseGame));
                return (after, Undone: CanSave(content));
            });

            seen.after.ShouldBe((true, true, false));
            seen.Undone.ShouldBeFalse();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task A_profile_not_saved_yet_takes_its_combos_with_the_first_save()
    {
        var host = await StartAsync(combos: null);
        var pad = new ScriptedGamepadReader();
        host.GamepadReader = pad;
        try
        {
            bool recorded = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Profiles");
                Click((Button)content.FindName("NewProfileButton"));
                ((System.Windows.Controls.TextBox)content.FindName("ProfileNameBox")).Text = "Tablet";
                bool done = Record(content, pad, CloseGame, ShouldersY);
                Click((Button)content.FindName("SaveProfileButton"));
                return done;
            });

            recorded.ShouldBeTrue();
            await WaitUntilAsync(() => host.Settings.Current.Profiles.Count == 2);
            host.Settings.Current.Profiles[1].Controller!.CloseGameCombo!.ToMask().ShouldBe(ShouldersY);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task The_global_combo_is_refused_when_the_other_combo_of_the_profile_has_its_buttons()
    {
        // The profile closes the game with the global overlay buttons, so its overlay combo cannot go back to them.
        var overlayButtons = AppSettings.CreateDefault().Controller.Overlay.Combo;
        var host = await StartAsync(new ProfileControllerSettings { CloseGameCombo = overlayButtons, OverlayCombo = _own });
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = OpenEditor(host);
                Click(ComboButton(content, "ProfileComboUseGlobal", Overlay));
                return (Own: ComboButton(content, "ProfileComboUseGlobal", Overlay).IsEnabled, Save: CanSave(content));
            });

            seen.ShouldBe((true, false));
        }
        finally
        {
            await host.DisposeAsync();
        }
    }
}
