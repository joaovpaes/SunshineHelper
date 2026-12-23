using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Pause;

/// <summary>REF8: freezing a game of administrator through the scheduled task, alone or together with bringing the overlay to
/// the front (section 8 of docs/adr/0017-fechar-jogo-de-administrador.md).</summary>
public sealed class GamePauseTaskTests : GamePauseServiceTest
{
    private static readonly ProcessIdentity _app = new(999, "SunshineHelper", _sessionStart.AddDays(-1));

    [Fact]
    public async Task One_run_freezes_the_game_and_takes_the_front()
    {
        PauseOutcome outcome = await BringForwardAsync(Answer(ElevatedCloseReason.Done));

        outcome.ShouldBe(new PauseOutcome(PauseResult.Paused) { FrontTaken = true });
        TaskCalls().ShouldBe(["task:suspend-focus:200:999"]);
        _service.FrozenProcess.ShouldBe(_game);
        PausedGameSerializer.TryDeserialize(_paused.Content!)!.Elevated.ShouldBeTrue();
    }

    [Fact]
    public async Task A_run_that_froze_but_did_not_take_the_front_says_so()
    {
        PauseOutcome outcome = await BringForwardAsync(Answer(ElevatedCloseReason.FrozenNotInFront));

        outcome.ShouldBe(new PauseOutcome(PauseResult.Paused));
        TaskCalls().ShouldBe(["task:suspend-focus:200:999"]);
        _log.Lines(DiagnosticEvents.PauseAdminGame).ShouldBe(["'AlphaRecomp' is paused, but the same run did not bring the overlay to the front"]);
    }

    [Fact]
    public async Task A_run_that_did_not_find_the_game_leaves_no_record()
    {
        PauseOutcome outcome = await BringForwardAsync(Answer(ElevatedCloseReason.NotFound));

        outcome.Result.ShouldBe(PauseResult.Gone);
        TaskCalls().ShouldBe(["task:suspend-focus:200:999"]);
        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task An_older_auxiliary_freezes_alone()
    {
        PauseOutcome outcome = await BringForwardAsync(Answer(ElevatedCloseReason.BadArguments));

        outcome.ShouldBe(new PauseOutcome(PauseResult.Paused));
        TaskCalls().ShouldBe(["task:suspend-focus:200:999", "task:suspend:200"]);
        _log.Lines(DiagnosticEvents.PauseAdminGame).ShouldBe(
            ["the scheduled task did not pause and bring the overlay forward in one run (the request was malformed); pausing alone"]);
    }

    [Theory]
    [InlineData(ElevatedCloseStatus.NotAllowed, PauseResult.Elevated)]
    [InlineData(ElevatedCloseStatus.Unknown, PauseResult.Paused)]
    [InlineData(ElevatedCloseStatus.Failed, PauseResult.Failed)]
    public async Task A_run_without_an_answer_is_not_tried_again(ElevatedCloseStatus status, PauseResult expected)
    {
        PauseOutcome outcome = await BringForwardAsync(new ElevatedCloseAttempt(status));

        outcome.ShouldBe(new PauseOutcome(expected));
        TaskCalls().ShouldBe(["task:suspend-focus:200:999"]);
    }

    [Fact]
    public async Task The_next_pause_does_not_inherit_the_front_of_the_last_one()
    {
        (await BringForwardAsync(Answer(ElevatedCloseReason.Done))).FrontTaken.ShouldBeTrue();
        await ResumeAsync();
        _env.Calls.Clear();

        PauseOutcome plain = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        plain.ShouldBe(new PauseOutcome(PauseResult.Paused));
        TaskCalls().ShouldBe(["task:suspend:200"]);
    }

    [Fact]
    public async Task The_overlay_knows_when_the_pause_goes_through_the_task()
    {
        List<bool> during = [];
        _env.OnTask = () => during.Add(_service.PausingThroughTask);
        _env.AllowTask();
        _env.FocusElevated(_game);
        _service.PausingThroughTask.ShouldBeFalse();

        await PauseAsync();

        during.ShouldBe([true]);
        _service.PausingThroughTask.ShouldBeFalse();
    }

    [Fact]
    public async Task A_game_known_to_be_of_administrator_is_recorded_once_and_Windows_is_not_blamed()
    {
        _env.AllowTask();
        _env.FocusElevated(_game);

        await PauseAsync();

        _paused.WriteCount.ShouldBe(1);
        _pauser.Calls.ShouldBeEmpty();
        _log.Lines(DiagnosticEvents.PauseAdminGame).ShouldBeEmpty();
    }

    [Fact]
    public async Task A_game_Windows_refused_is_recorded_again_before_the_task()
    {
        _env.AllowTask();
        _pauser.SuspendAnswer = ProcessPauseResult.Denied;

        await PauseAsync();

        _paused.WriteCount.ShouldBe(2);
        _log.Lines(DiagnosticEvents.PauseAdminGame).ShouldBe(
            ["Windows refused to pause 'AlphaRecomp' directly; trying through the scheduled task (administrator game)"]);
    }

    [Fact]
    public async Task Without_that_second_record_the_task_does_not_run()
    {
        _env.AllowTask();
        _pauser.SuspendAnswer = ProcessPauseResult.Denied;
        _paused.FailWriteAfter = 1;

        (await PauseAsync()).ShouldBe(PauseResult.NotSaved);

        TaskCalls().ShouldBeEmpty();
        _paused.Content.ShouldBeNull();
        _log.Lines(DiagnosticEvents.PauseSkipped).ShouldBe(["not paused: paused.json could not be written (Não há espaço em disco.)"]);
    }

    [Fact]
    public async Task Without_the_task_in_the_app_a_game_of_administrator_stays_in_the_record()
    {
        _env.AllowTask();
        _env.FocusElevated(_game);
        await PauseAsync();
        using var service = new GamePauseService(_env, _pauser, _paused, _settings, new SessionStatusReader(_session), _time, _log);

        (await service.ResumeAsync("app starting", Token)).ShouldBe(ResumeResult.Failed);

        _paused.Content.ShouldNotBeNull();
        _pauser.Calls.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(ElevatedCloseStatus.Unknown, "the scheduled task did not answer in time for 'AlphaRecomp'; counting it as done")]
    [InlineData(ElevatedCloseStatus.Failed, "the Task Scheduler did not start the task for 'AlphaRecomp'")]
    public async Task The_log_says_how_the_task_went(ElevatedCloseStatus status, string line)
    {
        _env.TaskStatus = status;
        _env.FocusElevated(_game);

        await PauseAsync();

        _log.Coded.ShouldContain((DiagnosticEvents.PauseAdminGame, DiagnosticLevel.Warning, line));
    }

    [Fact]
    public void The_service_and_its_requests_refuse_a_missing_part()
    {
        var reader = new SessionStatusReader(_session);
        Should.Throw<ArgumentNullException>(() => new GamePauseService(null!, _pauser, _paused, _settings, reader)).ParamName.ShouldBe("windows");
        Should.Throw<ArgumentNullException>(() => new GamePauseService(_env, null!, _paused, _settings, reader)).ParamName.ShouldBe("pauser");
        Should.Throw<ArgumentNullException>(() => new GamePauseService(_env, _pauser, null!, _settings, reader)).ParamName.ShouldBe("store");
        Should.Throw<ArgumentNullException>(() => new GamePauseService(_env, _pauser, _paused, null!, reader)).ParamName.ShouldBe("settings");
        Should.Throw<ArgumentNullException>(() => new GamePauseService(_env, _pauser, _paused, _settings, null!)).ParamName.ShouldBe("session");
        Should.Throw<ArgumentNullException>(() => _service.PauseAndBringForwardAsync(_env.Foreground, null!, Token)).ParamName.ShouldBe("app");
        Should.Throw<ArgumentNullException>(() => _service.PauseAsync(null!, Token)).ParamName.ShouldBe("foreground");
    }

    private Task<PauseOutcome> BringForwardAsync(ElevatedCloseAttempt answer)
    {
        _env.AllowTask();
        _env.SuspendAndFocusAnswer = answer;
        _env.FocusElevated(_game);
        return _service.PauseAndBringForwardAsync(_env.Foreground, _app, Token);
    }

    private static ElevatedCloseAttempt Answer(ElevatedCloseReason reason) => new(ElevatedCloseStatus.Finished, (int)reason);

    private string[] TaskCalls() => [.. _env.Calls.Where(call => call.StartsWith("task:", StringComparison.Ordinal))];
}
