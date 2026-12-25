using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.CloseGame;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.DesktopWindows;

/// <summary>X and Y of the Windows screen (docs/adr/0021-tela-janelas-do-overlay.md).</summary>
public class WindowActionServiceTests
{
    private static readonly DateTimeOffset _sessionStart = new(2026, 11, 27, 20, 0, 0, TimeSpan.Zero);

    private readonly FakeGameEnvironment _env = new();
    private readonly FakeDesktopWindowList _desktop;
    private readonly FakeSessionSnapshotStore _store = new();
    private readonly ListDiagnosticLog _log = new();
    private readonly FakeCurrentSettingsProvider _settings = new(AppSettings.CreateDefault() with
    {
        Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
        Controller = new ControllerSettings { CloseGame = new CloseGameSettings { ProtectedNames = ["PlayniteHelper"] } },
    });

    private readonly WindowActionService _service;
    private readonly ProcessIdentity _game;
    private readonly ProcessIdentity _chrome;
    private readonly ProcessIdentity _playnite;

    public WindowActionServiceTests()
    {
        _desktop = new FakeDesktopWindowList(_env);
        _store.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, [], "tv-4k", "Sala").WithState(SessionState.Applied));
        _service = new WindowActionService(_desktop, _env, _env, _settings, new SessionStatusReader(_store), _env, _log);

        _game = _env.Start(200, "Charlie", _sessionStart.AddMinutes(1));
        _chrome = _env.Start(300, "chrome", _sessionStart.AddHours(-1));
        _playnite = _env.Start(100, "Playnite.FullscreenApp", _sessionStart.AddSeconds(2));
    }

    private DesktopWindow Show(ProcessIdentity process, bool elevated = false)
    {
        var window = new DesktopWindow(process.Id * 10, "Título secreto", process, elevated, false);
        _desktop.Windows.Add(window);
        return window;
    }

    /// <summary>Turns <c>overlay.endOpenedBefore</c> on (CE4) and shows the program that was open before the stream.</summary>
    private DesktopWindow ShowOpenedBefore(bool? inWindowsFolder = false)
    {
        SwitchOpenedBefore(true);
        var window = Show(_chrome) with { InWindowsFolder = inWindowsFolder };
        _desktop.Windows[^1] = window;
        return window;
    }

    private void SwitchOpenedBefore(bool on) =>
        _settings.Current = _settings.Current with { Features = new FeatureSettings().With(FeatureCatalog.EndOpenedBeforeKey, on) };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task X_pede_para_a_janela_fechar()
    {
        var window = Show(_game);

        var outcome = await _service.CloseAsync(window, Token);

        outcome.Status.ShouldBe(WindowActionStatus.Requested);
        outcome.ProcessName.ShouldBe("Charlie");
        _env.Calls.ShouldContain("closeWindow:200:2000");
    }

    [Fact]
    public async Task X_vale_para_programa_aberto_antes_da_transmissao()
    {
        var window = Show(_chrome);

        (await _service.CloseAsync(window, Token)).Status.ShouldBe(WindowActionStatus.Requested);
    }

    [Fact]
    public async Task O_titulo_nunca_vai_para_o_log()
    {
        await _service.CloseAsync(Show(_game), Token);
        await _service.EndAsync(Show(_chrome), Token);

        _log.Entries.ShouldNotBeEmpty();
        _log.Entries.ShouldAllBe(entry => !entry.Message.Contains("Título", StringComparison.Ordinal));
    }

    [Fact]
    public async Task X_no_launcher_e_recusado_sem_tocar_em_nada()
    {
        var window = Show(_playnite);

        var outcome = await _service.CloseAsync(window, Token);

        outcome.Status.ShouldBe(WindowActionStatus.Blocked);
        outcome.Block.ShouldBe(WindowActionBlock.Launcher);
        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Janela_que_sumiu_nao_e_tocada()
    {
        var window = Show(_game);
        _env.Running.Remove(_game);

        (await _service.CloseAsync(window, Token)).Status.ShouldBe(WindowActionStatus.Gone);
        (await _service.EndAsync(window, Token)).Status.ShouldBe(WindowActionStatus.Gone);
        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task PID_reaproveitado_por_outro_programa_nao_e_tocado()
    {
        var old = new DesktopWindow(2000, "Antigo", _game with { StartedAt = _game.StartedAt.AddMinutes(-2) }, false, false);
        Show(_game);

        (await _service.EndAsync(old, Token)).Status.ShouldBe(WindowActionStatus.Gone);
        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Janela_desconhecida_nao_e_tocada()
    {
        var unknown = new DesktopWindow(77, "?", null, false, false);
        _desktop.Windows.Add(unknown);

        (await _service.CloseAsync(unknown, Token)).Status.ShouldBe(WindowActionStatus.Gone);
    }

    [Fact]
    public async Task Windows_recusar_entregar_o_pedido_e_falha()
    {
        _env.DeniesClose.Add(_game.Id);

        (await _service.CloseAsync(Show(_game), Token)).Status.ShouldBe(WindowActionStatus.Failed);
    }

    [Fact]
    public async Task X_em_programa_de_administrador_vai_pela_tarefa()
    {
        var window = Show(_game, elevated: true);

        (await _service.CloseAsync(window, Token)).Status.ShouldBe(WindowActionStatus.NotAllowed);

        _env.AllowTask();
        (await _service.CloseAsync(window, Token)).Status.ShouldBe(WindowActionStatus.Requested);
        _env.Calls.ShouldContain("task:close:200");
        _env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Tarefa_que_recusa_ou_nao_acha_o_programa()
    {
        var window = Show(_game, elevated: true);

        _env.AllowTask((int)ElevatedCloseReason.NotStartedBySunshine);
        (await _service.CloseAsync(window, Token)).Status.ShouldBe(WindowActionStatus.Refused);

        _env.AllowTask((int)ElevatedCloseReason.NotFound);
        (await _service.CloseAsync(window, Token)).Status.ShouldBe(WindowActionStatus.Gone);

        _env.TaskStatus = ElevatedCloseStatus.Failed;
        (await _service.CloseAsync(window, Token)).Status.ShouldBe(WindowActionStatus.Failed);
    }

    [Fact]
    public async Task X_em_administrador_aberto_antes_da_transmissao_e_recusado()
    {
        _env.AllowTask();
        var outcome = await _service.CloseAsync(Show(_chrome, elevated: true), Token);

        outcome.Status.ShouldBe(WindowActionStatus.Blocked);
        outcome.Block.ShouldBe(WindowActionBlock.ElevatedOutsideStream);
        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Y_finaliza_o_jogo_com_os_filhos()
    {
        var outcome = await _service.EndAsync(Show(_game), Token);

        outcome.Status.ShouldBe(WindowActionStatus.Ended);
        _env.Calls.ShouldContain("killTree:200");
        _env.Running.ShouldNotContain(_game);
    }

    [Fact]
    public async Task Y_com_filho_protegido_finaliza_so_o_programa()
    {
        _env.Children[_game.Id] = [new ProcessIdentity(201, "PlayniteHelper", _sessionStart.AddMinutes(2))];

        (await _service.EndAsync(Show(_game), Token)).Status.ShouldBe(WindowActionStatus.Ended);

        _env.Calls.ShouldContain("killOne:200");
        _env.Calls.ShouldNotContain("killTree:200");
    }

    [Fact]
    public async Task Y_que_nao_consegue_finalizar_avisa()
    {
        _env.Unkillable.Add(_game.Id);

        (await _service.EndAsync(Show(_game), Token)).Status.ShouldBe(WindowActionStatus.Failed);
        _log.Contains(DiagnosticLevel.Warning, "could not end 'Charlie'").ShouldBeTrue();
    }

    [Fact]
    public async Task Y_nao_finaliza_o_que_ja_estava_aberto_nem_sem_transmissao()
    {
        var chrome = await _service.EndAsync(Show(_chrome), Token);
        chrome.Status.ShouldBe(WindowActionStatus.Blocked);
        chrome.Block.ShouldBe(WindowActionBlock.StartedBeforeSession);

        _store.Content = null;
        var game = await _service.EndAsync(Show(_game), Token);
        game.Block.ShouldBe(WindowActionBlock.NoSession);
        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Y_no_que_ja_estava_aberto_finaliza_so_ele_e_deixa_o_jogo_que_ele_abriu()
    {
        var window = ShowOpenedBefore();
        _env.Children[_chrome.Id] = [_game, new ProcessIdentity(301, "conhost", _sessionStart.AddHours(-1))];

        (await _service.EndAsync(window, Token)).Status.ShouldBe(WindowActionStatus.Ended);

        _env.Calls.ShouldContain("killOne:300");
        _env.Calls.ShouldNotContain(call => call.StartsWith("killTree", StringComparison.Ordinal));
        _env.Running.ShouldContain(_game);
        _log.Contains(DiagnosticLevel.Info, "ended 'chrome', which was open before the stream; what it had started was left alone").ShouldBeTrue();
    }

    [Theory]
    [InlineData("sunshine")]
    [InlineData("SunshineHelper")]
    [InlineData("SunshineHelper.LaunchWait")]
    [InlineData("Playnite.FullscreenApp")]
    public async Task Y_nao_finaliza_quem_abriu_o_que_a_transmissao_precisa(string child)
    {
        var window = ShowOpenedBefore();
        _env.Children[_chrome.Id] = [new ProcessIdentity(301, child, _sessionStart.AddMinutes(-50))];

        var outcome = await _service.EndAsync(window, Token);

        outcome.ShouldBe(new WindowActionOutcome(WindowActionStatus.Blocked, "chrome", WindowActionBlock.HoldsStream));
        _env.Calls.ShouldBeEmpty();
        _log.Contains(DiagnosticLevel.Info, "'chrome' not touched: it started '" + child + "', which the stream needs").ShouldBeTrue();
    }

    [Fact]
    public async Task O_interruptor_e_a_pasta_do_programa_sao_conferidos_de_novo_na_hora()
    {
        var window = ShowOpenedBefore();
        SwitchOpenedBefore(false);
        (await _service.EndAsync(window, Token)).Block.ShouldBe(WindowActionBlock.StartedBeforeSession);

        SwitchOpenedBefore(true);
        _desktop.Windows[^1] = window with { InWindowsFolder = true };
        (await _service.EndAsync(window, Token)).Block.ShouldBe(WindowActionBlock.WindowsProgram);

        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Y_em_administrador_aberto_antes_nem_chega_na_tarefa()
    {
        SwitchOpenedBefore(true);
        _env.AllowTask();

        var outcome = await _service.EndAsync(Show(_chrome, elevated: true), Token);

        outcome.Block.ShouldBe(WindowActionBlock.ElevatedOutsideStream);
        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Y_no_que_ja_estava_aberto_e_nao_some_avisa()
    {
        var window = ShowOpenedBefore();
        _env.Unkillable.Add(_chrome.Id);

        (await _service.EndAsync(window, Token)).Status.ShouldBe(WindowActionStatus.Failed);
    }

    [Fact]
    public async Task As_regras_sao_lidas_de_novo_na_hora_de_agir()
    {
        var window = Show(_game);
        _settings.Current = _settings.Current with
        {
            Controller = new ControllerSettings { CloseGame = new CloseGameSettings { ProtectedNames = ["Charlie"] } },
        };

        var outcome = await _service.EndAsync(window, Token);

        outcome.Block.ShouldBe(WindowActionBlock.Protected);
        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Y_em_administrador_vai_pela_tarefa_e_espera_sumir()
    {
        var window = Show(_game, elevated: true);
        _env.AllowTask();

        (await _service.EndAsync(window, Token)).Status.ShouldBe(WindowActionStatus.Ended);

        _env.Calls.ShouldContain("task:kill:200");
        _env.Calls.ShouldContain(call => call.StartsWith("waitElevated:200", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Y_em_administrador_que_nao_some_ou_sem_permissao()
    {
        var window = Show(_game, elevated: true);

        (await _service.EndAsync(window, Token)).Status.ShouldBe(WindowActionStatus.NotAllowed);

        _env.AllowTask();
        _env.Unkillable.Add(_game.Id);
        (await _service.EndAsync(window, Token)).Status.ShouldBe(WindowActionStatus.Failed);
    }

    [Fact]
    public async Task Regras_vem_das_configuracoes_e_da_sessao()
    {
        var rules = await _service.ReadRulesAsync(Token);

        rules.SessionStartedAt.ShouldBe(_sessionStart);
        rules.Settings.ShouldBe(_settings.Current);

        _store.Content = null;
        (await _service.ReadRulesAsync(Token)).SessionStartedAt.ShouldBeNull();
    }

    [Fact]
    public void A_lista_vem_do_desktop()
    {
        Show(_game);

        _service.List().Count.ShouldBe(1);
        _desktop.Reads.ShouldBe(1);
    }

    [Fact]
    public async Task Argumentos_nulos_sao_recusados()
    {
        var reader = new SessionStatusReader(_store);
        Should.Throw<ArgumentNullException>(() => new WindowActionService(null!, _env, _env, _settings, reader));
        Should.Throw<ArgumentNullException>(() => new WindowActionService(_desktop, null!, _env, _settings, reader));
        Should.Throw<ArgumentNullException>(() => new WindowActionService(_desktop, _env, null!, _settings, reader));
        Should.Throw<ArgumentNullException>(() => new WindowActionService(_desktop, _env, _env, null!, reader));
        Should.Throw<ArgumentNullException>(() => new WindowActionService(_desktop, _env, _env, _settings, null!));
        await Should.ThrowAsync<ArgumentNullException>(() => _service.CloseAsync(null!, Token));
        await Should.ThrowAsync<ArgumentNullException>(() => _service.EndAsync(null!, Token));

        var minimal = new WindowActionService(_desktop, _env, _env, _settings, reader);
        (await minimal.CloseAsync(Show(_game, elevated: true), Token)).Status.ShouldBe(WindowActionStatus.NotAllowed);
    }
}
