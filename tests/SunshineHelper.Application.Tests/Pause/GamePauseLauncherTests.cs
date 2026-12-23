using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using Xunit;

namespace SunshineHelper.Application.Tests.Pause;

/// <summary>REF8: the game found through Playnite, and Playnite frozen and resumed together with it (Q3b, E19c).</summary>
public sealed class GamePauseLauncherTests : GamePauseServiceTargetTest
{
    [Fact]
    public async Task Both_are_frozen_and_resumed_and_each_has_its_line()
    {
        PlayniteRuns();

        await PauseAsync();
        await ResumeAsync();

        _log.Coded.Select(line => (line.Event, line.Message)).ShouldBe(
        [
            (DiagnosticEvents.PauseTarget, "target: extension ('AlphaRecomp')"),
            (DiagnosticEvents.PauseApplied, "paused 'AlphaRecomp' while the overlay is open"),
            (DiagnosticEvents.LauncherPaused, "paused the launcher 'Playnite.FullscreenApp' too"),
            (DiagnosticEvents.Resumed, "resumed the launcher 'Playnite.FullscreenApp' (overlay closed)"),
            (DiagnosticEvents.Resumed, "resumed 'AlphaRecomp' (overlay closed)"),
        ]);
    }

    [Fact]
    public async Task A_game_found_while_the_combo_was_held_says_so()
    {
        _targets.Prepare(_settings.Current);

        await PauseAsync();

        _log.Lines(DiagnosticEvents.PauseTarget).ShouldBe(["target: extension ('AlphaRecomp'); found while the combo was held"]);
    }

    [Fact]
    public async Task A_target_of_Playnite_that_is_refused_says_why()
    {
        _search.ById[200] = new FoundProcess(_game with { Name = "EasyAntiCheat" }, 2000, Elevated: false);
        await PauseAsync();
        _lookup.Running.Clear();
        _search.InFolder.Add(new FoundProcess(_game, 2000, Elevated: false));
        _search.InFolder.Add(new FoundProcess(_env.Start(400, "Helper", _sessionStart), 4000, Elevated: false));
        await PauseAsync();

        _log.Lines(DiagnosticEvents.PauseSkipped).ShouldBe(
        [
            "not paused: the game Playnite points at was refused (Protected, anti-cheat; target: extension)",
            "not paused: the game Playnite points at was refused (AmbiguousTarget; target: tree)",
        ]);
    }

    [Fact]
    public async Task Two_launchers_are_not_guessed()
    {
        PlayniteRuns();
        _search.Launchers.Add(new FoundProcess(_env.Start(101, "Playnite.FullscreenApp", _sessionStart), 1010, Elevated: false));

        await PauseAsync();

        _pauser.Calls.ShouldBe(["suspend:200"]);
        _log.Lines(DiagnosticEvents.LauncherNotPaused).ShouldBe(["launcher not paused: more than one launcher program is running; the app does not guess"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_launcher_of_administrator_or_that_is_the_game_is_not_frozen_again(bool elevated)
    {
        _search.Launchers.Add(new FoundProcess(new ProcessIdentity(elevated ? 100 : _game.Id, "Playnite.FullscreenApp", _sessionStart), 1000, elevated));

        await PauseAsync();

        _pauser.Calls.ShouldBe(["suspend:200"]);
        _log.Lines(DiagnosticEvents.LauncherNotPaused).ShouldBe(["launcher not paused: 'Playnite.FullscreenApp' runs as administrator or is the game itself"]);
    }

    [Fact]
    public async Task A_game_frozen_by_the_task_stays_recorded_as_such_with_the_launcher()
    {
        PlayniteRuns();
        _pauser.SuspendAnswers[200] = ProcessPauseResult.Denied;
        _env.AllowTask();

        await PauseAsync();

        PausedGame record = PausedGameSerializer.TryDeserialize(_paused.Content!)!;
        record.Launcher.ShouldNotBeNull();
        record.Elevated.ShouldBeTrue("only the task can resume it");
    }

    [Fact]
    public async Task A_launcher_that_cannot_be_recorded_is_not_frozen()
    {
        PlayniteRuns();
        _paused.FailWriteAfter = 1;

        (await PauseAsync()).Result.ShouldBe(PauseResult.Paused);

        _pauser.Calls.ShouldBe(["suspend:200"]);
        PausedGameSerializer.TryDeserialize(_paused.Content!)!.Launcher.ShouldBeNull();
        _log.Coded.TakeLast(2).ShouldBe(
        [
            (DiagnosticEvents.PausedFileProblem, DiagnosticLevel.Warning, "paused.json could not be written (Não há espaço em disco.)"),
            (DiagnosticEvents.LauncherNotPaused, DiagnosticLevel.Warning, "launcher not paused: paused.json could not be written"),
        ]);
    }

    [Theory]
    [InlineData(ProcessPauseResult.Gone, "is gone")]
    [InlineData(ProcessPauseResult.Denied, "refused or failed")]
    public async Task A_launcher_that_was_not_frozen_says_why(ProcessPauseResult answer, string why)
    {
        PlayniteRuns();
        _pauser.SuspendAnswers[100] = answer;

        await PauseAsync();

        _log.Lines(DiagnosticEvents.LauncherNotPaused).ShouldBe(["launcher not paused: 'Playnite.FullscreenApp' " + why + "; the game stays paused alone"]);
    }

    [Theory]
    [InlineData(ProcessPauseResult.Done)]
    [InlineData(ProcessPauseResult.Gone)]
    public async Task While_the_launcher_does_not_come_back_nothing_is_forgotten(ProcessPauseResult game)
    {
        PlayniteRuns();
        await PauseAsync();
        _pauser.ResumeAnswers[200] = game;
        _pauser.ResumeAnswers[100] = ProcessPauseResult.Failed;

        (await ResumeAsync()).ShouldBe(ResumeResult.Failed);

        _paused.Content.ShouldNotBeNull();
        _service.IsPaused.ShouldBeTrue();
        _log.Lines(DiagnosticEvents.Resumed).ShouldBeEmpty();
        _log.Lines(DiagnosticEvents.ResumeFailed).ShouldBe(
            ["could not resume 'AlphaRecomp' or its launcher (overlay closed); the app tries again when the overlay opens and when the app starts"]);
    }

    [Theory]
    [InlineData(ProcessPauseResult.Done, ResumeResult.Resumed)]
    [InlineData(ProcessPauseResult.Gone, ResumeResult.Gone)]
    public async Task Back_to_Playnite_says_whether_it_was_still_there(ProcessPauseResult answer, ResumeResult expected)
    {
        PlayniteRuns();
        await PauseAsync();
        _pauser.ResumeAnswers[100] = answer;

        (await _service.ResumeLauncherAsync("back to Playnite", Token)).ShouldBe(expected);

        _service.IsPaused.ShouldBeTrue();
        PausedGameSerializer.TryDeserialize(_paused.Content!)!.Launcher.ShouldBeNull();
        _log.Lines(DiagnosticEvents.Resumed).ShouldBe(["resumed the launcher 'Playnite.FullscreenApp' (back to Playnite); the game stays paused"]);
    }

    private void PlayniteRuns() => _search.Launchers.Add(new FoundProcess(_playnite, 1000, Elevated: false));

    private Task<PauseOutcome> PauseAsync() => _service.PauseWithDetailAsync(_env.Foreground, Token);

    private Task<ResumeResult> ResumeAsync() => _service.ResumeAsync("overlay closed", Token);
}
