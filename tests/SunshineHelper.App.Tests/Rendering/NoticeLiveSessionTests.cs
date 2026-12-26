using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.App.Tests.Overlay;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>REF9d (ADR 0069): the two notices tell the owner of the session's state when they are on screen, and the one of the
/// controller asks it whether the curtain is up. The windows are the real ones.</summary>
[Collection(Sta.Collection)]
public sealed class NoticeLiveSessionTests
{
    private readonly LiveSessionOwner _live = new(NullDiagnosticLog.Instance);

    [Fact]
    public void The_controller_notice_waits_for_the_curtain_and_says_when_it_is_on_screen()
    {
        var gamepad = new FakeGamepad { Connected = false };

        var known = ShowOneByOne(() =>
        {
            var host = new ControllerWaitHost(new ControllerWaitNotice(gamepad), _live);
            return (host.Close,
            [
                () => _live.ScreenChanged(LiveScreens.Curtain, shown: true),
                host.StreamStarted,
                host.Step,
                () => _live.ScreenChanged(LiveScreens.Curtain, shown: false),
                host.Step,
                () => gamepad.Connected = true,
                host.Step,
                () => gamepad.Connected = false,
                host.StreamStarted,
                host.Step,

                // Another stream with the card still there: it starts again, and waits for the next look.
                host.StreamStarted,
                host.Step,
                host.StreamEnded,
            ]);
        }, queued: false);

        known.ShouldBe(
        [
            LiveScreens.Curtain,
            LiveScreens.Curtain,
            LiveScreens.Curtain,
            LiveScreens.None,
            LiveScreens.ControllerWait,
            LiveScreens.ControllerWait,
            LiveScreens.None,
            LiveScreens.None,
            LiveScreens.None,
            LiveScreens.ControllerWait,
            LiveScreens.None,
            LiveScreens.ControllerWait,
            LiveScreens.None,
        ]);
    }

    [Fact]
    public void The_controller_notice_looks_again_by_itself()
    {
        LiveScreens known = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            Sta.UseTexts(longer: false);
            var host = new ControllerWaitHost(new ControllerWaitNotice(new FakeGamepad { Connected = false }), _live);
            host.StreamStarted();
            RunQueueUntil(() => _live.Current.Screens != LiveScreens.None);
            host.Close();
            return _live.Current.Screens;
        });

        known.ShouldBe(LiveScreens.ControllerWait);
    }

    [Fact]
    public void The_alert_says_when_it_is_on_screen()
    {
        var model = new CloseGameAlertModel(new FakeTimeProvider(DateTimeOffset.UnixEpoch));

        var known = ShowOneByOne(() =>
        {
            var host = new CloseGameAlertHost(model, _live, NullDiagnosticLog.Instance, Dispatcher.CurrentDispatcher);
            return (host.Close,
            [
                // A hold that just began shows nothing yet.
                () => model.HoldStarted("Charlie", TimeSpan.FromSeconds(3)),
                model.HoldCompleted,
                model.Reset,

                // The curtain says it is under way, and the card only why it stopped.
                () => model.EndSessionStarted(covered: true),
                () => model.EndSessionCompleted(new EndSessionOutcome(EndSessionResult.GameStillOpen, "Charlie")),
                model.Reset,
            ]);
        }, queued: true);

        known.ShouldBe(
        [
            LiveScreens.None,
            LiveScreens.CloseGameAlert,
            LiveScreens.None,
            LiveScreens.None,
            LiveScreens.CloseGameAlert,
            LiveScreens.None,
        ]);
    }

    /// <summary>D-CARTAO-FECHAR-NOME-ANTIGO: a window that is only hidden keeps its last picture, and Windows shows it until the new
    /// one is drawn, so the card came back with the name of the game closed before. A new window has nothing old to show.</summary>
    [Fact]
    public void A_card_that_leaves_the_screen_leaves_no_window_behind()
    {
        var model = new CloseGameAlertModel(new FakeTimeProvider(DateTimeOffset.UnixEpoch));
        var gamepad = new FakeGamepad { Connected = false };

        var windows = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            var found = new List<int>();
            var alert = new CloseGameAlertHost(model, _live, NullDiagnosticLog.Instance, Dispatcher.CurrentDispatcher);
            model.RoundStartedFromOverlay("Charlie");
            RunQueueUntil(() => _live.Current.Screens.HasFlag(LiveScreens.CloseGameAlert));
            found.Add(Cards());
            model.Reset();
            RunQueueUntil(() => _live.Current.Screens == LiveScreens.None);
            found.Add(Cards());

            var controller = new ControllerWaitHost(new ControllerWaitNotice(gamepad), _live);
            controller.StreamStarted();
            controller.Step();
            found.Add(Cards());
            gamepad.Connected = true;
            controller.Step();
            found.Add(Cards());

            alert.Close();
            controller.Close();
            return found;
        });

        windows.ShouldBe([1, 0, 1, 0]);
    }

    /// <summary>The blink has no end of its own: on a window that is gone it would keep the drawing awake.</summary>
    [Fact]
    public void The_blinking_icon_stops_with_its_window()
    {
        bool moving = Sta.Run(() =>
        {
            Sta.EnsureApplication();
            var window = new CloseGameAlertWindow();
            window.RenderControllerOff();
            UIElement icon = ((Border)window.Content).Child;
            window.Close();
            return icon.HasAnimatedProperties;
        });

        moving.ShouldBeFalse();
    }

    /// <summary>An error in the queue of the window's thread used to appear only when the memory was cleaned, if ever (REF4).</summary>
    [Fact]
    public void An_alert_that_fails_is_told_in_the_log_at_once()
    {
        var log = new ListDiagnosticLog();
        var model = new CloseGameAlertModel(new FakeTimeProvider(DateTimeOffset.UnixEpoch));

        Sta.Run(() =>
        {
            var host = new CloseGameAlertHost(model, new LiveSessionOwner(new BrokenLog()), log, Dispatcher.CurrentDispatcher);
            model.EndSessionStarted();
            RunQueueUntil(() => log.Entries.Count > 0);
            host.Close();
            return true;
        });

        log.Contains(DiagnosticLevel.Error, "[9010] show the alert failed in the background: InvalidOperationException: broken").ShouldBeTrue();
    }

    /// <summary>How many windows of the card this thread has, on screen or hidden.</summary>
    private static int Cards() => PresentationSource.CurrentSources.OfType<HwndSource>()
        .Count(source => source.Dispatcher == Dispatcher.CurrentDispatcher && source.RootVisual is CloseGameAlertWindow);

    /// <summary>What the owner knows after each step.</summary>
    /// <param name="start">Makes the notice, and gives its end and the steps.</param>
    /// <param name="queued">The notice hears of the steps through the queue of the window's thread. The one of the controller does
    /// not: its queue only has its real timer, which on a slow computer would look between two steps.</param>
    private List<LiveScreens> ShowOneByOne(Func<(Action Close, Action[] Steps)> start, bool queued) => Sta.Run(() =>
    {
        Sta.UseTheme("Dark");
        Sta.UseTexts(longer: false);
        var known = new List<LiveScreens>();
        (Action close, Action[] steps) = start();
        foreach (Action step in steps)
        {
            step();
            if (queued)
            {
                RunQueueUntil(() => true);
            }

            known.Add(_live.Current.Screens);
        }

        close();
        return known;
    });

    /// <summary>Runs what is queued for the thread of the window, timers included, until <paramref name="done"/>.</summary>
    private static void RunQueueUntil(Func<bool> done)
    {
        long begin = Stopwatch.GetTimestamp();
        var frame = new DispatcherFrame();
        var look = new DispatcherTimer(
            TimeSpan.FromMilliseconds(10),
            DispatcherPriority.Background,
            (_, _) => frame.Continue = !done() && Stopwatch.GetElapsedTime(begin) < TimeSpan.FromSeconds(30),
            Dispatcher.CurrentDispatcher);
        Dispatcher.PushFrame(frame);
        look.Stop();
    }

    private sealed class BrokenLog : IDiagnosticLog
    {
        public void Write(DiagnosticLevel level, string area, string message) => throw new InvalidOperationException("broken");
    }
}
