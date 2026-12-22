using System.Windows;
using System.Windows.Controls;
using Shouldly;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Session;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>D-OVERLAY-AVISO-INICIO: what did not work at the start of the stream is at the top of the home screen,
/// and a long one does not push the actions out of the panel.</summary>
[Collection(Sta.Collection)]
public sealed class OverlayStartNoteTests
{
    private const string Note = "When the stream started: something did not work.";

    private static readonly OverlayNowPlaying _playing = new(new OverlayGame("Ashen Keep", "Steam", null), TimeSpan.FromMinutes(134));

    /// <summary>Resolution, HDR and FPS refused at once: every item a profile fixes.</summary>
    private static readonly UserNotice[] _wholeProfile =
    [
        new(UserNotice.NotChanged, "display"), new(UserNotice.DisplayUnsupported, null, "3840", "2160"),
        new(UserNotice.NotChanged, "hdr"), new(UserNotice.HdrRefused),
        new(UserNotice.NotChanged, "fps"), new(UserNotice.FpsNoRtss),
    ];

    private static readonly string[] _allModules =
        ["launcher", "playnite-audio", "playnite-desktop", "playnite-input", "playnite-session", "silent-launchers", "session-taskbar", "session-backdrop"];

    /// <summary>Both languages, the whole profile or every module refused, on the panel of a 1080 high screen: 768 wide is
    /// 16:9, 691 is 16:10 and 576 is 4:3.</summary>
    public static TheoryData<string, bool, double> LongestNotes()
    {
        var data = new TheoryData<string, bool, double>();
        foreach (string language in new[] { "pt-BR", "en" })
        {
            foreach (double width in new[] { 768.0, 691, 576 })
            {
                data.Add(language, false, width);
                data.Add(language, true, width);
            }
        }

        return data;
    }

    [Fact]
    public void It_comes_before_the_open_game_and_the_actions()
    {
        var order = Sta.Run(() =>
        {
            var window = OverlayLayout.Open("Home", _playing, Note);
            var children = window.PanelHost.Children.OfType<Border>().ToList();
            return (
                Note: children.FindIndex(b => b.Tag as string == OverlayWindow.StartNoteTag),
                Game: children.FindIndex(b => b.Tag as string == OverlayWindow.NowPlayingTag),
                Row: children.FindIndex(b => b.Tag as string == OverlayWindow.RowTag));
        });

        order.Note.ShouldBeGreaterThan(-1);
        order.Note.ShouldBeLessThan(order.Game);
        order.Game.ShouldBeLessThan(order.Row);
    }

    [Theory]
    [InlineData("Profiles")]
    [InlineData("Problem")]
    public void The_other_tabs_do_not_repeat_it(string screen)
    {
        bool shown = Sta.Run(() => OverlayLayout.Open(screen, startNote: Note).PanelHost.Children.OfType<Border>()
            .Any(b => b.Tag as string == OverlayWindow.StartNoteTag));

        shown.ShouldBeFalse();
    }

    [Theory]
    [MemberData(nameof(LongestNotes))]
    public void The_longest_one_leaves_the_actions_and_the_other_note_in_the_panel(string language, bool everything, double width)
    {
        UserNotice[] notices = everything ? [.. _wholeProfile, .. _allModules.Select(id => new UserNotice(UserNotice.NotChanged, id))] : _wholeProfile;

        var (used, room) = Sta.Run(() =>
        {
            Sta.EnsureApplication();
            var texts = new ResourceDictionary { Source = new Uri($"pack://application:,,,/SunshineHelper;component/Localization/Strings.{language}.xaml") };
            string Text(string key) => (string)texts[key];
            string start = Text("Overlay.StartWarnings").Replace("{0}", UserNotice.Join(notices, Text), StringComparison.Ordinal);

            var window = OverlayLayout.Open("Home", _playing, start, Text("Overlay.Note.NotPausedElevated"), width);
            double needed = window.PanelHost.Children.OfType<UIElement>().Sum(child => child.DesiredSize.Height);
            return (needed, ((FrameworkElement)window.PanelHost.Parent).ActualHeight - window.FooterHost.ActualHeight);
        });

        used.ShouldBeLessThanOrEqualTo(room);
    }
}
