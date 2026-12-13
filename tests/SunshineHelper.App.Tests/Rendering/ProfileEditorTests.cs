using System.Windows;
using System.Windows.Controls;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Domain.Settings;
using Xunit;
using Button = System.Windows.Controls.Button;
using ListBox = System.Windows.Controls.ListBox;
using TextBox = System.Windows.Controls.TextBox;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>E18s2: what the profile editor says about edits not saved yet, what is wrong and
/// what it asks before losing or deleting something (protótipo, telas 13 and 16).</summary>
[Collection(Sta.Collection)]
public sealed class ProfileEditorTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-editor-" + Guid.NewGuid().ToString("N"));

    public ProfileEditorTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static ClientProfile Profile(string id, string name, string device) => new()
    {
        Id = id,
        Name = name,
        Match = new ClientMatchRule { ClientNames = [device] },
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.Leave },
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.Leave },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.Fixed, FixedValue = 60 },
        },
    };

    private async Task<AppHost> StartAsync(params ClientProfile[] profiles) =>
        await AppHost.StartOfflineAsync(
            AppSettings.CreateDefault() with { Profiles = profiles, DefaultProfileId = profiles[0].Id }, _folder);

    private Task<AppHost> StartTwoAsync() => StartAsync(Profile("sala", "Sala", "XBOX"), Profile("deck", "Deck", "Steam Deck"));

    private static FrameworkElement OpenEditor(AppHost host, int card = 0)
    {
        var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Profiles");
        ((ListBox)content.FindName("ProfileList")).SelectedIndex = card;
        Click(content, "EditProfileButton");
        return content;
    }

    private static void Click(FrameworkElement content, string name) =>
        ((Button)content.FindName(name)).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

    private static void Type(FrameworkElement content, string box, string text) => ((TextBox)content.FindName(box)).Text = text;

    private static bool Shown(FrameworkElement content, string name) => ((UIElement)content.FindName(name)).Visibility == Visibility.Visible;

    private static bool Enabled(FrameworkElement content, string name) => ((UIElement)content.FindName(name)).IsEnabled;

    [Fact]
    public async Task Save_turns_on_with_a_change_and_off_when_it_is_undone()
    {
        var host = await StartTwoAsync();
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = OpenEditor(host);
                var untouched = (Chip: Shown(content, "UnsavedChip"), Save: Enabled(content, "SaveProfileButton"));
                Type(content, "ProfileNameBox", "Sala 4K");
                var changed = (Chip: Shown(content, "UnsavedChip"), Save: Enabled(content, "SaveProfileButton"));
                Type(content, "ProfileNameBox", "Sala");
                return (untouched, changed, Undone: Enabled(content, "SaveProfileButton"));
            });

            seen.untouched.ShouldBe((false, false));
            seen.changed.ShouldBe((true, true));
            seen.Undone.ShouldBeFalse();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task A_wrong_value_shows_under_the_field_on_its_tab_and_beside_it()
    {
        var host = await StartTwoAsync();
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = OpenEditor(host);
                Type(content, "FpsBox", "2000");
                return (
                    Line: Shown(content, "FpsError"),
                    Dot: Shown(content, "ScreenDot"),
                    Other: Shown(content, "IdentityDot"),
                    ToFix: ((TextBlock)content.FindName("ToFixText")).Text,
                    Save: Enabled(content, "SaveProfileButton"));
            });

            seen.Line.ShouldBeTrue();
            seen.Dot.ShouldBeTrue();
            seen.Other.ShouldBeFalse();
            seen.ToFix.ShouldNotBeEmpty();
            seen.Save.ShouldBeFalse();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task Leaving_with_changes_asks_and_keeps_or_discards_them()
    {
        var host = await StartTwoAsync();
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = OpenEditor(host);
                Type(content, "ProfileNameBox", "Outro");
                Click(content, "CancelProfileButton");
                bool asked = Shown(content, "ModalLayer");
                Click(content, "ModalCancelButton");
                var kept = (Editor: Shown(content, "ProfileEditor"), Name: ((TextBox)content.FindName("ProfileNameBox")).Text);
                Click(content, "ProfileBackButton");
                Click(content, "ModalConfirmButton");
                return (asked, kept, Left: Shown(content, "ProfilesOverview"), Modal: Shown(content, "ModalLayer"));
            });

            seen.asked.ShouldBeTrue();
            seen.kept.ShouldBe((true, "Outro"));
            seen.Left.ShouldBeTrue();
            seen.Modal.ShouldBeFalse();
            host.Settings.Current.Profiles[0].Name.ShouldBe("Sala");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task The_side_menu_also_asks_before_losing_changes()
    {
        var host = await StartTwoAsync();
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = OpenEditor(host);
                var nav = (ListBox)content.FindName("NavList");
                Type(content, "ProfileNameBox", "Outro");
                nav.SelectedItem = content.FindName("NavPanel");
                var asking = (Stayed: nav.SelectedItem == content.FindName("NavProfiles"), Asked: Shown(content, "ModalLayer"), Name: ((TextBox)content.FindName("ProfileNameBox")).Text);
                Click(content, "ModalConfirmButton");

                // The answer is delivered through the dispatcher.
                content.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                return (asking, Panel: Shown(content, "PanelCard"), Profiles: Shown(content, "ProfilesCard"));
            });

            seen.asking.ShouldBe((true, true, "Outro"));
            seen.Panel.ShouldBeTrue();
            seen.Profiles.ShouldBeFalse();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task Deleting_says_where_the_device_goes_and_only_deletes_when_confirmed()
    {
        var host = await StartTwoAsync();
        try
        {
            string text = Sta.Run(() =>
            {
                var content = OpenEditor(host, card: 1);
                Click(content, "DeleteProfileButton");
                string asked = ((TextBlock)content.FindName("ModalText")).Text;
                Click(content, "ModalCancelButton");
                host.Settings.Current.Profiles.Count.ShouldBe(2);
                Click(content, "DeleteProfileButton");
                Click(content, "ModalConfirmButton");
                content.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                return asked;
            });

            text.ShouldContain("Steam Deck");
            text.ShouldContain("Sala");

            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (host.Settings.Current.Profiles.Count > 1 && DateTime.UtcNow < deadline)
            {
                await Task.Delay(20, TestContext.Current.CancellationToken);
            }

            host.Settings.Current.Profiles.ShouldHaveSingleItem().Id.ShouldBe("sala");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task The_side_column_follows_the_fields_before_saving()
    {
        var host = await StartTwoAsync();
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = OpenEditor(host);
                string Heading() => ((TextBlock)content.FindName("PreviewTitle")).Text;
                string Chips() => string.Join("|", ((WrapPanel)content.FindName("PreviewChips")).Children
                    .Cast<Border>().Select(chip => ((TextBlock)chip.Child).Text));
                var before = (Heading: Heading(), Chips: Chips());
                Type(content, "ProfileClientsBox", "Tablet");
                Type(content, "FpsBox", "120");
                return (before, after: (Heading: Heading(), Chips: Chips()));
            });

            seen.before.Heading.ShouldContain("XBOX");
            seen.before.Chips.ShouldBe("60 FPS");
            seen.after.Heading.ShouldContain("Tablet");
            seen.after.Chips.ShouldBe("120 FPS");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task See_the_curtain_draws_the_fields_not_saved_yet_in_a_window_that_can_be_closed()
    {
        var host = await StartTwoAsync();
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = OpenEditor(host);
                Type(content, "ProfileClientsBox", "Tablet");
                Type(content, "FpsBox", "120");
                var curtain = ((MainWindow)Window.GetWindow(content)).CreateCurtainPreview();
                var result = (
                    curtain.IsPreview,
                    Heading: ((TextBlock)curtain.FindName("Heading")).Text,
                    Lines: ((StackPanel)curtain.FindName("Steps")).Children.Count,
                    Hint: ((UIElement)curtain.FindName("CloseHint")).Visibility);
                curtain.Close();
                return result;
            });

            seen.IsPreview.ShouldBeTrue();
            seen.Heading.ShouldContain("Tablet");
            seen.Lines.ShouldBe(2);
            seen.Hint.ShouldBe(Visibility.Visible);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task The_last_profile_cannot_be_deleted()
    {
        var host = await StartAsync(Profile("sala", "Sala", "XBOX"));
        try
        {
            Sta.Run(() => Enabled(OpenEditor(host), "DeleteProfileButton")).ShouldBeFalse();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }
}
