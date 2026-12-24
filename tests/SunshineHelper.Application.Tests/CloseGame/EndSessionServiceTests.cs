using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.Controller;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>"End session" (I43a, docs/adr/0068-encerrar-sessao-pelo-overlay.md): the game, then Playnite, and the gate
/// ends the stream. Whatever does not close stops it; nothing is ever ended by force.</summary>
public sealed class EndSessionServiceTests
{
    private static readonly DateTimeOffset _streamStart = new(2026, 12, 21, 20, 0, 0, TimeSpan.Zero);
    private const string Folder = @"D:\Games\Delta";

    private readonly FakeGameEnvironment _env = new();
    private readonly QuitFakes _fakes = new();
    private readonly FakeSessionSnapshotStore _store = new();
    private readonly ManualTimeProvider _time = new();
    private readonly FakePlaynite _playnite = new();
    private readonly FakeSignal _signal = new();
    private readonly ListDiagnosticLog _log = new();
    private readonly EndSessionService _service;
    private readonly List<TimeSpan> _waits = [];
    private Action? _onDelay;

    public EndSessionServiceTests()
    {
        StreamIs("sessao-1");

        // ForceWithoutConfirm on, on purpose: ending the session must ignore it.
        AppSettings settings = AppSettings.CreateDefault() with
        {
            Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
            Controller = new ControllerSettings { CloseGame = new CloseGameSettings { ForceWithoutConfirm = true, ProtectedNames = ["protegido"] } },
        };
        _service = new EndSessionService(
            _fakes.NewCloser(_env, new FakeCurrentSettingsProvider(settings)),
            _playnite,
            _signal,
            new SessionStatusReader(_store),
            _time,
            (wait, _) =>
            {
                _waits.Add(wait);
                _time.AdvanceMilliseconds((int)wait.TotalMilliseconds);
                _onDelay?.Invoke();
                return Task.CompletedTask;
            },
            _log);
    }

    private void StreamIs(string id) => _store.Content = SessionSnapshotSerializer.Serialize(
        SessionSnapshot.Create(id, BootIdentity.Unknown, _streamStart, [], "tv-4k", "Sala").WithState(SessionState.Applied));

    private ProcessIdentity OpenGame(int id = 900, string name = "delta-shipping", int startedAfterMinutes = 2, bool elevated = false, bool window = true)
    {
        ProcessIdentity game = _env.Start(id, name, _streamStart.AddMinutes(startedAfterMinutes));
        _fakes.Record(Folder);
        _fakes.Search.InFolder.Add(new FoundProcess(game, window ? id * 10 : 0, elevated));
        return game;
    }

    private Task<EndSessionOutcome> EndAsync() => _service.EndAsync(TestContext.Current.CancellationToken);

    private void NothingWasForced() =>
        _env.Calls.ShouldNotContain(call => call.Contains("kill", StringComparison.OrdinalIgnoreCase));

    [Fact]
    public async Task Sem_jogo_pede_direto_ao_playnite()
    {
        (await EndAsync()).Result.ShouldBe(EndSessionResult.Ended);

        _playnite.Asked.ShouldBe(1);
    }

    [Fact]
    public async Task Com_jogo_fecha_o_jogo_espera_o_registro_e_so_entao_pede_ao_playnite()
    {
        ProcessIdentity game = OpenGame();
        _env.ClosesPolitely.Add(game.Id);
        _signal.Open = true;
        int readings = 0;
        _onDelay = () =>
        {
            _playnite.Asked.ShouldBe(0);
            _signal.Open = ++readings < 4;
        };

        (await EndAsync()).Result.ShouldBe(EndSessionResult.Ended);

        _env.Calls.ShouldContain("closeWindow:900:9000");
        _env.Calls.ShouldContain("wait:900:15000");
        readings.ShouldBe(4);
        _playnite.Asked.ShouldBe(1);
        NothingWasForced();
    }

    [Fact]
    public async Task Registro_que_nao_chega_nao_segura_o_fim()
    {
        _env.ClosesPolitely.Add(OpenGame().Id);
        _signal.Open = true;

        (await EndAsync()).Result.ShouldBe(EndSessionResult.Ended);

        _playnite.Asked.ShouldBe(1);
    }

    [Fact]
    public async Task Jogo_que_nao_fecha_para_ali_e_nunca_e_encerrado()
    {
        ProcessIdentity game = OpenGame();

        EndSessionOutcome outcome = await EndAsync();

        outcome.ShouldBe(new EndSessionOutcome(EndSessionResult.GameStillOpen, "delta-shipping"));
        _env.Running.ShouldContain(game);
        _playnite.Asked.ShouldBe(0);
        NothingWasForced();
    }

    // D-ENCERRAR-JOGO-DEMORADO: Khazan hides its window at once and leaves ~30 s later.
    [Fact]
    public async Task Jogo_que_ja_escondeu_a_janela_ganha_ate_45_s()
    {
        _env.LeavesSlowly.Add(OpenGame().Id);

        (await EndAsync()).Result.ShouldBe(EndSessionResult.Ended);

        _env.Calls.Where(call => call.StartsWith("wait:", StringComparison.Ordinal)).ShouldBe(["wait:900:15000", "wait:900:30000"]);
        _playnite.Asked.ShouldBe(1);
        NothingWasForced();
    }

    [Fact]
    public async Task Jogo_com_a_janela_aberta_para_nos_15_s()
    {
        OpenGame();

        await EndAsync();

        _env.Calls.Where(call => call.StartsWith("wait:", StringComparison.Ordinal)).ShouldBe(["wait:900:15000"]);
    }

    [Fact]
    public async Task Jogo_de_administrador_sem_permissao_para_ali()
    {
        OpenGame(elevated: true);

        (await EndAsync()).Result.ShouldBe(EndSessionResult.GameNeedsAdministrator);

        _playnite.Asked.ShouldBe(0);
    }

    [Fact]
    public async Task Dois_candidatos_param_ali()
    {
        OpenGame();
        OpenGame(901, "outro");

        (await EndAsync()).Result.ShouldBe(EndSessionResult.AmbiguousGame);

        _playnite.Asked.ShouldBe(0);
        _env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Jogo_sem_janela_para_ali()
    {
        OpenGame(window: false);

        (await EndAsync()).Result.ShouldBe(EndSessionResult.GameStillOpen);

        _playnite.Asked.ShouldBe(0);
    }

    [Theory]
    [InlineData("delta-shipping", -30)]
    [InlineData("protegido", 2)]
    public async Task Jogo_de_antes_ou_protegido_fica_aberto_e_a_sessao_encerra(string name, int startedAfterMinutes)
    {
        ProcessIdentity game = OpenGame(name: name, startedAfterMinutes: startedAfterMinutes);

        (await EndAsync()).Result.ShouldBe(EndSessionResult.Ended);

        _env.Running.ShouldContain(game);
        _env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));
        _playnite.Asked.ShouldBe(1);
    }

    [Fact]
    public async Task Sem_o_porteiro_nada_e_fechado()
    {
        _playnite.Gate = false;
        OpenGame();

        _service.Available().ShouldBeFalse();
        (await EndAsync()).Result.ShouldBe(EndSessionResult.NoGate);

        _env.Calls.ShouldBeEmpty();
        _playnite.Asked.ShouldBe(0);
    }

    [Fact]
    public async Task Sem_transmissao_nada_e_fechado()
    {
        _store.Content = null;

        (await EndAsync()).Result.ShouldBe(EndSessionResult.NoSession);

        _playnite.Asked.ShouldBe(0);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("sessao-2")]
    public async Task Transmissao_que_acabou_ou_mudou_no_meio_deixa_o_playnite_em_paz(string? next)
    {
        _env.ClosesPolitely.Add(OpenGame().Id);
        _signal.Open = true;
        _onDelay = () =>
        {
            _signal.Open = false;
            if (next is null)
            {
                _store.Content = null;
            }
            else
            {
                StreamIs(next);
            }
        };

        (await EndAsync()).Result.ShouldBe(EndSessionResult.NoSession);

        _playnite.Asked.ShouldBe(0);
    }

    [Fact]
    public async Task Playnite_que_nao_fecha_em_15_s_avisa()
    {
        _playnite.Closes = false;
        long started = _time.GetTimestamp();

        (await EndAsync()).Result.ShouldBe(EndSessionResult.PlayniteStillOpen);

        _time.GetElapsedTime(started).ShouldBe(EndSessionService.PlayniteTimeout);
    }

    [Fact]
    public async Task Pedido_que_falha_avisa_na_hora()
    {
        _playnite.Failure = "Win32Exception";

        (await EndAsync()).Result.ShouldBe(EndSessionResult.PlayniteStillOpen);

        _log.Entries.ShouldContain(entry => entry.Message.Contains("Win32Exception", StringComparison.Ordinal));
    }

    // I43b: the curtain follows the stages, and the gate is told only once Playnite is gone.
    [Fact]
    public async Task Com_jogo_diz_cada_etapa_e_avisa_o_porteiro_no_fim()
    {
        _env.ClosesPolitely.Add(OpenGame().Id);
        List<string> told = Listen();

        await EndAsync();

        told.ShouldBe(["ClosingGame", "ClosingPlaynite", "EndingStream", "end:Ended"]);
        _playnite.Released.ShouldBe(1);
        _playnite.ReleasedWhileRunning.ShouldBeFalse();
    }

    [Fact]
    public async Task Sem_jogo_comeca_pelo_playnite()
    {
        List<string> told = Listen();

        await EndAsync();

        told.ShouldBe(["ClosingPlaynite", "EndingStream", "end:Ended"]);
    }

    [Fact]
    public async Task Jogo_que_nao_fecha_diz_o_fim_e_nao_avisa_o_porteiro()
    {
        OpenGame();
        List<string> told = Listen();

        await EndAsync();

        told.ShouldBe(["ClosingGame", "end:GameStillOpen"]);
        _playnite.Released.ShouldBe(0);
    }

    [Fact]
    public async Task Porteiro_que_nao_ouve_o_aviso_nao_muda_o_resultado()
    {
        _playnite.HearsRelease = false;

        (await EndAsync()).Result.ShouldBe(EndSessionResult.Ended);

        _log.Entries.ShouldContain(entry => entry.Message.EndsWith("the gate was not told and waits by itself", StringComparison.Ordinal));
    }

    private List<string> Listen()
    {
        List<string> told = [];
        _service.StageChanged += stage => told.Add(stage.ToString());
        _service.Finished += result => told.Add("end:" + result);
        return told;
    }

    [Fact]
    public async Task Segundo_pedido_enquanto_o_primeiro_roda_e_recusado()
    {
        ProcessIdentity game = OpenGame();
        _env.ClosesPolitely.Add(game.Id);
        _env.WaitGate = new TaskCompletionSource();
        Task<EndSessionOutcome> first = EndAsync();

        (await EndAsync()).Result.ShouldBe(EndSessionResult.Busy);

        _env.WaitGate.SetResult();
        (await first).Result.ShouldBe(EndSessionResult.Ended);
    }

    // REF8: the limits, what one request leaves for the next, and the line each end writes.
    [Fact]
    public void The_limits_of_ending_the_session_are_these()
    {
        EndSessionService.GameTimeout.ShouldBe(TimeSpan.FromSeconds(15));
        EndSessionService.GameLeavingTimeout.ShouldBe(TimeSpan.FromSeconds(45));
        EndSessionService.RecordTimeout.ShouldBe(TimeSpan.FromSeconds(5));
        EndSessionService.PlayniteTimeout.ShouldBe(TimeSpan.FromSeconds(15));
    }

    [Fact]
    public async Task While_it_waits_it_looks_every_250_ms()
    {
        _playnite.Closes = false;

        await EndAsync();

        _waits.Count.ShouldBe(60);
        _waits.ShouldAllBe(wait => wait == TimeSpan.FromMilliseconds(250));
    }

    [Fact]
    public async Task A_request_that_stopped_lets_the_next_one_run()
    {
        _playnite.Closes = false;
        await EndAsync();
        _playnite.Closes = true;

        (await EndAsync()).Result.ShouldBe(EndSessionResult.Ended);
    }

    [Fact]
    public async Task A_Playnite_already_closed_is_not_asked()
    {
        _playnite.NotRunning();

        (await EndAsync()).Result.ShouldBe(EndSessionResult.Ended);

        _playnite.Asked.ShouldBe(0);
        _playnite.Released.ShouldBe(1);
        _log.Coded.ShouldBe([(DiagnosticEvents.EndSessionDone, DiagnosticLevel.Info, "Playnite closed in 0 ms; the gate was told")]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_session_the_app_failed_to_undo_is_not_a_stream(bool meanwhile)
    {
        _env.ClosesPolitely.Add(OpenGame().Id);
        if (meanwhile)
        {
            _signal.Open = true;
            _onDelay = () =>
            {
                _signal.Open = false;
                FailedToUndo();
            };
        }
        else
        {
            FailedToUndo();
        }

        (await EndAsync()).Result.ShouldBe(EndSessionResult.NoSession);

        _env.Calls.Contains("closeWindow:900:9000").ShouldBe(meanwhile, "without a stream the game is not asked either");
        _playnite.Asked.ShouldBe(0);
    }

    [Theory]
    [InlineData(true, DiagnosticLevel.Info, "Playnite recorded the end of the game")]
    [InlineData(false, DiagnosticLevel.Warning, "Playnite did not record the end of the game in time; going on")]
    public async Task The_log_says_whether_the_play_time_was_kept(bool recorded, DiagnosticLevel level, string line)
    {
        _env.ClosesPolitely.Add(OpenGame().Id);
        _signal.Open = !recorded;

        await EndAsync();

        _log.Coded.ShouldContain((DiagnosticEvents.EndSessionGame, level, line));
    }

    [Fact]
    public async Task The_log_says_where_it_stopped_and_the_program_when_there_is_one()
    {
        OpenGame();
        await EndAsync();
        _playnite.Gate = false;
        await EndAsync();

        _log.Coded.ShouldBe(
        [
            (DiagnosticEvents.EndSessionStopped, DiagnosticLevel.Warning, "stopped: GameStillOpen ('delta-shipping'); nothing was ended by force"),
            (DiagnosticEvents.EndSessionStopped, DiagnosticLevel.Warning, "stopped: NoGate; nothing was ended by force"),
        ]);
    }

    private void FailedToUndo() => _store.Content = SessionSnapshotSerializer.Serialize(
        SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _streamStart, []).WithState(SessionState.RevertFailed));

    private sealed class FakePlaynite : IEndSessionPlaynite
    {
        private bool _running = true;

        public void NotRunning() => _running = false;

        public bool Gate { get; set; } = true;

        public bool Closes { get; set; } = true;

        public string? Failure { get; set; }

        public int Asked { get; private set; }

        public bool HearsRelease { get; set; } = true;

        public int Released { get; private set; }

        public bool ReleasedWhileRunning { get; private set; }

        public bool ReleaseGate()
        {
            Released++;
            ReleasedWhileRunning |= _running;
            return HearsRelease;
        }

        public bool GateRunning() => Gate;

        public bool PlayniteRunning() => _running;

        public string? RequestShutdown()
        {
            Asked++;
            _running = !Closes;
            return Failure;
        }
    }

    private sealed class FakeSignal : IPlayniteGameReader
    {
        public bool Open { get; set; }

        public bool GameIsOpen() => Open;

        /// <summary>Ending the session never asks which game: only whether one is open.</summary>
        public PlayniteGameRecord? GameThatMayBeOpen() => throw new NotSupportedException();

        public IDisposable Watch(Action changed) => throw new NotSupportedException();
    }
}
