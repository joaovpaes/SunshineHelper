using System.Windows.Media;
using System.Windows.Threading;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Tests.Session;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>D-OVERLAY-FECHAR-TRAVA: the real window sliding in and out, at the pace of the screen.</summary>
[Collection(Sta.Collection)]
public sealed class OverlaySlideTests
{
    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(5);

    [Fact]
    public void The_panel_comes_to_its_place_and_leaves()
    {
        var (place, seen, away, faded, width, lines) = Sta.Run(() =>
        {
            var lines = new List<string>();
            var window = Window(lines);
            window.Open(takeFocus: false);
            PumpUntil(() => lines.Count == 1);
            double place = X(window), seen = window.Root.Opacity;
            bool closed = false;
            window.Closed += (_, _) => closed = true;
            window.Dismiss();
            PumpUntil(() => closed);
            return (place, seen, X(window), window.Root.Opacity, window.PanelBorder.Width, lines);
        });

        place.ShouldBe(0);
        seen.ShouldBe(1);
        away.ShouldBe(-width);
        faded.ShouldBe(0);
        lines.Count.ShouldBe(2);
        lines[0].ShouldStartWith("slide in: ");
        lines[1].ShouldStartWith("slide out: ");
    }

    /// <summary>Closed while it still comes in: the panel leaves from where it is, and the way in does not pull it back.</summary>
    [Fact]
    public void The_way_out_takes_the_place_of_the_way_in()
    {
        var (from, places, closed, lines) = Sta.Run(() =>
        {
            var lines = new List<string>();
            var window = Window(lines);
            window.Open(takeFocus: false);
            PumpUntil(() => X(window) > -window.PanelBorder.Width);
            double from = X(window);
            var places = new List<double>();
            ((TranslateTransform)window.PanelBorder.RenderTransform).Changed += (_, _) => places.Add(X(window));
            bool closed = false;
            window.Closed += (_, _) => closed = true;
            window.Dismiss();
            PumpUntil(() => closed);
            return (from, places, closed, lines);
        });

        closed.ShouldBeTrue();
        places.ShouldNotBeEmpty();
        places.ShouldAllBe(x => x <= from);
        places.ShouldBeInOrder(SortDirection.Descending);
        lines.ShouldHaveSingleItem().ShouldStartWith("slide out: ");
    }

    /// <summary>What waits for the end of the way out goes on only with the window closed, animated or not.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_window_is_gone_only_when_it_is_closed(bool animates)
    {
        var (before, closedWhenGone) = Sta.Run(() =>
        {
            var window = Window([]);
            window.Animates = animates;
            IOverlaySurface surface = window;
            window.Open(takeFocus: false);
            bool closed = false;
            window.Closed += (_, _) => closed = true;
            Task gone = surface.WaitUntilGoneAsync();
            surface.Close();
            bool before = gone.IsCompleted && !closed;
            PumpUntil(() => gone.IsCompleted);
            return (before, gone.IsCompleted && closed);
        });

        before.ShouldBeFalse();
        closedWhenGone.ShouldBeTrue();
    }

    [Fact]
    public void A_window_closed_at_once_stops_its_move()
    {
        var (before, after) = Sta.Run(() =>
        {
            var window = Window([]);
            window.Open(takeFocus: false);
            PumpUntil(() => X(window) > -window.PanelBorder.Width);
            window.Close();
            double before = X(window);
            PumpFor(TimeSpan.FromMilliseconds(100));
            return (before, X(window));
        });

        after.ShouldBe(before);
    }

    /// <summary>A move that breaks is told, and the window never stays over the game.</summary>
    [Fact]
    public void A_way_out_that_breaks_still_closes_the_window()
    {
        var errors = new ListDiagnosticLog();
        bool closed = Sta.Run(() =>
        {
            var window = Window([], errors);
            window.Open(takeFocus: false);
            bool closed = false;
            window.Closed += (_, _) => closed = true;
            window.Resources["Motion.Overlay"] = "not a time";
            window.Dismiss();
            PumpUntil(() => closed);
            return closed;
        });

        closed.ShouldBeTrue();
        errors.Entries.ShouldHaveSingleItem().Message.ShouldContain("slide out");
    }

    /// <summary>The window as the app makes it, beside the screen: nobody sees the test.</summary>
    private static OverlayWindow Window(List<string> lines, ListDiagnosticLog? errors = null)
    {
        Sta.UseTheme("Dark");
        Sta.UseTexts(longer: false);
        var window = (OverlayWindow)new WindowsOverlayDesktop(lines.Add, null, errors).CreateSurface(name => name ?? string.Empty, cover: null);
        window.Animates = true;
        window.Left = System.Windows.SystemParameters.VirtualScreenLeft - (2 * window.Width);
        return window;
    }

    private static double X(OverlayWindow window) => (window.PanelBorder.RenderTransform as TranslateTransform)?.X ?? 0;

    private static void PumpFor(TimeSpan time)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        PumpUntil(() => clock.Elapsed >= time);
    }

    private static void PumpUntil(Func<bool> done)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var frame = new DispatcherFrame();
        var look = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(5) };
        look.Tick += (_, _) => frame.Continue = !done() && clock.Elapsed < _limit;
        look.Start();
        Dispatcher.PushFrame(frame);
        look.Stop();
    }
}
