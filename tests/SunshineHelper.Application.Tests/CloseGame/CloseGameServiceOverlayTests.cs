using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>"Close the game" chosen on the overlay (E19c-2, addendum 10 of
/// docs/adr/0016-fechar-jogo-pelo-controle.md): the game Playnite points at, the combo's protections,
/// and a second choice that ends the same process.</summary>
public sealed class CloseGameServiceOverlayTests
{
    private static readonly DateTimeOffset _sessionStart = new(2026, 12, 11, 20, 0, 0, TimeSpan.Zero);
    private const string Folder = @"D:\Games\Delta";

    private readonly FakeGameEnvironment _env = new();
    private readonly FakeSessionSnapshotStore _store = new();
    private readonly FakeTimeProvider _time = new(_sessionStart.AddMinutes(30));
    private readonly QuitFakes _fakes = new();
    private readonly ListDiagnosticLog _log = new();
    private readonly LiveSessionOwner _live = new(NullDiagnosticLog.Instance);
    private readonly PauseTargetResolver _resolver;
    private FakeCurrentSettingsProvider _settings = new(Settings());
    private CloseGameService _service;

    public CloseGameServiceOverlayTests()
    {
        _store.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, [], "tv-4k", "Sala").WithState(SessionState.Applied));
        _resolver = new PauseTargetResolver(new GameNameResolver(_fakes.Source, _fakes.Lookup), _fakes.Search);
        _service = NewService();
    }

    /// <summary>The close-game combo is OFF here on purpose: the overlay must not depend on it.</summary>
    private static AppSettings Settings(string[]? protectedNames = null) =>
        AppSettings.CreateDefault() with
        {
            Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
            Controller = new ControllerSettings
            {
                CloseGame = new CloseGameSettings { Enabled = false, PoliteTimeoutMs = 5000, ProtectedNames = protectedNames ?? [] },
            },
        };

    private CloseGameService NewService() =>
        new(_env, _env, _settings, new SessionStatusReader(_store), _live, _time, _log, _env);

    private ProcessIdentity GameInFolder(int id = 900, string name = "delta-shipping", DateTimeOffset? startedAt = null, bool elevated = false, bool window = true)
    {
        ProcessIdentity game = _env.Start(id, name, startedAt ?? _sessionStart.AddMinutes(2));
        _fakes.Record(Folder);
        _fakes.Search.InFolder.Add(new FoundProcess(game, window ? id * 10 : 0, elevated));
        return game;
    }

    private Task<CloseGameOutcome> ChooseAsync() => _service.HandleOverlayAsync(_resolver, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Works_with_the_combo_turned_off_and_asks_the_game_like_the_X()
    {
        ProcessIdentity game = GameInFolder();
        _env.ClosesPolitely.Add(game.Id);

        CloseGameOutcome outcome = await ChooseAsync();

        outcome.Result.ShouldBe(CloseGameResult.Closed);
        _env.Calls.ShouldContain("closeWindow:900:9000");
        _env.Calls.ShouldNotContain(call => call.StartsWith("killTree", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_game_that_does_not_close_waits_for_the_second_choice_and_that_one_ends_the_same_process()
    {
        ProcessIdentity game = GameInFolder();

        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        _service.PendingConfirmation.ShouldBe(game);

        // Playnite now points at something else: the second choice must still end the same process.
        _fakes.Search.InFolder.Clear();
        _env.Calls.Clear();

        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.Forced);
        _env.Calls.ShouldContain("killTree:900");
        _env.Running.ShouldNotContain(game);
    }

    // REF9b (ADR 0069): the same note as the combo's (CloseGameRequestTests).
    [Fact]
    public async Task The_game_that_was_asked_is_noted_for_the_rest_of_the_app()
    {
        ProcessIdentity game = GameInFolder();

        await ChooseAsync();

        _live.Current.Game.CloseRequest.ShouldBe(new LiveCloseRequest(game, _time.Now));
    }

    // D-FECHAR-SEM-JANELA: what CE1 will count from.
    [Fact]
    public async Task A_choice_that_finds_no_window_to_ask_keeps_the_hour_of_the_request_before()
    {
        ProcessIdentity game = GameInFolder();
        DateTimeOffset asked = _time.Now;
        await ChooseAsync();
        _time.Now += TimeSpan.FromSeconds(59);
        _fakes.Search.InFolder.Clear();
        _fakes.Search.InFolder.Add(new FoundProcess(game, 0, Elevated: false));

        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.NoTarget);

        _live.Current.Game.CloseRequest.ShouldBe(new LiveCloseRequest(game, asked));
    }

    [Fact]
    public async Task The_second_choice_after_the_window_expired_starts_over()
    {
        ProcessIdentity game = GameInFolder();
        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        _time.Now += CloseGameService.ConfirmWindow + TimeSpan.FromSeconds(1);
        _env.ClosesPolitely.Add(game.Id);

        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.Closed);
        _env.Calls.ShouldNotContain(call => call.StartsWith("killTree", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_program_of_the_users_protected_list_is_never_asked()
    {
        _settings = new FakeCurrentSettingsProvider(Settings(protectedNames: ["delta-shipping"]));
        _service = NewService();
        GameInFolder();

        // The resolver drops a protected program before it is a candidate: no game, nothing asked.
        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.NoTarget);
        _env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_game_open_before_the_stream_stays_open()
    {
        GameInFolder(startedAt: _sessionStart.AddMinutes(-30));

        CloseGameOutcome outcome = await ChooseAsync();

        outcome.Result.ShouldBe(CloseGameResult.Protected);
        outcome.Protection.ShouldBe(CloseGameProtectionReason.StartedBeforeSession);
        _env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Two_candidates_are_not_guessed()
    {
        GameInFolder();
        GameInFolder(901, "CrashReporter");

        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.AmbiguousTarget);
        _env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Without_a_game_from_Playnite_nothing_is_closed()
    {
        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.NoTarget);
    }

    [Fact]
    public async Task Without_a_stream_nothing_is_closed()
    {
        GameInFolder();
        _store.Content = null;

        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.NoSession);
        _env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_game_that_runs_as_administrator_goes_through_the_task_only_when_allowed()
    {
        ProcessIdentity game = GameInFolder(elevated: true);
        _env.ClosesPolitely.Add(game.Id);

        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.AccessDenied);
        _env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));

        _env.AllowTask();
        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.Closed);
        _env.Calls.ShouldContain("task:close:900");
    }

    [Fact]
    public async Task A_second_choice_while_the_first_still_waits_is_busy()
    {
        ProcessIdentity game = GameInFolder();
        _env.WaitGate = new TaskCompletionSource();

        Task<CloseGameOutcome> first = ChooseAsync();
        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.Busy);

        _env.ClosesPolitely.Add(game.Id);
        _env.Running.Remove(game);
        _env.WaitGate.SetResult();
        (await first).Result.ShouldBe(CloseGameResult.Closed);
    }

    // REF8: what each choice leaves behind, and the line it writes.
    [Fact]
    public async Task A_choice_that_closes_says_where_the_game_was_found()
    {
        _env.ClosesPolitely.Add(GameInFolder().Id);

        await ChooseAsync();

        _log.Lines(DiagnosticEvents.CloseAsked).ShouldBe(
        [
            "overlay: will ask 'delta-shipping' to close (source tree)",
            "asked 'delta-shipping' to close; waiting up to 5000 ms",
        ]);
    }

    [Fact]
    public async Task Each_refusal_says_why()
    {
        await ChooseAsync();
        ProcessIdentity game = GameInFolder(startedAt: _sessionStart.AddMinutes(-30));
        await ChooseAsync();
        GameInFolder(901, "CrashReporter");
        await ChooseAsync();
        _store.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, []).WithState(SessionState.RevertFailed));
        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.NoSession);

        _env.Running.ShouldContain(game);
        _log.Coded.ShouldBe(
        [
            (DiagnosticEvents.CloseIgnored, DiagnosticLevel.Info, "overlay: Playnite reports no game with a window; nothing was closed"),
            (DiagnosticEvents.CloseProtected, DiagnosticLevel.Info, "overlay: 'delta-shipping' is protected (it was open before the stream began); nothing was closed"),
            (DiagnosticEvents.CloseProtected, DiagnosticLevel.Info, "overlay: more than one program could be the game, and the app does not guess; nothing was closed"),
            (DiagnosticEvents.CloseIgnored, DiagnosticLevel.Info, "overlay: no stream is on"),
        ]);
    }

    [Fact]
    public async Task A_protected_program_that_Playnite_names_is_refused_with_the_reason()
    {
        ProcessIdentity antiCheat = _env.Start(900, "EasyAntiCheat", _sessionStart.AddMinutes(2));
        _fakes.Record(Folder, antiCheat.Id);
        _fakes.Lookup.Running[antiCheat.Id] = antiCheat.Name;
        _fakes.Search.ById[antiCheat.Id] = new FoundProcess(antiCheat, 9000, Elevated: false);

        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.Protected);

        _log.Lines(DiagnosticEvents.CloseProtected).ShouldBe(["overlay: the game is protected (anti-cheat); nothing was closed"]);
        _env.Calls.ShouldBeEmpty();
    }

    // D-FECHAR-SEM-JANELA: this is what CE1 changes.
    [Fact]
    public async Task A_game_whose_window_is_gone_is_neither_asked_nor_ended()
    {
        ProcessIdentity game = GameInFolder(window: false);

        CloseGameOutcome outcome = await ChooseAsync();

        outcome.ShouldBe(new CloseGameOutcome(CloseGameResult.NoTarget, "delta-shipping"));
        _service.PendingConfirmation.ShouldBeNull();
        _env.Running.ShouldContain(game);
        _env.Calls.ShouldBeEmpty();
        _log.Lines(DiagnosticEvents.CloseIgnored).ShouldBe(["overlay: 'delta-shipping' has no window to ask; nothing was closed"]);
    }

    [Fact]
    public async Task A_game_of_administrator_without_a_window_still_goes_through_the_task()
    {
        _env.ClosesPolitely.Add(GameInFolder(elevated: true, window: false).Id);
        _env.AllowTask();

        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.Closed);

        _env.Calls.ShouldContain("task:close:900");
    }

    [Fact]
    public async Task The_confirmation_ends_exactly_at_its_limit_and_the_log_says_so()
    {
        GameInFolder();
        await ChooseAsync();
        _time.Now += CloseGameService.ConfirmWindow;

        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);

        _env.Calls.ShouldNotContain("killTree:900");
        _log.Lines(DiagnosticEvents.CloseConfirmationExpired).ShouldBe(["the confirmation to end 'delta-shipping' expired; starting over"]);
    }

    [Fact]
    public async Task A_second_choice_that_could_not_end_the_game_starts_over()
    {
        _env.Unkillable.Add(GameInFolder().Id);
        await ChooseAsync();
        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.ForceFailed);

        (await ChooseAsync()).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);

        _env.Calls.Count(call => call == "killTree:900").ShouldBe(1);
    }

    [Fact]
    public async Task A_choice_after_the_end_of_a_stream_keeps_its_own_confirmation()
    {
        ProcessIdentity game = GameInFolder();
        _service.Reset();

        await ChooseAsync();

        _service.PendingConfirmation.ShouldBe(game);
    }

    [Fact]
    public async Task A_busy_choice_says_so()
    {
        GameInFolder();
        _env.WaitGate = new TaskCompletionSource();
        Task<CloseGameOutcome> first = ChooseAsync();

        await ChooseAsync();

        _log.Lines(DiagnosticEvents.CloseIgnored).ShouldBe(["overlay: still waiting for the previous game to close"]);
        _env.WaitGate.SetResult();
        await first;
    }

    [Fact]
    public async Task The_choice_needs_the_finder_of_the_game() =>
        await Should.ThrowAsync<ArgumentNullException>(() => _service.HandleOverlayAsync(null!, TestContext.Current.CancellationToken));
}
