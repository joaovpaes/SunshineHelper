using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>The wait for a game that was asked to close: which one is ended, and what is checked again before that.</summary>
public sealed class LeavingGameWaitTests : StuckGameTest
{
    private Task<LeavingGameResult> Ask(bool elevated = false, double shownLimit = 45)
    {
        _live.CloseRequested(_game, _time.Now);
        return _leaving.RunAsync(_game, elevated, _time.Now, TimeSpan.FromSeconds(shownLimit), askAfter: null, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task A_game_stuck_without_a_window_is_ended_with_what_it_started()
    {
        WindowGoes();
        Task<LeavingGameResult> wait = Ask();

        _waits.Advance(44);
        GameRuns.ShouldBeTrue();
        _waits.Advance(2);

        (await Over(wait)).ShouldBe(LeavingGameResult.Ended);
        _env.Calls.ShouldContain("killTree:900");
    }

    [Fact]
    public async Task The_log_says_why_it_was_ended_and_how_its_windows_were()
    {
        WindowGoes();
        Task<LeavingGameResult> wait = Ask();

        _waits.Advance(46);

        await Over(wait);
        _log.Coded.ShouldContain(line => line.Event == DiagnosticEvents.CloseStuckEnded
            && line.Message.Contains("45 s without a window", StringComparison.Ordinal)
            && line.Message.Contains("window 0,0 2560x1440", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_game_that_takes_long_but_leaves_is_not_ended()
    {
        WindowGoes();
        Task<LeavingGameResult> wait = Ask();
        _waits.Advance(35.3);

        _env.Running.Remove(_game);
        _waits.Advance(0);

        (await Over(wait)).ShouldBe(LeavingGameResult.Left);
        Kills.ShouldBe(0);
    }

    [Theory]
    [InlineData(45, 46)]
    [InlineData(15, 16)]
    public async Task A_game_that_keeps_its_window_is_left_alone(double limit, double over)
    {
        Task<LeavingGameResult> wait = Ask(shownLimit: limit);

        _waits.Advance(over);

        (await Over(wait)).ShouldBe(LeavingGameResult.StillOpen);
        GameRuns.ShouldBeTrue();
    }

    // 2026-12-17 and 2026-12-21: the window went and the game was in front again 45 s later.
    [Fact]
    public async Task A_window_that_comes_back_saves_the_game()
    {
        WindowGoes();
        Task<LeavingGameResult> wait = Ask();
        _waits.Advance(40);

        WindowComesBack();
        _waits.Advance(10);

        (await Over(wait)).ShouldBe(LeavingGameResult.StillOpen);
        GameRuns.ShouldBeTrue();
    }

    // F-12: the program Playnite follows only started the real game.
    [Fact]
    public async Task A_program_that_only_started_the_game_is_not_ended_while_the_game_shows()
    {
        WindowGoes();
        _env.StartWindowedChild(_game, 901, "delta-win64", _streamStart.AddMinutes(2));
        Task<LeavingGameResult> wait = Ask();

        _waits.Advance(100);

        (await Over(wait)).ShouldBe(LeavingGameResult.StillOpen);
        GameRuns.ShouldBeTrue();
    }

    [Fact]
    public async Task Another_program_of_the_game_folder_with_a_window_saves_it_too()
    {
        WindowGoes();
        InFolder(_env.Start(902, "delta-editor", _streamStart.AddMinutes(2)), elevated: true);
        Task<LeavingGameResult> wait = Ask();

        _waits.Advance(100);

        (await Over(wait)).ShouldBe(LeavingGameResult.StillOpen);
        GameRuns.ShouldBeTrue();
    }

    [Fact]
    public async Task A_window_nobody_can_look_into_saves_it_too()
    {
        WindowGoes();
        _env.HiddenChildren[_game.Id] = 1;
        Task<LeavingGameResult> wait = Ask();

        _waits.Advance(100);

        (await Over(wait)).ShouldBe(LeavingGameResult.StillOpen);
    }

    // D-PLAYNITE-PRESO-EM-EXECUCAO: the game opened again got tied to the old program.
    [Fact]
    public async Task The_same_game_opened_again_does_not_save_the_stuck_one()
    {
        WindowGoes();
        Task<LeavingGameResult> wait = Ask();
        _waits.Advance(20);
        ProcessIdentity again = _env.Start(950, _game.Name, _time.Now);
        InFolder(again);

        _waits.Advance(26);

        (await Over(wait)).ShouldBe(LeavingGameResult.Ended);
        GameRuns.ShouldBeFalse();
        _env.Running.ShouldContain(again);
    }

    [Fact]
    public async Task Its_error_report_stays_open()
    {
        WindowGoes();
        Task<LeavingGameResult> wait = Ask();
        _waits.Advance(3);
        ProcessIdentity report = _env.StartWindowedChild(_game, 903, "CrashReporter", _time.Now);

        _waits.Advance(43);

        (await Over(wait)).ShouldBe(LeavingGameResult.Ended);
        _env.Calls.ShouldContain("killOne:900");
        _env.Running.ShouldContain(report);
    }

    [Fact]
    public async Task A_protected_program_it_started_stays_open()
    {
        WindowGoes();
        _settings.Current = Settings(protectedNames: ["obs64"]);
        ProcessIdentity kept = _env.Start(904, "obs64", _streamStart.AddMinutes(2));
        _env.Children[_game.Id] = [kept];
        Task<LeavingGameResult> wait = Ask();

        _waits.Advance(46);

        (await Over(wait)).ShouldBe(LeavingGameResult.Ended);
        _env.Calls.ShouldContain("killOne:900");
        _env.Running.ShouldContain(kept);
    }

    [Fact]
    public async Task A_game_that_became_protected_meanwhile_is_not_ended()
    {
        WindowGoes();
        Task<LeavingGameResult> wait = Ask();
        _waits.Advance(20);

        _settings.Current = Settings(protectedNames: [_game.Name]);
        _waits.Advance(26);

        (await Over(wait)).ShouldBe(LeavingGameResult.NotEnded);
        Kills.ShouldBe(0);
        _log.Events.ShouldContain(DiagnosticEvents.CloseStuckLeft);
    }

    // Note in section 3 of docs/adr/0017-fechar-jogo-de-administrador.md.
    [Fact]
    public async Task An_administrator_game_is_only_reported()
    {
        WindowGoes();
        _env.AllowTask();
        Task<LeavingGameResult> wait = Ask(elevated: true);

        _waits.Advance(46);

        (await Over(wait)).ShouldBe(LeavingGameResult.NotEnded);
        GameRuns.ShouldBeTrue();
        Kills.ShouldBe(0);
    }

    [Fact]
    public async Task A_game_Windows_does_not_end_is_reported()
    {
        WindowGoes();
        _env.Unkillable.Add(_game.Id);
        Task<LeavingGameResult> wait = Ask();

        _waits.Advance(46);

        (await Over(wait)).ShouldBe(LeavingGameResult.NotEnded);
        _env.Calls.Count(call => call == "killTree:900").ShouldBe(1);
    }

    [Fact]
    public async Task The_time_the_overlay_froze_the_game_does_not_count()
    {
        WindowGoes();
        Task<LeavingGameResult> wait = Ask();
        _waits.Advance(30);
        _frozen = _game;
        _waits.Advance(120);
        GameRuns.ShouldBeTrue();

        _frozen = null;
        _waits.Advance(13);
        GameRuns.ShouldBeTrue();
        _waits.Advance(4);

        (await Over(wait)).ShouldBe(LeavingGameResult.Ended);
    }

    [Fact]
    public async Task Asked_again_the_count_goes_on()
    {
        WindowGoes();
        using var stop = new CancellationTokenSource();
        _leaving.RunAsync(_game, elevated: false, _time.Now, LeavingGameRule.RequestHolds, askAfter: null, stop.Token).IsCompleted.ShouldBeFalse();
        _waits.Advance(30);
        stop.Cancel();

        Task<LeavingGameResult> second = Ask();
        _waits.Advance(16);

        (await Over(second)).ShouldBe(LeavingGameResult.Ended);
    }

    // "Quit" in Moonlight right after the combo: each one follows the game, and it is ended once.
    [Fact]
    public async Task Two_waits_for_the_same_game_end_it_once()
    {
        WindowGoes();
        Task<LeavingGameResult> first = Ask();
        _waits.Advance(1);
        Task<LeavingGameResult> second = Ask();

        _waits.Advance(46);

        new[] { await Over(first), await Over(second) }.ShouldBe([LeavingGameResult.Ended, LeavingGameResult.Left], ignoreOrder: true);
        Kills.ShouldBe(1);
    }

    // The game had hidden its window an hour ago, came back unseen, and hides it at once when asked (Khazan).
    [Fact]
    public async Task What_was_seen_long_ago_does_not_count()
    {
        WindowGoes();
        using var stop = new CancellationTokenSource();
        _leaving.RunAsync(_game, elevated: false, _time.Now, LeavingGameRule.RequestHolds, askAfter: null, stop.Token).IsCompleted.ShouldBeFalse();
        _waits.Advance(30);
        stop.Cancel();
        _waits.Advance(3600);

        Task<LeavingGameResult> wait = Ask();
        _waits.Advance(44);

        GameRuns.ShouldBeTrue();
        _waits.Advance(2);
        (await Over(wait)).ShouldBe(LeavingGameResult.Ended);
    }

    [Fact]
    public async Task Turning_the_switch_off_leaves_the_game_alone_at_once()
    {
        WindowGoes();
        Task<LeavingGameResult> wait = Ask();
        _waits.Advance(43);

        _settings.Current = Settings(on: false);
        _waits.Advance(2);

        (await Over(wait)).ShouldBe(LeavingGameResult.StillOpen);
        GameRuns.ShouldBeTrue();
    }

    [Fact]
    public async Task The_rest_of_the_app_knows_since_when_the_window_is_gone_only_while_it_counts()
    {
        Task<LeavingGameResult> wait = Ask();
        _waits.Advance(3);
        _live.Current.Game.CloseRequest!.GoneAt.ShouldBeNull();

        WindowGoes();
        _waits.Advance(2);
        _live.Current.Game.CloseRequest!.GoneAt.ShouldBe(_streamStart.AddMinutes(37).AddSeconds(4));

        _waits.Advance(46);
        (await Over(wait)).ShouldBe(LeavingGameResult.Ended);
        _live.Current.Game.CloseRequest!.GoneAt.ShouldBeNull();
    }

    // P13: at most one look every 2 s, and only while the game leaves.
    [Fact]
    public async Task The_game_is_looked_at_every_two_seconds()
    {
        WindowGoes();
        Task<LeavingGameResult> wait = Ask();

        _waits.Advance(46);

        await Over(wait);
        _env.Calls.Count(call => call == "wait:900:2000").ShouldBe(23);
        _waits.Advance(60);
        _env.Calls.Count(call => call.StartsWith("wait:", StringComparison.Ordinal)).ShouldBe(24);
    }

    // P13 again: Windows does not let the app wait for some programs (anti-cheat), and answers "still there" at once.
    [Fact]
    public async Task A_program_that_cannot_be_waited_for_is_not_looked_at_more_often()
    {
        _env.Waits = null;
        using var stop = new CancellationTokenSource();
        Task<LeavingGameResult> wait = Task.Run(
            () => _leaving.RunAsync(_game, elevated: false, _time.Now, LeavingGameRule.RequestHolds, askAfter: null, stop.Token), TestContext.Current.CancellationToken);

        while (_env.Calls.Count == 0)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(5), TestContext.Current.CancellationToken);
        }

        await Task.Delay(TimeSpan.FromMilliseconds(300), TestContext.Current.CancellationToken);
        int looks = _env.Calls.Count;
        _settings.Current = Settings(on: false);
        await stop.CancelAsync();

        looks.ShouldBe(1);
        await Should.ThrowAsync<OperationCanceledException>(() => wait);
    }
}
