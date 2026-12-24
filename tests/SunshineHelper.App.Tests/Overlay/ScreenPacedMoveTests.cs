using Shouldly;
using SunshineHelper.Application.Tests.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>D-OVERLAY-FECHAR-TRAVA: the slide takes one step for each refresh of the screen.</summary>
public sealed class ScreenPacedMoveTests
{
    private static readonly TimeSpan _length = TimeSpan.FromMilliseconds(600);

    private readonly FakeTimeProvider _time = new(DateTimeOffset.UnixEpoch);
    private readonly List<double> _steps = [];
    private int _frames;

    [Fact]
    public async Task Each_refresh_of_the_screen_is_one_step()
    {
        bool ended = await Move(frame: _ => TimeSpan.FromMilliseconds(100)).RunAsync();

        ended.ShouldBeTrue();
        _steps.ShouldBe([0, 1 / 6d, 2 / 6d, 3 / 6d, 4 / 6d, 5 / 6d, 1], 0.0001);
        _frames.ShouldBe(_steps.Count);
    }

    /// <summary>A move over a busy window keeps its length: it skips steps instead of ending later.</summary>
    [Fact]
    public async Task A_late_frame_does_not_make_the_move_longer()
    {
        await Move(frame: n => TimeSpan.FromMilliseconds(n == 2 ? 450 : 100)).RunAsync();

        _steps.ShouldBe([0, 450 / 600d, 550 / 600d, 1], 0.0001);
    }

    /// <summary>What the window takes before the first frame is not taken from the move.</summary>
    [Fact]
    public async Task The_move_is_counted_from_its_first_step()
    {
        await Move(frame: n => TimeSpan.FromMilliseconds(n == 1 ? 5000 : 300)).RunAsync();

        _steps.ShouldBe([0, 0.5, 1], 0.0001);
    }

    [Fact]
    public async Task The_last_step_is_the_end_of_the_move()
    {
        await Move(frame: _ => TimeSpan.FromMilliseconds(599)).RunAsync();

        _steps[^1].ShouldBe(1);
    }

    [Fact]
    public async Task A_move_that_was_stopped_draws_nothing_more()
    {
        ScreenPacedMove? move = null;
        move = Move(frame: n =>
        {
            if (n == 3)
            {
                move!.Stop();
            }

            return TimeSpan.FromMilliseconds(100);
        });

        bool ended = await move.RunAsync();

        ended.ShouldBeFalse();
        _steps.Count.ShouldBe(2);
    }

    /// <summary>Windows may hold the wait while the screen changes: the window on its way out never stays over the game.</summary>
    [Fact]
    public async Task A_refresh_that_never_comes_does_not_hold_the_move()
    {
        var never = new TaskCompletionSource();
        int asked = 0;
        var move = new ScreenPacedMove(
            TimeSpan.FromMilliseconds(250),
            _steps.Add,
            () =>
            {
                asked++;
                return never.Task;
            },
            TimeProvider.System);

        bool ended = await move.RunAsync().WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        ended.ShouldBeTrue();
        _steps[^1].ShouldBe(1);
        asked.ShouldBe(1);
    }

    [Fact]
    public async Task A_refresh_that_breaks_ends_the_move_with_its_error()
    {
        // Only the first one breaks: a move that lost the error gets to its end, and the test fails instead of never ending.
        var move = new ScreenPacedMove(
            _length,
            _steps.Add,
            () =>
            {
                _time.Now += _length;
                return ++_frames == 1 ? Task.FromException(new InvalidOperationException("no screen")) : Task.CompletedTask;
            },
            _time);

        (await Should.ThrowAsync<InvalidOperationException>(move.RunAsync)).Message.ShouldBe("no screen");
    }

    private ScreenPacedMove Move(Func<int, TimeSpan> frame) => new(
        _length,
        _steps.Add,
        () =>
        {
            _time.Now += frame(++_frames);
            return Task.CompletedTask;
        },
        _time);
}
