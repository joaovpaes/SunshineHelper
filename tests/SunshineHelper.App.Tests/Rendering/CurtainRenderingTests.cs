using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Shouldly;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;
using SunshineHelper.Infrastructure.Transitions;
using Xunit;
using static SunshineHelper.Application.Transitions.CurtainStepState;
using static SunshineHelper.Application.Transitions.CurtainStepText;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>
/// E23b (ADR 0048, L2): the real curtain window draws the connection, start and close scenes of the prototype (screens 35, 37
/// and 40, and the questions, 38) off screen, in both themes, and matches <c>tests/ui/referencias/curtain-&lt;scene&gt;-&lt;theme&gt;-100.png</c>.
/// </summary>
[Collection(Sta.Collection)]
public sealed class CurtainRenderingTests
{
    private const int ExtendedStyleIndex = -20;
    private const int TopmostStyle = 0x00000008;

    private static readonly Size _screen = new(1920, 1080);

    public static TheoryData<string, string> Matrix()
    {
        var data = new TheoryData<string, string>();
        foreach (string scene in new[] { "Connect", "Launch", "Close", "Attention", "StillOpen", "Stuck", "EndSessionStillOpen", "Exit", "ExitConnect", "AttentionExit", "Cover", "Icon", "DeviceIcon", "DeviceImage", "Preview", "EndSession", "ClosingLeftover", "HoldsStream", "NotOver", "NotOverHeld" })
        {
            data.Add(scene, "Dark");
            data.Add(scene, "Light");
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Matrix))]
    public void Every_curtain_scene_matches_its_reference_picture(string scene, string theme)
    {
        string name = $"curtain-{scene.ToLowerInvariant()}-{theme.ToLowerInvariant()}-100";

        string? problem = Sta.Run(() => ReferencePictures.Compare(name, Draw(scene, theme)));

        (problem ?? string.Empty).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public void The_retracted_label_matches_its_reference_picture(string theme)
    {
        string name = $"curtain-retracted-{theme.ToLowerInvariant()}-100";

        string? problem = Sta.Run(() => ReferencePictures.Compare(name, DrawLabel(theme)));

        (problem ?? string.Empty).ShouldBeEmpty();
    }

    [Fact]
    public void Every_card_icon_of_a_profile_has_its_own_drawing()
    {
        int drawings = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            return ProfileCurtainSettings.IconIds
                .Select(id => System.Windows.Application.Current.FindResource(CurtainCardView.IconKey(id)))
                .OfType<Geometry>()
                .Distinct()
                .Count();
        });

        drawings.ShouldBe(ProfileCurtainSettings.IconIds.Count);
    }

    [Fact]
    public void The_saved_monitor_icon_draws_a_TV_stick() =>
        CurtainCardView.IconKey("monitor").ShouldBe("Icon.Stick");

    [Fact]
    public void The_window_never_takes_the_focus_and_lets_the_mouse_through()
    {
        bool applied = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            var window = new CurtainWindow();
            nint handle = window.PrepareHandle();
            bool result = ClickThroughWindow.IsApplied(handle) && !window.ShowActivated && !window.IsVisible;
            window.Close();
            return result;
        });

        applied.ShouldBeTrue();
    }

    [Fact]
    public void The_window_is_born_on_top_so_Windows_never_ignores_raising_it()
    {
        int style = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            var window = new CurtainWindow();
            int result = GetWindowLong(window.PrepareHandle(), ExtendedStyleIndex);
            window.Close();
            return result;
        });

        (style & TopmostStyle).ShouldBe(TopmostStyle);
    }

    [Fact]
    public void The_preview_takes_the_focus_and_the_clicks()
    {
        bool interactive = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            var window = new CurtainWindow { IsPreview = true };
            nint handle = window.PrepareHandle();
            bool result = !ClickThroughWindow.IsApplied(handle) && window.ShowActivated && window.Focusable;
            window.Close();
            return result;
        });

        interactive.ShouldBeTrue();
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint window, int index);

    private static RenderTargetBitmap Draw(string scene, string theme)
    {
        Sta.UseTheme(theme);
        Sta.UseTexts(longer: false);
        var window = new CurtainWindow { IsPreview = scene == "Preview" };
        window.ScaleTo(_screen.Height);
        window.Render(scene switch
        {
            "Cover" => View("Launch") with { Cover = new(CurtainCoverSource.Playnite, SamplePicture(480, 640)) },
            "Icon" => View("Launch") with { Cover = new(CurtainCoverSource.Icon, SamplePicture(256, 256)) },
            "DeviceIcon" => View("Connect") with { Card = new("laptop", 3, null) },
            "DeviceImage" => View("Connect") with { Card = new("tv", 1, SamplePicture(480, 640)) },
            "Preview" => View("Connect"),
            _ => View(scene),
        });

        var content = (FrameworkElement)window.Content;
        content.Measure(_screen);
        content.Arrange(new Rect(_screen));
        content.UpdateLayout();

        var bitmap = new RenderTargetBitmap((int)_screen.Width, (int)_screen.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(content);
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>Original art drawn here: the repository never carries a game's cover (ADR 0060).</summary>
    private static string SamplePicture(int width, int height)
    {
        var visual = new DrawingVisual();
        using (DrawingContext draw = visual.RenderOpen())
        {
            var sky = new LinearGradientBrush(Colors.DarkSlateBlue, Colors.Coral, 90);
            draw.DrawRectangle(width == height ? Brushes.Transparent : sky, null, new Rect(0, 0, width, height));
            draw.DrawEllipse(Brushes.Gold, null, new Point(width / 2.0, height / 2.0), width / 3.0, width / 3.0);
            draw.DrawEllipse(Brushes.DarkSlateBlue, null, new Point(width * 0.62, height * 0.42), width / 5.0, width / 5.0);
        }

        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"sunshinehelper-ui-{width}x{height}.png");
        using System.IO.FileStream stream = System.IO.File.Create(path);
        encoder.Save(stream);
        return path;
    }

    private static RenderTargetBitmap DrawLabel(string theme)
    {
        Sta.UseTheme(theme);
        Sta.UseTexts(longer: false);
        var window = new CurtainRetractedWindow();
        window.ScaleTo(_screen.Height);

        var content = (FrameworkElement)window.Content;
        content.Measure(_screen);
        content.Arrange(new Rect(content.DesiredSize));
        content.UpdateLayout();

        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(content.DesiredSize.Width), (int)Math.Ceiling(content.DesiredSize.Height), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(content);
        bitmap.Freeze();
        window.Close();
        return bitmap;
    }

    private static CurtainView View(string scene) => scene switch
    {
        "Connect" => new(CurtainKind.Connect, "Tablet", "Living room 4K HDR", null, null,
        [
            new(CurtainStepText.Resolution, Done, "3840 × 2160"),
            new(HdrOn, Done),
            new(FpsLimit, Done, "60"),
            new(PlayniteFullScreen, Running),
        ]),
        "EndSession" => new(CurtainKind.EndSession, "Tablet", null, null, null,
        [
            new(GameClosed, Done),
            new(ClosingPlaynite, Running),
            new(EndingStream, Pending),
        ], Card: new("phone", 3, null)),
        "Attention" => View("Launch") with { Attention = CurtainLauncher.Steam },
        "Exit" => View("Launch") with { Exit = CurtainExit.BackToPlaynite },
        "ExitConnect" => View("Connect") with { Exit = CurtainExit.SeeScreen },
        "AttentionExit" => View("Attention") with { Exit = CurtainExit.BackToPlaynite },
        "StillOpen" => View("Close") with
        {
            AboutGame = GameQuestion.StillOpen,
            Steps = [new(CloseRequested, Done), new(GameClosed, Running), new(PlayniteInFront, Pending)],
        },
        "Stuck" => View("Close") with
        {
            Kind = CurtainKind.GameEnded,
            AboutGame = GameQuestion.Stuck,
            Steps = [new(GameClosed, Running), new(PlayniteInFront, Pending)],
        },
        "EndSessionStillOpen" => View("EndSession") with
        {
            Game = "Ashen Keep",
            AboutGame = GameQuestion.StillOpen,
            Steps = [new(GameClosed, Running), new(ClosingPlaynite, Pending), new(EndingStream, Pending)],
        },
        "ClosingLeftover" => View("EndSession") with
        {
            Steps = [new(GameClosed, Done), new(PlayniteClosed, Done), new(CurtainStepText.ClosingLeftover, Running), new(EndingStream, Pending)],
            HeldBy = new(new ProcessIdentity(5604, "Battle.net", DateTimeOffset.UnixEpoch), "Battle.net", CurtainLauncher.BattleNet),
        },
        "HoldsStream" => View("ClosingLeftover") with
        {
            AboutGame = GameQuestion.HoldsStream,
            HeldBy = new(new ProcessIdentity(700, "editor", DateTimeOffset.UnixEpoch), "Editor", Others: 2),
        },
        "NotOver" => View("EndSession") with
        {
            Exit = CurtainExit.SeeScreen,
            Steps = [new(PlayniteClosed, Done), new(LeftoversClosed, Done), new(EndingStream, Running)],
        },
        "NotOverHeld" => View("HoldsStream") with
        {
            AboutGame = null,
            Exit = CurtainExit.SeeScreen,
            Steps = [new(GameClosed, Done), new(PlayniteClosed, Done), new(EndingStream, Running)],
        },
        "Launch" => new(CurtainKind.Launch, "Tablet", null, "Ashen Keep", "Steam",
        [
            new(PlayniteBehind, Done),
            new(LauncherInBackground, Done, "Steam"),
            new(WaitingGameWindow, Running),
            new(GameInFront, Pending),
        ]),
        _ => new(CurtainKind.Close, "Tablet", null, "Ashen Keep", "Steam",
        [
            new(CloseRequested, Done),
            new(GameClosed, Done),
            new(PlayniteInFront, Done),
        ]),
    };
}
