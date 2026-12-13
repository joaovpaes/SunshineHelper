using System.Windows;
using System.Windows.Controls;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Domain.Settings;
using Xunit;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using ListBox = System.Windows.Controls.ListBox;
using TextBox = System.Windows.Controls.TextBox;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>E18n: the Profiles screen as in the prototype: a card per profile, the summary of the
/// chosen one, and the form behind "Edit profile".</summary>
[Collection(Sta.Collection)]
public sealed class ProfilesPageTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-profiles-" + Guid.NewGuid().ToString("N"));

    public ProfilesPageTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static ClientProfile Living() => new()
    {
        Id = "sala-4k",
        Name = "Sala 4K HDR",
        Match = new ClientMatchRule { ClientNames = ["XBOX"] },
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.Fixed, FixedValue = new Resolution(3840, 2160) },
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.Fixed, FixedValue = true },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.Fixed, FixedValue = 60 },
        },
    };

    private static ClientProfile Handheld() => Living() with
    {
        Id = "portatil",
        Name = "Portátil",
        Match = new ClientMatchRule { ClientNames = ["Celular"] },
        RevertOnDisconnect = true,
    };

    private async Task<AppHost> StartAsync(params ClientProfile[] profiles) =>
        await AppHost.StartOfflineAsync(AppSettings.CreateDefault() with { Profiles = profiles }, _folder);

    private static string TextOf(FrameworkElement content, string name) => ((TextBlock)content.FindName(name)).Text;

    private static Visibility VisibilityOf(FrameworkElement content, string name) => ((UIElement)content.FindName(name)).Visibility;

    [Fact]
    public async Task There_is_a_card_per_profile_and_the_summary_shows_the_first_one()
    {
        var host = await StartAsync(Living(), Handheld());
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Profiles");
                var list = (ListBox)content.FindName("ProfileList");
                return (
                    Cards: list.Items.Count,
                    Selected: ((ListBoxItem)list.SelectedItem).Tag,
                    Name: TextOf(content, "SummaryName"),
                    Resolution: TextOf(content, "SummaryResolution"),
                    Fps: TextOf(content, "SummaryFps"),
                    When: TextOf(content, "SummaryWhen"),
                    Overview: VisibilityOf(content, "ProfilesOverview"),
                    Editor: VisibilityOf(content, "ProfileEditor"),
                    NewButton: VisibilityOf(content, "NewProfileButton"));
            });

            seen.Cards.ShouldBe(2);
            seen.Selected.ShouldBe("sala-4k");
            seen.Name.ShouldBe("Sala 4K HDR");
            seen.Resolution.ShouldBe("3840 × 2160");
            seen.Fps.ShouldBe("60 FPS");
            seen.When.ShouldContain("XBOX");
            seen.Overview.ShouldBe(Visibility.Visible);
            seen.Editor.ShouldBe(Visibility.Collapsed);
            seen.NewButton.ShouldBe(Visibility.Visible);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task Choosing_another_card_changes_the_summary()
    {
        var host = await StartAsync(Living(), Handheld());
        try
        {
            string name = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Profiles");
                ((ListBox)content.FindName("ProfileList")).SelectedIndex = 1;
                return TextOf(content, "SummaryName");
            });

            name.ShouldBe("Portátil");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task Without_profiles_the_screen_says_so_and_hides_the_summary()
    {
        var host = await StartAsync();
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Profiles");
                return (Empty: VisibilityOf(content, "ProfilesEmpty"), Summary: VisibilityOf(content, "ProfileSummaryCard"));
            });

            seen.Empty.ShouldBe(Visibility.Visible);
            seen.Summary.ShouldBe(Visibility.Collapsed);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task Edit_opens_the_form_of_the_chosen_profile_and_back_returns_to_the_cards()
    {
        var host = await StartAsync(Living());
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Profiles");
                Click(content, "EditProfileButton");
                var editing = (Name: ((TextBox)content.FindName("ProfileNameBox")).Text, Editor: VisibilityOf(content, "ProfileEditor"), NewButton: VisibilityOf(content, "NewProfileButton"));
                Click(content, "ProfileBackButton");
                return (editing, Overview: VisibilityOf(content, "ProfilesOverview"));
            });

            seen.editing.Name.ShouldBe("Sala 4K HDR");
            seen.editing.Editor.ShouldBe(Visibility.Visible);
            seen.editing.NewButton.ShouldBe(Visibility.Collapsed);
            seen.Overview.ShouldBe(Visibility.Visible);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task Duplicate_opens_an_unsaved_copy_without_device_names()
    {
        var host = await StartAsync(Living());
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Profiles");
                Click(content, "DuplicateProfileButton");
                return (
                    Name: ((TextBox)content.FindName("ProfileNameBox")).Text,
                    Clients: ((TextBox)content.FindName("ProfileClientsBox")).Text,
                    Delete: ((Button)content.FindName("DeleteProfileButton")).IsEnabled,
                    Editor: VisibilityOf(content, "ProfileEditor"));
            });

            seen.Name.ShouldContain("Sala 4K HDR");
            seen.Name.ShouldNotBe("Sala 4K HDR");
            seen.Clients.ShouldBeEmpty();
            seen.Delete.ShouldBeFalse("a copy is not saved yet");
            seen.Editor.ShouldBe(Visibility.Visible);
            host.Settings.Current.Profiles.Count.ShouldBe(1);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task New_profile_opens_a_blank_form()
    {
        var host = await StartAsync(Living());
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Profiles");
                Click(content, "NewProfileButton");
                return (Name: ((TextBox)content.FindName("ProfileNameBox")).Text, Editor: VisibilityOf(content, "ProfileEditor"));
            });

            seen.Name.ShouldBeEmpty();
            seen.Editor.ShouldBe(Visibility.Visible);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task The_editor_shows_one_tab_at_a_time_and_opens_on_the_first()
    {
        var host = await StartAsync(Living());
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Profiles");
                Click(content, "EditProfileButton");
                var first = Pages(content);
                ((ListBox)content.FindName("ProfileTabs")).SelectedIndex = 2;
                var second = Pages(content);
                Click(content, "CancelProfileButton");
                var header = VisibilityOf(content, "PageHeader");
                Click(content, "EditProfileButton");
                return (first, second, header, Reopened: Pages(content));
            });

            seen.first.ShouldBe("IdentityPage");
            seen.second.ShouldBe("ScreenPage");
            seen.header.ShouldBe(Visibility.Visible);
            seen.Reopened.ShouldBe("IdentityPage");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task Hdr_and_the_curtain_switch_are_shown_and_saved()
    {
        var host = await StartAsync(Living());
        try
        {
            var shown = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Profiles");
                Click(content, "EditProfileButton");
                var hdr = (ListBox)content.FindName("HdrModeBox");
                var curtain = (CheckBox)content.FindName("ShowCurtainBox");
                var before = (Hdr: ((ListBoxItem)hdr.SelectedItem).Tag, Curtain: curtain.IsChecked);
                hdr.SelectedIndex = 2; // Off
                curtain.IsChecked = false;
                Click(content, "SaveProfileButton");
                return before;
            });

            shown.Hdr.ShouldBe("On");
            shown.Curtain.ShouldBe(true);

            // The screen saves without blocking: the file is written a moment after the click.
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (host.Settings.Current.Profiles[0].Curtain.Show && DateTime.UtcNow < deadline)
            {
                await Task.Delay(20, TestContext.Current.CancellationToken);
            }

            var saved = host.Settings.Current.Profiles.ShouldHaveSingleItem();
            saved.Display.Hdr.Mode.ShouldBe(ProfileValueMode.Fixed);
            saved.Display.Hdr.FixedValue.ShouldBeFalse();
            saved.Curtain.Show.ShouldBeFalse();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task A_recent_device_is_added_to_the_names_only_once()
    {
        var host = await StartAsync(Living());
        try
        {
            await host.Devices.RecordConnectionAsync("Celular", null, default, CancellationToken.None);

            string names = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Profiles");
                Click(content, "EditProfileButton");
                var chip = ((WrapPanel)content.FindName("RecentClients")).Children.OfType<Button>().Single();
                chip.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                chip.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                return ((TextBox)content.FindName("ProfileClientsBox")).Text;
            });

            names.ShouldBe("XBOX" + Environment.NewLine + "Celular");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    private static readonly string[] _editorPages = ["IdentityPage", "CardPage", "ScreenPage", "ControllerPage", "BehaviorPage"];

    private static string Pages(FrameworkElement content) => string.Join(
        ",",
        _editorPages.Where(page => VisibilityOf(content, page) == Visibility.Visible));

    private static void Click(FrameworkElement content, string name) =>
        ((Button)content.FindName(name)).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
}
