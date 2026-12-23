using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>REF8: the limits of a round of the close-game combo and of the "close window" shortcut, what one round leaves for
/// the next, and the lines both write.</summary>
public sealed class CloseGameLimitsTests : CloseGameServiceTest
{
    [Fact]
    public void The_limits_of_a_round_are_these()
    {
        CloseGameService.ConfirmWindow.ShouldBe(TimeSpan.FromSeconds(15));
        CloseGameService.Cooldown.ShouldBe(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task The_confirmation_ends_exactly_at_its_limit()
    {
        await HoldAsync();
        _service.PendingConfirmation.ShouldBe(_game);

        Advance(CloseGameService.ConfirmWindow);

        _service.PendingConfirmation.ShouldBeNull();
        (await WatchAsync()).ShouldBeNull();
        _env.Calls.Count(call => call.StartsWith("wait:", StringComparison.Ordinal)).ShouldBe(1, "only the wait of the round itself");
        (await HoldAsync()).Result.ShouldBe(CloseGameResult.AwaitingConfirmation, "it starts over");
        _env.Calls.ShouldNotContain("killTree:200");
    }

    [Fact]
    public async Task The_pause_after_a_round_ends_exactly_at_its_limit()
    {
        _env.ClosesPolitely.Add(_game.Id);
        await HoldAsync();
        ProcessIdentity next = _env.Start(201, "Echo", _sessionStart.AddMinutes(2));
        _env.Focus(next);
        (await HoldAsync()).Result.ShouldBe(CloseGameResult.CoolingDown);

        Advance(CloseGameService.Cooldown);

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        _log.Lines(DiagnosticEvents.CloseIgnored).ShouldBe(["combo ignored: pause after the last round"]);
    }

    [Fact]
    public async Task The_end_of_the_stream_takes_the_pause_away()
    {
        _env.ClosesPolitely.Add(_game.Id);
        await HoldAsync();
        _env.Focus(_env.Start(201, "Echo", _sessionStart.AddMinutes(2)));

        _service.Reset();

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
    }

    [Fact]
    public async Task The_end_of_the_stream_leaves_no_confirmation_not_even_an_expired_one()
    {
        await HoldAsync();

        _service.Reset();
        await HoldAsync();

        _log.Lines(DiagnosticEvents.CloseConfirmationExpired).ShouldBeEmpty();
    }

    [Fact]
    public async Task A_round_after_the_end_of_a_stream_keeps_its_own_confirmation()
    {
        _service.Reset();

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);

        _service.PendingConfirmation.ShouldBe(_game);
    }

    [Fact]
    public async Task A_game_that_left_late_waits_for_no_second_hold()
    {
        await HoldAsync();
        _env.Running.Remove(_game);

        (await WatchAsync()).ShouldBe("Charlie");

        _service.PendingConfirmation.ShouldBeNull();
        Advance(CloseGameService.Cooldown);
        await HoldAsync();
        _log.Lines(DiagnosticEvents.CloseConfirmationExpired).ShouldBeEmpty();
    }

    [Fact]
    public async Task A_game_already_gone_is_not_waited_for()
    {
        _env.Running.Remove(_game);

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Closed);

        _env.Calls.ShouldNotContain(call => call.StartsWith("wait:", StringComparison.Ordinal));
        _log.Lines(DiagnosticEvents.CloseForced).ShouldBe(["'Charlie' was already gone"]);
    }

    [Fact]
    public async Task Ending_a_game_ends_the_ordinary_programs_it_started_too()
    {
        _env.Children[_game.Id] = [_env.Start(210, "CrashReporter", _sessionStart.AddMinutes(2))];
        await HoldAsync();

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Forced);

        _env.Calls.ShouldContain("killTree:200");
        _env.Calls.ShouldNotContain("killOne:200");
        _log.Lines(DiagnosticEvents.CloseProtected).ShouldBeEmpty();
    }

    [Fact]
    public async Task The_log_says_when_only_the_game_was_ended()
    {
        _env.Children[_game.Id] = [_env.Start(210, "sunshine", _sessionStart.AddMinutes(2))];
        await HoldAsync();

        await HoldAsync();

        _log.Coded.ShouldContain((DiagnosticEvents.CloseProtected, DiagnosticLevel.Warning, "'Charlie' started the protected program 'sunshine'; ending only the game itself"));
    }

    [Fact]
    public async Task A_round_that_closes_tells_each_step()
    {
        _env.ClosesPolitely.Add(_game.Id);

        await HoldAsync();

        _log.Coded.Select(line => (line.Event, line.Message)).ShouldBe(
        [
            (DiagnosticEvents.CloseAsked, "asked 'Charlie' to close; waiting up to 5000 ms"),
            (DiagnosticEvents.CloseForced, "'Charlie' closed"),
            (DiagnosticEvents.CloseLauncherToFront, "brought 'Playnite.FullscreenApp' to the front"),
            (DiagnosticEvents.CloseLauncherToFront, "launcher layout: window 0,0 2560x1440"),
        ]);
    }

    [Fact]
    public async Task A_round_that_does_not_close_asks_for_the_second_hold_and_that_one_says_it_ended_the_game()
    {
        await HoldAsync();
        await HoldAsync();

        _log.Lines(DiagnosticEvents.CloseNeedsSecondHold).ShouldBe(["'Charlie' did not close; hold the combo again within 15 s to end it"]);
        _log.Lines(DiagnosticEvents.CloseForced).ShouldBe(["ended 'Charlie'"]);
    }

    [Fact]
    public async Task Each_refusal_of_the_combo_says_why()
    {
        _env.Foreground = ForegroundWindow.Nothing;
        await HoldAsync();
        _env.Focus(_playnite);
        await HoldAsync();
        _env.Focus(_env.Start(300, "Discord", _sessionStart.AddHours(-2)));
        await HoldAsync();
        _env.Focus(_env.Start(301, "explorer", _sessionStart.AddMinutes(1)));
        await HoldAsync();
        _store.Content = null;
        await HoldAsync();

        _log.Coded.ShouldBe(
        [
            (DiagnosticEvents.CloseIgnored, DiagnosticLevel.Info, "combo ignored: no window in the foreground"),
            (DiagnosticEvents.CloseLauncherTarget, DiagnosticLevel.Info, "'Playnite.FullscreenApp' is protected (it is the launcher) and started no game with a window during the stream; nothing was closed"),
            (DiagnosticEvents.CloseProtected, DiagnosticLevel.Info, "'Discord' is protected (it was open before the stream began); nothing was closed"),
            (DiagnosticEvents.CloseProtected, DiagnosticLevel.Info, "'explorer' is protected (Windows, Sunshine or this app); nothing was closed"),
            (DiagnosticEvents.CloseIgnored, DiagnosticLevel.Info, "combo ignored: no stream is on"),
        ]);
    }

    [Fact]
    public async Task A_hold_during_the_wait_says_it_was_ignored()
    {
        _env.WaitGate = new TaskCompletionSource();
        Task<CloseGameOutcome> first = HoldAsync();

        await HoldAsync();

        _log.Lines(DiagnosticEvents.CloseIgnored).ShouldBe(["combo ignored: still waiting for the previous game to close"]);
        _env.WaitGate.SetResult();
        await first;
    }

    [Fact]
    public async Task A_window_whose_program_could_not_be_confirmed_is_never_closed()
    {
        _env.DeniesClose.Add(_game.Id);
        _env.AllowTask();
        _env.Foreground = new ForegroundWindow(ForegroundStatus.None, _game, 2000);

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.NoTarget);
        (await ShortcutAsync()).ShouldBeFalse();

        _env.Calls.ShouldNotContain(call => call.StartsWith("task:", StringComparison.Ordinal) || call.StartsWith("closeWindow:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_game_of_administrator_the_task_refused_to_end_is_not_waited_for()
    {
        _env.AllowTask();
        _env.FocusElevated(_game);
        await HoldAsync();
        _env.TaskStatus = ElevatedCloseStatus.Failed;
        _env.Calls.Clear();

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.ForceFailed);

        _env.Calls.ShouldBe(["task:kill:200"]);
        _log.Lines(DiagnosticEvents.CloseForceFailed).ShouldBeEmpty();
    }

    // The "close window" shortcut of the overlay on a window of administrator (ADR 0017).
    [Fact]
    public async Task The_shortcut_waits_for_the_round_before_it_and_lets_the_next_one_run()
    {
        _env.AllowTask();
        _env.FocusElevated(_game);
        _env.WaitGate = new TaskCompletionSource();
        Task<bool> first = ShortcutAsync();

        (await ShortcutAsync()).ShouldBeTrue("the keys would not reach the window either");
        _log.Lines(DiagnosticEvents.CloseIgnored).ShouldBe(["shortcut ignored: still waiting for the previous game to close"]);
        _env.Calls.Count(call => call == "task:close:200").ShouldBe(1);

        _env.WaitGate.SetResult();
        await first;
        await ShortcutAsync();
        _env.Calls.Count(call => call == "task:close:200").ShouldBe(2);
    }

    [Fact]
    public async Task The_shortcut_after_the_end_of_a_stream_keeps_its_own_confirmation()
    {
        _env.AllowTask();
        _env.FocusElevated(_game);
        _service.Reset();

        await ShortcutAsync();

        _service.PendingConfirmation.ShouldBe(_game);
    }

    [Fact]
    public async Task Each_refusal_of_the_shortcut_says_why()
    {
        _env.AllowTask();
        _env.FocusElevated(_playnite);
        (await ShortcutAsync()).ShouldBeTrue();
        _env.FocusElevated(_game);
        _store.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, []).WithState(SessionState.RevertFailed));
        (await ShortcutAsync()).ShouldBeTrue();

        _env.Calls.ShouldNotContain(call => call.StartsWith("task:", StringComparison.Ordinal));
        _log.Coded.ShouldBe(
        [
            (DiagnosticEvents.CloseProtected, DiagnosticLevel.Info, "'Playnite.FullscreenApp' runs as administrator and is protected (it is the launcher); nothing was closed"),
            (DiagnosticEvents.CloseIgnored, DiagnosticLevel.Info, "shortcut ignored: no stream is on"),
        ]);
    }

    [Fact]
    public async Task The_shortcut_needs_to_know_the_window() =>
        await Should.ThrowAsync<ArgumentNullException>(() => _service.CloseElevatedWindowAsync(null!, TestContext.Current.CancellationToken));

    private Task<bool> ShortcutAsync() => _service.CloseElevatedWindowAsync(_env.Foreground, TestContext.Current.CancellationToken);
}
