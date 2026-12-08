using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.CloseGame;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Pause;

public sealed class GamePauseServiceTests : IDisposable
{
    private static readonly DateTimeOffset _sessionStart = new(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeGameEnvironment _env = new();
    private readonly FakeProcessPauser _pauser = new();
    private readonly FakeSessionSnapshotStore _session = new();
    private readonly List<string> _order = [];
    private readonly FakeSessionSnapshotStore _paused;
    private readonly FakeTimeProvider _time = new(_sessionStart.AddMinutes(30));
    private readonly ListDiagnosticLog _log = new();
    private readonly FakeCurrentSettingsProvider _settings = new(Settings());
    private readonly GamePauseService _service;

    private readonly ProcessIdentity _playnite;
    private readonly ProcessIdentity _game;

    public GamePauseServiceTests()
    {
        _paused = new FakeSessionSnapshotStore(_order);
        _pauser.Log = _order;
        _session.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, [], "tv-4k", "Sala").WithState(SessionState.Applied));
        _service = new GamePauseService(_env, _pauser, _paused, _settings, new SessionStatusReader(_session), _time, _log, _env);

        _playnite = _env.Start(100, "Playnite.FullscreenApp", _sessionStart.AddSeconds(2));
        _game = _env.Start(200, "SuperOdysseyRecomp", _sessionStart.AddMinutes(1));
        _env.Focus(_game);
    }

    private static AppSettings Settings(bool pause = true) =>
        AppSettings.CreateDefault() with
        {
            Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
            Controller = new ControllerSettings { Overlay = new OverlaySettings { PauseGame = pause } },
        };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => _service.Dispose();

    private Task<PauseResult> PauseAsync() => _service.PauseAsync(_env.Foreground, Token);

    private Task<ResumeResult> ResumeAsync() => _service.ResumeAsync("overlay closed", Token);

    [Fact]
    public async Task Desligado_nao_congela_nada()
    {
        _settings.Current = Settings(pause: false);

        (await PauseAsync()).ShouldBe(PauseResult.Disabled);

        _pauser.Calls.ShouldBeEmpty();
        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Sem_transmissao_nao_congela()
    {
        _session.Content = null;

        (await PauseAsync()).ShouldBe(PauseResult.NoSession);

        _pauser.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Congela_o_jogo_da_frente_e_grava_antes()
    {
        (await PauseAsync()).ShouldBe(PauseResult.Paused);

        _pauser.Calls.ShouldBe(["suspend:200"]);
        var record = PausedGameSerializer.TryDeserialize(_paused.Content!);
        record.ShouldNotBeNull();
        record.ToIdentity().ShouldBe(_game);
        record.Elevated.ShouldBeFalse();
        record.PausedAt.ShouldBe(_time.Now);
        _pauser.SuspendedWithRecord.ShouldBeTrue();
        _service.IsPaused.ShouldBeTrue();
    }

    [Fact]
    public async Task Programa_aberto_antes_da_transmissao_nao_congela()
    {
        var old = _env.Start(300, "Discord", _sessionStart.AddHours(-2));
        _env.Focus(old);

        (await PauseAsync()).ShouldBe(PauseResult.Protected);

        _pauser.Calls.ShouldBeEmpty();
        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task A_recusa_por_protecao_diz_o_motivo()
    {
        _env.Focus(_env.Start(300, "Discord", _sessionStart.AddHours(-2)));

        PauseOutcome outcome = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        outcome.ShouldBe(new PauseOutcome(PauseResult.Protected, "it was open before the stream"));
    }

    [Fact]
    public async Task Launcher_sozinho_diz_o_motivo()
    {
        _env.Focus(_playnite);

        PauseOutcome outcome = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        outcome.ShouldBe(new PauseOutcome(PauseResult.Protected, "the launcher started no game with a window"));
    }

    [Fact]
    public async Task Windows_nunca_congela()
    {
        var explorer = _env.Start(300, "explorer", _sessionStart.AddMinutes(5));
        _env.Focus(explorer);

        (await PauseAsync()).ShouldBe(PauseResult.Protected);

        _pauser.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Launcher_na_frente_congela_o_jogo_que_ele_abriu()
    {
        var game = _env.StartWindowedChild(_playnite, 400, "MortalShell2-Win64-Shipping", _sessionStart.AddMinutes(3));
        _env.Focus(_playnite);

        (await PauseAsync()).ShouldBe(PauseResult.Paused);

        _pauser.Calls.ShouldBe(["suspend:400"]);
        PausedGameSerializer.TryDeserialize(_paused.Content!)!.ToIdentity().ShouldBe(game);
    }

    [Fact]
    public async Task Launcher_sozinho_nao_congela()
    {
        _env.Focus(_playnite);

        (await PauseAsync()).ShouldBe(PauseResult.Protected);

        _pauser.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Launcher_com_dois_jogos_nao_adivinha()
    {
        _env.StartWindowedChild(_playnite, 400, "GameA", _sessionStart.AddMinutes(3));
        _env.StartWindowedChild(_playnite, 500, "GameB", _sessionStart.AddMinutes(4));
        _env.Focus(_playnite);

        (await PauseAsync()).ShouldBe(PauseResult.AmbiguousTarget);

        _pauser.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Launcher_com_jogo_que_nao_se_identifica_nao_congela()
    {
        _env.HiddenChildren[_playnite.Id] = 1;
        _env.Focus(_playnite);

        (await PauseAsync()).ShouldBe(PauseResult.NotInspectable);
    }

    [Fact]
    public async Task Jogo_de_administrador_sem_a_tarefa_no_app_nao_congela()
    {
        using var service = new GamePauseService(_env, _pauser, _paused, _settings, new SessionStatusReader(_session), _time, _log);
        _env.FocusElevated(_game);

        (await service.PauseAsync(_env.Foreground, Token)).ShouldBe(PauseResult.Elevated);

        _pauser.Calls.ShouldBeEmpty();
        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Jogo_de_administrador_sem_a_permissao_nao_congela()
    {
        _env.FocusElevated(_game);

        (await PauseAsync()).ShouldBe(PauseResult.Elevated);

        _env.Calls.ShouldContain("task:suspend:200");
        _pauser.Calls.ShouldBeEmpty();
        _paused.Content.ShouldBeNull();
        _log.Contains(DiagnosticLevel.Info, "Allow closing administrator games").ShouldBeTrue();
    }

    [Fact]
    public async Task Jogo_de_administrador_congela_e_solta_pela_tarefa()
    {
        _env.AllowTask();
        _env.FocusElevated(_game);

        (await PauseAsync()).ShouldBe(PauseResult.Paused);
        PausedGameSerializer.TryDeserialize(_paused.Content!)!.Elevated.ShouldBeTrue();
        _service.IsPaused.ShouldBeTrue();

        (await ResumeAsync()).ShouldBe(ResumeResult.Resumed);

        _env.Calls.ShouldContain("task:suspend:200");
        _env.Calls.ShouldContain("task:resume:200");
        _pauser.Calls.ShouldBeEmpty();
        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Tarefa_de_versao_antiga_pede_para_atualizar()
    {
        _env.AllowTask(exitCode: 10);
        _env.FocusElevated(_game);

        (await PauseAsync()).ShouldBe(PauseResult.Elevated);

        _paused.Content.ShouldBeNull();
        _log.Contains(DiagnosticLevel.Info, "'Update'").ShouldBeTrue();
    }

    [Fact]
    public async Task Tarefa_que_recusa_o_jogo_nao_congela()
    {
        _env.AllowTask(exitCode: 17);
        _env.FocusElevated(_game);

        (await PauseAsync()).ShouldBe(PauseResult.Failed);

        _paused.Content.ShouldBeNull();
        _log.Contains(DiagnosticLevel.Warning, "did not act on").ShouldBeTrue();
    }

    [Fact]
    public async Task Tarefa_sem_resposta_conta_como_feito_e_guarda_o_registro()
    {
        _env.TaskStatus = ElevatedCloseStatus.Unknown;
        _env.FocusElevated(_game);

        (await PauseAsync()).ShouldBe(PauseResult.Paused);

        _paused.Content.ShouldNotBeNull();
    }

    [Fact]
    public async Task Soltar_sem_resposta_da_tarefa_guarda_o_registro_para_tentar_de_novo()
    {
        _env.AllowTask();
        _env.FocusElevated(_game);
        await PauseAsync();

        _env.TaskStatus = ElevatedCloseStatus.Unknown;
        (await ResumeAsync()).ShouldBe(ResumeResult.Failed);

        _paused.Content.ShouldNotBeNull();
        _log.Contains(DiagnosticLevel.Warning, "will be tried again").ShouldBeTrue();

        _env.AllowTask();
        (await ResumeAsync()).ShouldBe(ResumeResult.Resumed);
        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Tarefa_que_nao_inicia_nao_congela()
    {
        _env.TaskStatus = ElevatedCloseStatus.Failed;
        _env.FocusElevated(_game);

        (await PauseAsync()).ShouldBe(PauseResult.Failed);

        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Jogo_de_administrador_que_sumiu_ao_soltar_apaga_o_registro()
    {
        _env.AllowTask();
        _env.FocusElevated(_game);
        await PauseAsync();

        _env.AllowTask(exitCode: 11);
        (await ResumeAsync()).ShouldBe(ResumeResult.Gone);

        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Permissao_removida_com_o_jogo_congelado_guarda_o_registro()
    {
        _env.AllowTask();
        _env.FocusElevated(_game);
        await PauseAsync();

        _env.TaskStatus = ElevatedCloseStatus.NotAllowed;
        (await ResumeAsync()).ShouldBe(ResumeResult.Failed);

        _paused.Content.ShouldNotBeNull();
    }

    [Fact]
    public async Task Sem_janela_na_frente_nao_congela()
    {
        _env.Foreground = ForegroundWindow.Nothing;

        (await PauseAsync()).ShouldBe(PauseResult.NoTarget);
    }

    [Fact]
    public async Task Programa_que_nao_se_identifica_nao_congela()
    {
        _env.Foreground = new ForegroundWindow(ForegroundStatus.NotInspectable);

        (await PauseAsync()).ShouldBe(PauseResult.NotInspectable);
    }

    [Fact]
    public async Task Sem_gravar_o_arquivo_nao_congela()
    {
        _paused.FailWriteAfter = 0;

        (await PauseAsync()).ShouldBe(PauseResult.NotSaved);

        _pauser.Calls.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(ProcessPauseResult.Failed, PauseResult.Failed)]
    [InlineData(ProcessPauseResult.Gone, PauseResult.Gone)]
    public async Task Congelar_que_nao_deu_apaga_o_registro(ProcessPauseResult answer, PauseResult expected)
    {
        _pauser.SuspendAnswer = answer;

        (await PauseAsync()).ShouldBe(expected);

        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Congelar_recusado_pelo_windows_tenta_pela_tarefa_e_guarda_como_administrador()
    {
        _pauser.SuspendAnswer = ProcessPauseResult.Denied;
        _env.AllowTask();

        (await PauseAsync()).ShouldBe(PauseResult.Paused);

        _pauser.Calls.ShouldContain("suspend:200");
        _env.Calls.ShouldContain("task:suspend:200");
        PausedGameSerializer.TryDeserialize(_paused.Content!)!.Elevated.ShouldBeTrue();
        _service.IsPaused.ShouldBeTrue();

        (await ResumeAsync()).ShouldBe(ResumeResult.Resumed);

        _env.Calls.ShouldContain("task:resume:200");
        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Congelar_recusado_pelo_windows_sem_a_permissao_nao_congela()
    {
        _pauser.SuspendAnswer = ProcessPauseResult.Denied;

        (await PauseAsync()).ShouldBe(PauseResult.Elevated);

        _paused.Content.ShouldBeNull();
        _service.IsPaused.ShouldBeFalse();
    }

    [Fact]
    public async Task Congelar_recusado_pelo_windows_sem_a_tarefa_no_app_falha()
    {
        using var service = new GamePauseService(_env, _pauser, _paused, _settings, new SessionStatusReader(_session), _time, _log);
        _pauser.SuspendAnswer = ProcessPauseResult.Denied;

        (await service.PauseAsync(_env.Foreground, Token)).ShouldBe(PauseResult.Failed);

        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Retomar_sem_nada_congelado_nao_chama_o_windows()
    {
        (await ResumeAsync()).ShouldBe(ResumeResult.NothingPaused);

        _pauser.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Retomar_solta_o_mesmo_processo_e_apaga_o_registro()
    {
        await PauseAsync();

        (await ResumeAsync()).ShouldBe(ResumeResult.Resumed);

        _pauser.Calls.ShouldBe(["suspend:200", "resume:200"]);
        _pauser.LastResumed.ShouldBe(_game);
        _service.IsPaused.ShouldBeFalse();
        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Retomar_um_jogo_que_sumiu_apaga_o_registro()
    {
        await PauseAsync();
        _pauser.ResumeAnswer = ProcessPauseResult.Gone;

        (await ResumeAsync()).ShouldBe(ResumeResult.Gone);

        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Retomar_que_falha_guarda_o_registro_e_nao_deixa_congelar_outro()
    {
        await PauseAsync();
        _pauser.ResumeAnswer = ProcessPauseResult.Denied;

        (await ResumeAsync()).ShouldBe(ResumeResult.Failed);
        _paused.Content.ShouldNotBeNull();
        _log.Contains(DiagnosticLevel.Warning, "could not resume").ShouldBeTrue();

        (await PauseAsync()).ShouldBe(PauseResult.PreviousStillPaused);
        _pauser.Calls.Count(call => call.StartsWith("suspend", StringComparison.Ordinal)).ShouldBe(1);
    }

    [Fact]
    public async Task Pausa_nova_solta_antes_a_que_ficou_de_uma_queda()
    {
        _paused.Content = PausedGameSerializer.Serialize(PausedGame.From(_game, elevated: false, _time.Now.AddMinutes(-1)));

        (await PauseAsync()).ShouldBe(PauseResult.Paused);

        _pauser.Calls.ShouldBe(["resume:200", "suspend:200"]);
    }

    [Fact]
    public async Task Jogo_de_administrador_que_ficou_pausado_e_solto_pela_tarefa_quando_o_app_abre()
    {
        // E48e (i2-pausa-admin-1, passo 3): the app was killed with an administrator game frozen;
        // the new run only has the record on disk, and lets the game go through the task.
        _env.AllowTask();
        _paused.Content = PausedGameSerializer.Serialize(PausedGame.From(_game, elevated: true, _time.Now.AddMinutes(-1)));

        (await _service.ResumeAsync("found paused when the app started", Token)).ShouldBe(ResumeResult.Resumed);

        _env.Calls.ShouldContain("task:resume:200");
        _pauser.Calls.ShouldBeEmpty();
        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Registro_quebrado_e_apagado_sem_soltar_nada()
    {
        _paused.Content = "{ isto não é json";

        (await ResumeAsync()).ShouldBe(ResumeResult.NothingPaused);

        _paused.Content.ShouldBeNull();
        _pauser.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Registro_que_nao_le_nao_derruba()
    {
        _paused.ThrowOnRead = new IOException("disco ocupado");

        (await ResumeAsync()).ShouldBe(ResumeResult.NothingPaused);
    }

    [Fact]
    public async Task Registro_que_nao_apaga_so_avisa()
    {
        await PauseAsync();
        _paused.ThrowOnDelete = new IOException("disco ocupado");

        (await ResumeAsync()).ShouldBe(ResumeResult.Resumed);

        _log.Contains(DiagnosticLevel.Warning, "could not be deleted").ShouldBeTrue();
    }

    [Fact]
    public async Task Limite_de_tempo_solta_depois_de_10_minutos()
    {
        await PauseAsync();

        _time.Now += TimeSpan.FromMinutes(9);
        (await _service.ResumeIfExpiredAsync(Token)).ShouldBe(ResumeResult.NothingPaused);
        _paused.Content.ShouldNotBeNull();

        _time.Now += TimeSpan.FromMinutes(1);
        (await _service.ResumeIfExpiredAsync(Token)).ShouldBe(ResumeResult.Resumed);
        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Reconhece_o_jogo_congelado_pelo_processo()
    {
        _service.IsPausedGame(_game).ShouldBeFalse();

        await PauseAsync();

        _service.IsPausedGame(_game).ShouldBeTrue();
        _service.IsPausedGame(_game with { Name = "superodysseyrecomp" }).ShouldBeTrue();
        _service.IsPausedGame(_playnite).ShouldBeFalse();
        _service.IsPausedGame(_game with { Name = "outro" }).ShouldBeFalse();
        _service.IsPausedGame(null).ShouldBeFalse();

        await ResumeAsync();
        _service.IsPausedGame(_game).ShouldBeFalse();
    }

    [Fact]
    public async Task Outra_janela_na_frente_mantem_o_jogo_congelado()
    {
        await PauseAsync();

        (await _service.ResumeIfInFrontAsync(_playnite.Id, Token)).ShouldBe(ResumeResult.NothingPaused);
        (await _service.ResumeIfInFrontAsync(0, Token)).ShouldBe(ResumeResult.NothingPaused);

        _service.IsPaused.ShouldBeTrue();
        _pauser.Calls.ShouldBe(["suspend:200"]);
    }

    [Fact]
    public async Task Jogo_de_volta_na_frente_e_solto()
    {
        await PauseAsync();

        (await _service.ResumeIfInFrontAsync(_game.Id, Token)).ShouldBe(ResumeResult.Resumed);

        _pauser.Calls.ShouldBe(["suspend:200", "resume:200"]);
        _service.IsPaused.ShouldBeFalse();
        _paused.Content.ShouldBeNull();
        _log.Contains(DiagnosticLevel.Info, "the game is in front again").ShouldBeTrue();
    }

    [Fact]
    public async Task Jogo_na_frente_sem_nada_congelado_nao_faz_nada()
    {
        (await _service.ResumeIfInFrontAsync(_game.Id, Token)).ShouldBe(ResumeResult.NothingPaused);

        _pauser.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Limite_de_tempo_sem_nada_congelado_nao_faz_nada()
    {
        (await _service.ResumeIfExpiredAsync(Token)).ShouldBe(ResumeResult.NothingPaused);
    }

    [Fact]
    public void Registro_vai_e_volta_igual()
    {
        var record = PausedGame.From(_game, elevated: true, _time.Now);

        var back = PausedGameSerializer.TryDeserialize(PausedGameSerializer.Serialize(record));

        back.ShouldBe(record);
        back!.ToIdentity().StartedAt.ToFileTime().ShouldBe(_game.StartedAt.ToFileTime());
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{ "processId": 0, "name": "x", "startedAt": "2026-11-29T10:00:00+00:00", "pausedAt": "2026-11-29T10:00:00+00:00" }""")]
    [InlineData("""{ "processId": 5, "name": "", "startedAt": "2026-11-29T10:00:00+00:00", "pausedAt": "2026-11-29T10:00:00+00:00" }""")]
    public void Registro_sem_o_essencial_e_invalido(string json)
    {
        PausedGameSerializer.TryDeserialize(json).ShouldBeNull();
    }
}
