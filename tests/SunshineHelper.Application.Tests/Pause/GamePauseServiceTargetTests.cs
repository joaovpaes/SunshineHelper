using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.CloseGame;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Pause;

/// <summary>Q2a: with <c>overlay.freezeFirst</c> on, the game is found through Playnite before the
/// window in front; with it off, the path of before.</summary>
public sealed class GamePauseServiceTargetTests : IDisposable
{
    private const string Folder = @"D:\Games\Odyssey";
    private static readonly DateTimeOffset _sessionStart = new(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeGameEnvironment _env = new();
    private readonly FakeProcessPauser _pauser = new();
    private readonly FakeSessionSnapshotStore _session = new();
    private readonly FakeSessionSnapshotStore _paused = new();
    private readonly FakeTimeProvider _time = new(_sessionStart.AddMinutes(30));
    private readonly ListDiagnosticLog _log = new();
    private readonly FakeCurrentSettingsProvider _settings;
    private readonly Flags _flags = new();
    private readonly Source _source = new();
    private readonly Lookup _lookup = new();
    private readonly Search _search = new();
    private readonly GamePauseService _service;
    private readonly ProcessIdentity _playnite;
    private readonly ProcessIdentity _front;
    private readonly ProcessIdentity _game;

    public GamePauseServiceTargetTests()
    {
        _settings = new FakeCurrentSettingsProvider(
            AppSettings.CreateDefault() with
            {
                Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
                Controller = new ControllerSettings { Overlay = new OverlaySettings { PauseGame = true } },
            });
        _session.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, [], "tv-4k", "Sala").WithState(SessionState.Applied));
        var targets = new PauseTargetResolver(new GameNameResolver(_source, _lookup), _search);
        _service = new GamePauseService(_env, _pauser, _paused, _settings, new SessionStatusReader(_session), _time, _log, _env, _flags, targets);

        _playnite = _env.Start(100, "Playnite.FullscreenApp", _sessionStart.AddSeconds(2));
        _front = _env.Start(300, "Discord", _sessionStart.AddHours(-2));
        // The game was open before the stream began: Playnite still points at it.
        _game = _env.Start(200, "SuperOdysseyRecomp", _sessionStart.AddHours(-1));
        _env.Focus(_front);

        _source.Text = "{ \"schemaVersion\": 1, \"name\": \"Odyssey\", \"processId\": 200, \"installDirectory\": \""
            + Folder.Replace("\\", "\\\\", StringComparison.Ordinal) + "\", \"startedAt\": \"2026-11-29T09:00:00Z\" }";
        _lookup.Running[200] = "SuperOdysseyRecomp";
        _search.ById[200] = new FoundProcess(_game, 2000, Elevated: false);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => _service.Dispose();

    [Fact]
    public async Task Chave_desligada_usa_a_janela_da_frente_como_sempre()
    {
        PauseOutcome outcome = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        outcome.ShouldBe(new PauseOutcome(PauseResult.Protected, "it was open before the stream"));
        outcome.Source.ShouldBeNull();
        _pauser.Calls.ShouldBeEmpty();
        _log.Entries.ShouldNotContain(entry => entry.Message.Contains("target:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Chave_ligada_acha_o_jogo_pela_extensao_mesmo_aberto_antes_da_sessao()
    {
        _flags.On = true;

        PauseOutcome outcome = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        outcome.ShouldBe(new PauseOutcome(PauseResult.Paused, Source: PauseTargetSources.Extension));
        _pauser.Calls.ShouldBe(["suspend:200"]);
        PausedGameSerializer.TryDeserialize(_paused.Content!)!.ToIdentity().ShouldBe(_game);
        _log.Entries.ShouldContain(entry => entry.Message == "target: extension ('SuperOdysseyRecomp')");
    }

    [Fact]
    public async Task Pid_invalido_cai_para_a_arvore()
    {
        _flags.On = true;
        _lookup.Running.Clear();
        _search.InFolder.Add(new FoundProcess(_game, 2000, Elevated: false));

        PauseOutcome outcome = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        outcome.Source.ShouldBe(PauseTargetSources.Tree);
        outcome.Result.ShouldBe(PauseResult.Paused);
        _pauser.Calls.ShouldBe(["suspend:200"]);
    }

    [Fact]
    public async Task Dois_candidatos_nao_congelam_nada()
    {
        _flags.On = true;
        _lookup.Running.Clear();
        _search.InFolder.Add(new FoundProcess(_game, 2000, Elevated: false));
        _search.InFolder.Add(new FoundProcess(_env.Start(400, "Helper", _sessionStart.AddHours(-1)), 4000, Elevated: false));

        PauseOutcome outcome = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        outcome.ShouldBe(new PauseOutcome(PauseResult.AmbiguousTarget, Source: PauseTargetSources.Tree));
        _pauser.Calls.ShouldBeEmpty();
        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Sem_registro_do_playnite_cai_para_a_janela_da_frente()
    {
        _flags.On = true;
        _source.Text = null;
        var front = _env.Start(500, "SomeGame", _sessionStart.AddMinutes(5));
        _env.Focus(front);

        PauseOutcome outcome = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        outcome.ShouldBe(new PauseOutcome(PauseResult.Paused, Source: PauseTargetSources.Front));
        _pauser.Calls.ShouldBe(["suspend:500"]);
    }

    [Fact]
    public async Task Chave_ligada_continua_recusando_o_que_a_janela_da_frente_recusaria()
    {
        _flags.On = true;
        _source.Text = null; // Playnite knows nothing: the old path, with its protections

        PauseOutcome outcome = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        outcome.Result.ShouldBe(PauseResult.Protected);
        outcome.Source.ShouldBe(PauseTargetSources.Front);
    }

    [Fact]
    public async Task Anticheat_vindo_do_playnite_e_recusado()
    {
        _flags.On = true;
        var anticheat = _env.Start(600, "EasyAntiCheat", _sessionStart.AddMinutes(5));
        _lookup.Running[200] = "EasyAntiCheat";
        _search.ById[200] = new FoundProcess(anticheat, 6000, Elevated: false);

        PauseOutcome outcome = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        outcome.Result.ShouldBe(PauseResult.Protected);
        outcome.Source.ShouldBe(PauseTargetSources.Extension);
        _pauser.Calls.ShouldBeEmpty();
        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Chave_ligada_com_a_opcao_desligada_pausa_mesmo_assim()
    {
        _flags.On = true;
        _settings.Current = _settings.Current with { Controller = new ControllerSettings { Overlay = new OverlaySettings { PauseGame = false } } };

        PauseOutcome outcome = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        outcome.Result.ShouldBe(PauseResult.Paused);
        _pauser.Calls.ShouldBe(["suspend:200"]);
    }

    [Fact]
    public async Task Chave_desligada_com_a_opcao_desligada_nao_pausa_como_hoje()
    {
        _settings.Current = _settings.Current with { Controller = new ControllerSettings { Overlay = new OverlaySettings { PauseGame = false } } };

        PauseOutcome outcome = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        outcome.Result.ShouldBe(PauseResult.Disabled);
        _pauser.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Jogo_nas_excecoes_nao_pausa_e_o_log_diz_o_motivo()
    {
        _flags.On = true;
        _settings.Current = _settings.Current with
        {
            Controller = new ControllerSettings { Overlay = new OverlaySettings { PauseGame = false, PauseExceptions = ["superodysseyrecomp.exe"] } },
        };

        PauseOutcome outcome = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        outcome.Result.ShouldBe(PauseResult.Excepted);
        outcome.Source.ShouldBe(PauseTargetSources.Extension);
        _pauser.Calls.ShouldBeEmpty();
        _paused.Content.ShouldBeNull();
        _log.Entries.ShouldContain(entry => entry.Message.Contains("pause exceptions", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Excecoes_nao_valem_com_a_chave_desligada()
    {
        _settings.Current = _settings.Current with
        {
            Controller = new ControllerSettings { Overlay = new OverlaySettings { PauseGame = true, PauseExceptions = ["SomeGame"] } },
        };
        _env.Focus(_env.Start(500, "SomeGame", _sessionStart.AddMinutes(5)));

        PauseOutcome outcome = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        outcome.Result.ShouldBe(PauseResult.Paused);
    }

    [Fact]
    public async Task A_linha_de_abertura_do_overlay_diz_de_onde_veio_o_alvo()
    {
        _flags.On = true;

        PauseOutcome outcome = await _service.PauseWithDetailAsync(_env.Foreground, Token);

        OverlayOpenReport.PauseText(outcome).ShouldBe("Paused; target=extension");
        OverlayOpenReport.PauseText(new PauseOutcome(PauseResult.Paused)).ShouldBe("Paused");
    }

    [Fact]
    public void A_chave_esta_no_catalogo_e_comeca_desligada()
    {
        FeatureCatalog.All.ShouldContain(feature => feature.Key == FeatureCatalog.FreezeFirstKey);
        new FeatureFlags(_settings).IsEnabled(FeatureCatalog.FreezeFirstKey).ShouldBeFalse();
    }

    private sealed class Flags : IFeatureFlags
    {
        public bool On { get; set; }

        public bool IsEnabled(string key) => On && key == FeatureCatalog.FreezeFirstKey;
    }

    private sealed class Source : IPlayniteGameSource
    {
        public string? Text { get; set; }

        public string? Read() => Text;
    }

    private sealed class Lookup : IGameProcessLookup
    {
        public Dictionary<int, string> Running { get; } = [];

        public string? NameOfProcess(int processId, DateTimeOffset startedNoLaterThan) =>
            Running.TryGetValue(processId, out string? name) ? name : null;

        public IReadOnlyList<string> ExecutablePathsOf(string processName) => [];
    }

    private sealed class Search : IGameProcessSearch
    {
        public Dictionary<int, FoundProcess> ById { get; } = [];

        public List<FoundProcess> InFolder { get; } = [];

        public FoundProcess? Find(int processId) => ById.GetValueOrDefault(processId);

        public IReadOnlyList<FoundProcess> WindowedInFolder(string folder) => folder == Folder ? InFolder : [];

        public IReadOnlyList<FoundProcess> WindowedDescendantsOf(int processId) => [];
    }
}
