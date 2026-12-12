using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Launcher;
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
    private readonly PauseTargetResolver _resolver;
    private FakeCurrentSettingsProvider _settings = new(Settings());
    private CloseGameService _service;

    public CloseGameServiceOverlayTests()
    {
        _store.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, [], "tv-4k", "Sala").WithState(SessionState.Applied));
        _resolver = new PauseTargetResolver(new GameNameResolver(_fakes.Source, new QuitFakes.FakeLookup()), _fakes.Search);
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
        new(_env, _env, _settings, new SessionStatusReader(_store), _time, elevated: _env);

    private ProcessIdentity GameInFolder(int id = 900, string name = "delta-shipping", DateTimeOffset? startedAt = null, bool elevated = false)
    {
        ProcessIdentity game = _env.Start(id, name, startedAt ?? _sessionStart.AddMinutes(2));
        _fakes.Record(Folder);
        _fakes.Search.InFolder.Add(new FoundProcess(game, id * 10, elevated));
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
}
