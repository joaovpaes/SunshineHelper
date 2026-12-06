using Shouldly;
using SunshineHelper.Elevated.ElevatedClose;
using Xunit;

namespace SunshineHelper.Elevated.Tests.ElevatedClose;

/// <summary>The <c>focus</c> rules of section 7 of ADR 0017: the only target is the app itself (400),
/// started by the user from Explorer (10), never a game. Sunshine (100) and a game (300) it started
/// are there to show that focus never reaches them.</summary>
public sealed class ElevatedCloseFocusRulesTests : IDisposable
{
    private const int AppId = 400;
    private const long AppStart = 4_000;
    private const int GameId = 300;
    private const long GameStart = 3_000;

    private static readonly string[] _focused = ["focus"];

    private readonly FakeProcessSystem _system = new();
    private readonly FakeTarget _app;

    public ElevatedCloseFocusRulesTests()
    {
        _system.Add(new ProcessNode(10, 4, "explorer", 100));
        _system.Add(new ProcessNode(50, 4, "services", 500));
        _system.Add(new ProcessNode(100, 50, "sunshine", 1_000, RunsAsSystemOrElevated: true));
        _app = App("SunshineHelper");
        _system.Target = _app;
    }

    [Fact]
    public void Traz_o_overlay_do_app_para_a_frente()
    {
        Run().ShouldBe(ElevatedCloseExitCode.Done);

        _app.Actions.ShouldBe(_focused);
        _system.OpenedFor.ShouldBe(ElevatedCloseOperation.Focus);
        _app.Disposed.ShouldBeTrue();
    }

    [Theory]
    [InlineData("SunshineHelper.exe")]
    [InlineData("sunshinehelper")]
    public void Aceita_o_nome_do_app_com_exe_e_em_outra_caixa(string name)
    {
        _system.Target = App(name);

        Run().ShouldBe(ElevatedCloseExitCode.Done);
    }

    [Fact]
    public void Nao_depende_de_o_app_ter_sido_aberto_pelo_Sunshine()
    {
        // The app is started by the user, and its parent may be long gone.
        _system.Nodes.Clear();

        Run().ShouldBe(ElevatedCloseExitCode.Done);
    }

    [Theory]
    [InlineData("SunshineHelper.Trigger")]
    [InlineData("SunshineHelper.Trigger.exe")]
    [InlineData("SunshineHelper.Elevated.exe")]
    [InlineData("SunshineHelperX")]
    [InlineData("sunshine")]
    [InlineData("explorer")]
    [InlineData("Playnite.FullscreenApp")]
    [InlineData("")]
    public void Recusa_qualquer_outro_programa(string name)
    {
        FakeTarget other = App(name);
        _system.Target = other;

        Run().ShouldBe(ElevatedCloseExitCode.NotTheApp);
        other.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void Recusa_o_jogo_elevado_aberto_pelo_Sunshine()
    {
        var game = new FakeTarget(new ProcessNode(GameId, 100, "SuperOdysseyRecomp", GameStart));
        _system.Target = game;

        Run(GameId, GameStart).ShouldBe(ElevatedCloseExitCode.NotTheApp);
        game.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void Recusa_o_app_rodando_como_administrador()
    {
        // The app never runs elevated; a SunshineHelper.exe that does is not the app.
        _app.IsElevated = true;

        Run().ShouldBe(ElevatedCloseExitCode.NotTheApp);
        _app.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void Recusa_o_app_de_outro_usuario_ou_sessao()
    {
        _app.BelongsToCaller = false;

        Run().ShouldBe(ElevatedCloseExitCode.OtherUser);
        _app.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void Recusa_sem_exatamente_uma_janela_sempre_por_cima()
    {
        _app.HasSingleTopmostWindow = false;

        Run().ShouldBe(ElevatedCloseExitCode.NoVisibleWindow);
        _app.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void Recusa_processo_critico()
    {
        _app.IsCritical = true;

        Run().ShouldBe(ElevatedCloseExitCode.Critical);
        _app.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void Mesmo_PID_com_outro_horario_de_inicio_e_outro_processo()
    {
        Run(AppId, AppStart + 1).ShouldBe(ElevatedCloseExitCode.NotFound);

        _app.Actions.ShouldBeEmpty();
        _app.Disposed.ShouldBeTrue();
    }

    [Fact]
    public void Processo_que_nao_existe()
    {
        Run(999, AppStart).ShouldBe(ElevatedCloseExitCode.NotFound);
    }

    [Fact]
    public void Processo_que_o_Windows_nao_deixa_abrir()
    {
        _system.OpenResult = OpenStatus.Denied;

        Run().ShouldBe(ElevatedCloseExitCode.NotInspectable);
    }

    [Fact]
    public void Janela_que_nao_veio_para_a_frente_vira_falha()
    {
        _app.ActionSucceeds = false;

        Run().ShouldBe(ElevatedCloseExitCode.ActionFailed);
    }

    [Theory]
    [InlineData("Close")]
    [InlineData("Kill")]
    [InlineData("Suspend")]
    [InlineData("Resume")]
    public void As_outras_operacoes_nunca_alcancam_o_app(string operationName)
    {
        // The operation goes by name: the enum is internal and this method is public.
        ElevatedCloseOperation operation = Enum.Parse<ElevatedCloseOperation>(operationName);

        // Even elevated and with Sunshine as its parent, the app is a forbidden name for them.
        var app = new FakeTarget(new ProcessNode(AppId, 100, "SunshineHelper", AppStart));
        _system.Target = app;

        ElevatedCloseRules.Run(new ElevatedCloseRequest(operation, AppId, AppStart), _system)
            .ShouldBe(ElevatedCloseExitCode.ForbiddenName);
        app.Actions.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("SunshineHelper", true)]
    [InlineData("SunshineHelper.exe", true)]
    [InlineData(" SunshineHelper ", true)]
    [InlineData("SunshineHelper.Trigger", false)]
    [InlineData("SunshineHelper.Elevated", false)]
    [InlineData("Sunshine", false)]
    [InlineData("", false)]
    public void Reconhece_o_nome_do_app(string name, bool expected)
    {
        ElevatedCloseRules.IsTheApp(name).ShouldBe(expected);
    }

    public void Dispose() => _app.Dispose();

    private ElevatedCloseExitCode Run(int processId = AppId, long startTime = AppStart) =>
        ElevatedCloseRules.Run(new ElevatedCloseRequest(ElevatedCloseOperation.Focus, processId, startTime), _system);

    private static FakeTarget App(string name) =>
        new(new ProcessNode(AppId, 10, name, AppStart)) { IsElevated = false };
}
