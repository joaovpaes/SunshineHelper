using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Pause;

/// <summary>REF8: the line each pause that did not happen, and each way of unfreezing, writes; and what the service still
/// remembers after it.</summary>
public sealed class GamePauseLogTests : GamePauseServiceTest
{
    private static readonly DateTimeOffset _during = _sessionStart.AddMinutes(1);

    [Fact]
    public void The_longest_pause_is_10_minutes() => GamePauseService.MaxPause.ShouldBe(TimeSpan.FromMinutes(10));

    [Fact]
    public async Task Each_refusal_by_the_window_in_front_says_why()
    {
        _env.Foreground = new ForegroundWindow(ForegroundStatus.NotInspectable);
        await PauseAsync();
        _env.Foreground = ForegroundWindow.Nothing;
        await PauseAsync();
        _env.Focus(_env.Start(300, "Discord", _sessionStart.AddHours(-2)));
        await PauseAsync();
        _env.Focus(_playnite);
        await PauseAsync();
        _env.HiddenChildren[_playnite.Id] = 1;
        await PauseAsync();
        _env.StartWindowedChild(_playnite, 400, "Echo", _during);
        _env.StartWindowedChild(_playnite, 401, "Foxtrot", _during);
        await PauseAsync();

        _log.Coded.ShouldAllBe(line => line.Event == DiagnosticEvents.PauseSkipped && line.Level == DiagnosticLevel.Info);
        _log.Coded.Select(line => line.Message).ShouldBe(
        [
            "not paused: the program in front could not be identified",
            "not paused: no window was in front",
            "not paused: 'Discord' is protected (it was open before the stream)",
            "not paused: 'Playnite.FullscreenApp' is the launcher and started no game with a window",
            "not paused: the game the launcher started could not be identified",
            "not paused: the launcher started more than one program with a window; the app does not guess",
        ]);
        _pauser.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_window_whose_program_could_not_be_confirmed_is_not_paused()
    {
        _env.Foreground = new ForegroundWindow(ForegroundStatus.None, _game, 2000);

        (await PauseAsync()).ShouldBe(PauseResult.NoTarget);

        _pauser.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_session_the_app_failed_to_undo_is_not_a_stream()
    {
        _session.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, []).WithState(SessionState.RevertFailed));

        (await PauseAsync()).ShouldBe(PauseResult.NoSession);

        _pauser.Calls.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(ProcessPauseResult.Gone, DiagnosticLevel.Info, "not paused: 'AlphaRecomp' is gone")]
    [InlineData(ProcessPauseResult.Denied, DiagnosticLevel.Warning, "not paused: Windows refused to pause 'AlphaRecomp' (some anti-cheat does that); the overlay works without the pause")]
    [InlineData(ProcessPauseResult.Failed, DiagnosticLevel.Warning, "not paused: pausing 'AlphaRecomp' failed; the overlay works without the pause")]
    public async Task A_freeze_that_did_not_happen_says_why(ProcessPauseResult answer, DiagnosticLevel level, string line)
    {
        using GamePauseService service = WithoutTheTask();
        _pauser.SuspendAnswer = answer;

        await service.PauseAsync(_env.Foreground, Token);

        _log.Coded.ShouldBe([(DiagnosticEvents.PauseSkipped, level, line)]);
    }

    [Fact]
    public async Task A_game_of_administrator_without_the_task_in_the_app_says_so()
    {
        using GamePauseService service = WithoutTheTask();
        _env.FocusElevated(_game);

        await service.PauseAsync(_env.Foreground, Token);

        _log.Coded.ShouldBe(
            [(DiagnosticEvents.PauseAdminGame, DiagnosticLevel.Info, "'AlphaRecomp' runs as administrator and cannot be paused here; the overlay works without the pause")]);
    }

    [Fact]
    public async Task A_record_that_cannot_be_written_says_so()
    {
        _paused.FailWriteAfter = 0;

        await PauseAsync();

        _log.Coded.ShouldBe([(DiagnosticEvents.PauseSkipped, DiagnosticLevel.Warning, "not paused: paused.json could not be written (Não há espaço em disco.)")]);
    }

    [Fact]
    public async Task A_record_that_cannot_be_read_or_understood_says_so()
    {
        _paused.ThrowOnRead = new IOException("in use");
        await ResumeAsync();
        _paused.ThrowOnRead = null;
        _paused.Content = "{ broken";
        await ResumeAsync();

        _log.Coded.ShouldBe(
        [
            (DiagnosticEvents.PausedFileProblem, DiagnosticLevel.Warning, "paused.json could not be read (in use)"),
            (DiagnosticEvents.PausedFileProblem, DiagnosticLevel.Warning, "paused.json was not valid and was deleted"),
        ]);
    }

    [Fact]
    public async Task A_game_that_could_not_be_resumed_holds_the_next_pause_and_says_so()
    {
        await PauseAsync();
        _pauser.ResumeAnswer = ProcessPauseResult.Failed;

        (await PauseAsync()).ShouldBe(PauseResult.PreviousStillPaused);

        _log.Coded.TakeLast(2).ShouldBe(
        [
            (DiagnosticEvents.ResumeFailed, DiagnosticLevel.Warning, "could not resume 'AlphaRecomp' (before a new pause); the app tries again when the overlay opens and when the app starts"),
            (DiagnosticEvents.PauseSkipped, DiagnosticLevel.Warning, "not paused: a game paused earlier could not be resumed yet"),
        ]);
    }

    [Fact]
    public async Task A_frozen_game_that_is_gone_is_forgotten()
    {
        await PauseAsync();
        _service.FrozenProcess.ShouldBe(_game);
        _pauser.ResumeAnswer = ProcessPauseResult.Gone;

        (await ResumeAsync()).ShouldBe(ResumeResult.Gone);

        _service.IsPaused.ShouldBeFalse();
        _service.FrozenProcess.ShouldBeNull();
        _log.Coded[^1].ShouldBe((DiagnosticEvents.Resumed, DiagnosticLevel.Info, "'AlphaRecomp' is gone; nothing to resume (overlay closed)"));
    }

    [Fact]
    public async Task Another_process_with_the_same_name_is_not_the_frozen_game()
    {
        await PauseAsync();

        _service.IsPausedGame(_game with { Id = 201 }).ShouldBeFalse();
    }

    private GamePauseService WithoutTheTask() => new(_env, _pauser, _paused, _settings, new SessionStatusReader(_session), _time, _log);
}
