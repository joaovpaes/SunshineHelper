using Shouldly;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>"Quit" in Moonlight asks the game Playnite opened to close, never ends it (addendum 9 of
/// docs/adr/0016-fechar-jogo-pelo-controle.md, M35).</summary>
public sealed class QuitGameCloserTests
{
    internal static readonly DateTimeOffset StreamStart = new(2026, 12, 9, 20, 0, 0, TimeSpan.Zero);
    private const string Folder = @"D:\Games\Wukong";

    private readonly FakeGameEnvironment _env = new();
    private readonly QuitFakes _fakes = new();
    private AppSettings _settings = AppSettings.CreateDefault() with
    {
        Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
    };

    private QuitGameCloser NewCloser() => _fakes.NewCloser(_env, new FakeCurrentSettingsProvider(_settings));

    /// <summary>A game in the install folder Playnite reports, with a window.</summary>
    private ProcessIdentity GameInFolder(int id = 900, string name = "b1-Win64-Shipping", DateTimeOffset? startedAt = null, bool elevated = false)
    {
        ProcessIdentity game = _env.Start(id, name, startedAt ?? StreamStart.AddMinutes(2));
        _fakes.Record(Folder);
        _fakes.Search.InFolder.Add(new FoundProcess(game, id * 10, elevated));
        return game;
    }

    [Fact]
    public void Desligado_por_padrao()
    {
        NewCloser().Enabled.ShouldBeFalse();
        _fakes.Flags.On = true;
        NewCloser().Enabled.ShouldBeTrue();
    }

    [Fact]
    public void Escolhe_o_jogo_aberto_durante_a_transmissao()
    {
        ProcessIdentity game = GameInFolder();

        NewCloser().Choose(StreamStart)!.Process.ShouldBe(game);
    }

    [Fact]
    public void Sem_jogo_do_playnite_nao_escolhe_nada()
    {
        NewCloser().Choose(StreamStart).ShouldBeNull();
    }

    [Fact]
    public void Jogo_aberto_antes_da_transmissao_fica_aberto()
    {
        GameInFolder(startedAt: StreamStart.AddMinutes(-30));

        NewCloser().Choose(StreamStart).ShouldBeNull();
    }

    [Fact]
    public void Dois_candidatos_nao_escolhe_nenhum()
    {
        GameInFolder();
        GameInFolder(901, "CrashReporter");

        NewCloser().Choose(StreamStart).ShouldBeNull();
    }

    [Fact]
    public void Programa_da_lista_do_usuario_fica_aberto()
    {
        _settings = _settings with
        {
            Controller = new ControllerSettings { CloseGame = new CloseGameSettings { ProtectedNames = ["b1-Win64-Shipping"] } },
        };
        GameInFolder();

        NewCloser().Choose(StreamStart).ShouldBeNull();
    }

    [Fact]
    public void Sem_janela_nao_escolhe()
    {
        ProcessIdentity game = _env.Start(900, "Game", StreamStart.AddMinutes(1));
        _fakes.Record(Folder);
        _fakes.Search.InFolder.Add(new FoundProcess(game, 0, Elevated: false));

        NewCloser().Choose(StreamStart).ShouldBeNull();
    }

    [Fact]
    public async Task Jogo_que_aceita_o_pedido_fecha()
    {
        ProcessIdentity game = GameInFolder();
        _env.ClosesPolitely.Add(game.Id);
        QuitGameCloser closer = NewCloser();

        QuitCloseResult result = await closer.CloseAsync(closer.Choose(StreamStart)!, TestContext.Current.CancellationToken);

        result.ShouldBe(QuitCloseResult.Closed);
        _env.Calls.ShouldContain("closeWindow:900:9000");
        _env.Calls.ShouldContain("wait:900:5000");
    }

    [Fact]
    public async Task Jogo_que_ignora_o_pedido_fica_aberto_e_nunca_e_encerrado()
    {
        _settings = _settings with
        {
            Controller = new ControllerSettings { CloseGame = new CloseGameSettings { ForceWithoutConfirm = true } },
        };
        ProcessIdentity game = GameInFolder();
        QuitGameCloser closer = NewCloser();

        QuitCloseResult result = await closer.CloseAsync(closer.Choose(StreamStart)!, TestContext.Current.CancellationToken);

        result.ShouldBe(QuitCloseResult.StillOpen);
        _env.Running.ShouldContain(game);
        _env.Calls.ShouldNotContain(call => call.StartsWith("kill", StringComparison.Ordinal));
        _env.Calls.ShouldNotContain("task:kill:900");
    }

    [Fact]
    public async Task Jogo_de_administrador_e_pedido_pela_tarefa()
    {
        ProcessIdentity game = GameInFolder(elevated: true);
        _env.ClosesPolitely.Add(game.Id);
        _env.AllowTask();
        QuitGameCloser closer = NewCloser();

        QuitCloseResult result = await closer.CloseAsync(closer.Choose(StreamStart)!, TestContext.Current.CancellationToken);

        result.ShouldBe(QuitCloseResult.Closed);
        _env.Calls.ShouldContain("task:close:900");
        _env.Calls.ShouldNotContain("task:kill:900");
    }

    [Fact]
    public async Task Janela_que_recusa_o_pedido_vai_para_a_tarefa()
    {
        ProcessIdentity game = GameInFolder();
        _env.DeniesClose.Add(game.Id);
        _env.ClosesPolitely.Add(game.Id);
        _env.AllowTask();
        QuitGameCloser closer = NewCloser();

        QuitCloseResult result = await closer.CloseAsync(closer.Choose(StreamStart)!, TestContext.Current.CancellationToken);

        result.ShouldBe(QuitCloseResult.Closed);
        _env.Calls.ShouldContain("task:close:900");
    }

    [Fact]
    public async Task Jogo_de_administrador_sem_a_tarefa_fica_aberto()
    {
        ProcessIdentity game = GameInFolder(elevated: true);
        QuitGameCloser closer = NewCloser();

        QuitCloseResult result = await closer.CloseAsync(closer.Choose(StreamStart)!, TestContext.Current.CancellationToken);

        result.ShouldBe(QuitCloseResult.StillOpen);
        _env.Running.ShouldContain(game);
    }

    [Fact]
    public async Task StartClosing_roda_fora_e_devolve_o_resultado()
    {
        ProcessIdentity game = GameInFolder();
        _env.ClosesPolitely.Add(game.Id);
        QuitGameCloser closer = NewCloser();

        closer.StartClosing(closer.Choose(StreamStart)!, TestContext.Current.CancellationToken);

        (await closer.Running).ShouldBe(QuitCloseResult.Closed);
    }
}

/// <summary>Playnite's record, the process search and the switch, for <see cref="QuitGameCloser"/>.</summary>
internal sealed class QuitFakes
{
    public FakeSource Source { get; } = new();

    public FakeSearch Search { get; } = new();

    public FakeFlags Flags { get; } = new();

    public void Record(string folder) =>
        Source.Text = "{ \"schemaVersion\": 1, \"name\": \"Wukong\", \"processId\": 0, \"installDirectory\": \""
            + folder.Replace("\\", "\\\\", StringComparison.Ordinal) + "\", \"startedAt\": \"2026-12-09T20:01:00Z\" }";

    public QuitGameCloser NewCloser(FakeGameEnvironment env, ICurrentSettingsProvider settings) =>
        new(new PauseTargetResolver(new GameNameResolver(Source, new FakeLookup()), Search), env, env, env, Flags, settings);

    internal sealed class FakeSource : IPlayniteGameSource
    {
        public string? Text { get; set; }

        public string? Read() => Text;
    }

    internal sealed class FakeLookup : IGameProcessLookup
    {
        public string? NameOfProcess(int processId, DateTimeOffset startedNoLaterThan) => null;

        public IReadOnlyList<string> ExecutablePathsOf(string processName) => [];
    }

    internal sealed class FakeSearch : IGameProcessSearch
    {
        public List<FoundProcess> InFolder { get; } = [];

        public FoundProcess? Find(int processId) => null;

        public IReadOnlyList<FoundProcess> WindowedInFolder(string folder) => InFolder;

        public IReadOnlyList<FoundProcess> WindowedDescendantsOf(int processId) => [];

        public IReadOnlyList<FoundProcess> ByName(IReadOnlyList<string> processNames) => [];
    }

    internal sealed class FakeFlags : IFeatureFlags
    {
        public bool On { get; set; }

        public bool IsEnabled(string key) => On && key == FeatureCatalog.CloseGameOnQuitKey;
    }
}
