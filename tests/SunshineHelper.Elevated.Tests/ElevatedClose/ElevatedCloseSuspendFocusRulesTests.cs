using Shouldly;
using SunshineHelper.Elevated.ElevatedClose;
using Xunit;

namespace SunshineHelper.Elevated.Tests.ElevatedClose;

/// <summary><c>suspend-focus</c> (ADR 0017, section 8): the game (300), started by Sunshine (100), is
/// frozen and the app (400) takes the front, in one run. Both targets are checked before anything.</summary>
public sealed class ElevatedCloseSuspendFocusRulesTests : IDisposable
{
    private const int AppId = 400;
    private const long AppStart = 4_000;
    private const int GameId = 300;
    private const long GameStart = 3_000;

    private static readonly string[] _suspended = ["suspend"];
    private static readonly string[] _focused = ["wait-window", "focus"];

    private readonly FakeProcessSystem _system = new();
    private readonly FakeTarget _game;
    private readonly FakeTarget _app;

    public ElevatedCloseSuspendFocusRulesTests()
    {
        _system.Add(new ProcessNode(100, 50, "sunshine", 1_000, RunsAsSystemOrElevated: true));
        _game = new FakeTarget(new ProcessNode(GameId, 100, "AlphaRecomp", GameStart));
        _app = new FakeTarget(new ProcessNode(AppId, 10, "SunshineHelper", AppStart)) { IsElevated = false };
        _system.Targets[GameId] = _game;
        _system.Targets[AppId] = _app;
    }

    [Fact]
    public void Congela_o_jogo_e_traz_o_overlay()
    {
        Run().ShouldBe(ElevatedCloseExitCode.Done);

        _game.Actions.ShouldBe(_suspended);
        _app.Actions.ShouldBe(_focused);
        _game.Disposed.ShouldBeTrue();
        _app.Disposed.ShouldBeTrue();
    }

    [Theory]
    [InlineData("explorer")]
    [InlineData("SunshineHelper")]
    public void Recusa_o_jogo_protegido_sem_tocar_em_nada(string name)
    {
        var protectedGame = new FakeTarget(new ProcessNode(GameId, 100, name, GameStart));
        _system.Targets[GameId] = protectedGame;

        Run().ShouldBe(ElevatedCloseExitCode.ForbiddenName);

        protectedGame.Actions.ShouldBeEmpty();
        _app.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void Recusa_o_jogo_que_o_Sunshine_nao_abriu()
    {
        _system.Nodes.Clear();

        Run().ShouldBe(ElevatedCloseExitCode.NotStartedBySunshine);

        _game.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void Nao_congela_quando_o_outro_processo_nao_e_o_app()
    {
        var other = new FakeTarget(new ProcessNode(AppId, 10, "Playnite.FullscreenApp", AppStart)) { IsElevated = false };
        _system.Targets[AppId] = other;

        Run().ShouldBe(ElevatedCloseExitCode.NotTheApp);

        _game.Actions.ShouldBeEmpty();
        other.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void Nao_congela_quando_o_app_e_elevado()
    {
        _app.IsElevated = true;

        Run().ShouldBe(ElevatedCloseExitCode.NotTheApp);

        _game.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void Nao_congela_quando_o_app_e_de_outro_usuario()
    {
        _app.BelongsToCaller = false;

        Run().ShouldBe(ElevatedCloseExitCode.OtherUser);

        _game.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void Nao_congela_quando_o_id_do_app_ja_e_de_outro_processo()
    {
        var newer = new FakeTarget(new ProcessNode(AppId, 10, "SunshineHelper", AppStart + 1)) { IsElevated = false };
        _system.Targets[AppId] = newer;

        Run().ShouldBe(ElevatedCloseExitCode.NotFound);

        _game.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void Congelamento_recusado_nao_pede_a_frente()
    {
        _game.ActionSucceeds = false;

        Run().ShouldBe(ElevatedCloseExitCode.ActionFailed);

        _app.Actions.ShouldBeEmpty();
    }

    [Fact]
    public void Sem_a_janela_do_overlay_o_jogo_fica_congelado_e_o_codigo_diz_isso()
    {
        _app.HasSingleTopmostWindow = false;

        Run().ShouldBe(ElevatedCloseExitCode.FrozenNotInFront);

        _game.Actions.ShouldBe(_suspended);
        _app.Actions.ShouldNotContain("focus");
    }

    [Fact]
    public void Frente_recusada_diz_que_o_jogo_ficou_congelado()
    {
        _app.ActionSucceeds = false;

        Run().ShouldBe(ElevatedCloseExitCode.FrozenNotInFront);

        _game.Actions.ShouldBe(_suspended);
    }

    public void Dispose()
    {
        _game.Dispose();
        _app.Dispose();
    }

    private ElevatedCloseExitCode Run() => ElevatedCloseRules.Run(
        new ElevatedCloseRequest(ElevatedCloseOperation.SuspendAndFocus, GameId, GameStart, AppId, AppStart), _system);
}
