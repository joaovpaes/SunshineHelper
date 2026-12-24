using System.Windows.Threading;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.App.Tests.Rendering;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>D-OVERLAY-TRANCO-PLAYNITE: the tick of the overlay waited for everything else its thread had to do.</summary>
public sealed class StreamTimerTests
{
    private const int Waiting = 1000;

    [Fact]
    public void The_overlay_ticks_with_input_still_waiting() =>
        InputDoneBeforeTheTick(due =>
        {
            var ticker = new DispatcherOverlayClock(TimeProvider.System).CreateTicker(TimeSpan.FromMilliseconds(16));
            ticker.Tick += due;
            ticker.Start();
            return ticker.Stop;
        }).ShouldBe(0);

    [Fact]
    public void The_other_timers_of_a_stream_tick_with_input_still_waiting() =>
        InputDoneBeforeTheTick(due =>
        {
            var timer = StreamTimer.Every(TimeSpan.FromMilliseconds(16));
            timer.Tick += (_, _) => due();
            timer.Start();
            return timer.Stop;
        }).ShouldBe(0);

    /// <summary>The proof that the check sees the defect: a timer made with no priority waits for all of it.</summary>
    [Fact]
    public void A_timer_with_no_priority_waits_for_all_the_input() =>
        InputDoneBeforeTheTick(due =>
        {
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            timer.Tick += (_, _) => due();
            timer.Start();
            return timer.Stop;
        }).ShouldBe(Waiting);

    /// <summary>Starts a timer, lets it come due together with input that keeps coming, and counts how much of that input
    /// went ahead of the first tick.</summary>
    private static int InputDoneBeforeTheTick(Func<Action, Action> start) => Sta.Run(() =>
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var frame = new DispatcherFrame();
        int done = 0;
        int? before = null;

        void Input()
        {
            if (++done < Waiting)
            {
                _ = dispatcher.InvokeAsync(Input, DispatcherPriority.Input);
            }
        }

        Action stop = start(() =>
        {
            before ??= done;
            frame.Continue = false;
        });

        var first = new DispatcherTimer(DispatcherPriority.Loaded) { Interval = TimeSpan.FromMilliseconds(16) };
        first.Tick += (_, _) =>
        {
            first.Stop();
            _ = dispatcher.InvokeAsync(Input, DispatcherPriority.Input);
        };
        first.Start();

        // Both are late by now: Windows calls them in the same turn.
        Thread.Sleep(60);
        Dispatcher.PushFrame(frame);
        stop();
        return before ?? -1;
    });
}
