using Shouldly;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Pause;

public sealed partial class PauseTargetResolverTests
{
    private static readonly DateTimeOffset _startedAt = new(2026, 12, 6, 20, 0, 0, TimeSpan.Zero);
    private const string Folder = @"D:\Games\Alpha";

    private readonly FakeSource _source = new();
    private readonly FakeLookup _lookup = new();
    private readonly FakeSearch _search = new();
    private readonly FakeTimeProvider _time = new(_startedAt);
    private readonly PauseTargetResolver _resolver;
    private AppSettings _settings = AppSettings.CreateDefault() with
    {
        Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
    };

    public PauseTargetResolverTests()
    {
        _resolver = new PauseTargetResolver(new GameNameResolver(_source, _lookup), _search, _time);
    }

    private static string Record(int processId = 4321, string folder = Folder) =>
        "{ \"schemaVersion\": 1, \"name\": \"Alpha\", \"processId\": " + processId.ToString(System.Globalization.CultureInfo.InvariantCulture)
        + ", \"installDirectory\": \"" + folder.Replace("\\", "\\\\", StringComparison.Ordinal) + "\", \"startedAt\": \"2026-12-06T20:00:00Z\" }";

    private static FoundProcess Game(int id, string name = "Alpha", bool elevated = false) =>
        new(new ProcessIdentity(id, name, _startedAt.AddMinutes(-30)), id * 10, elevated);

    [Fact]
    public void Sem_registro_do_playnite_nao_decide_nada()
    {
        _resolver.Resolve(_settings).ShouldBeNull();
    }

    [Fact]
    public void O_pid_da_extensao_vence_a_arvore()
    {
        _source.Text = Record();
        _lookup.Running[4321] = "Alpha";
        _search.ById[4321] = Game(4321);
        _search.InFolder.Add(Game(555, "Outro"));

        PauseTargetResult? result = _resolver.Resolve(_settings);

        result.ShouldNotBeNull();
        result.Source.ShouldBe(PauseTargetSources.Extension);
        result.Game!.Process.Id.ShouldBe(4321);
        result.Refused.ShouldBeNull();
    }

    private static FoundProcess Windowless(int id, string name = "delta-launcher") =>
        new(new ProcessIdentity(id, name, _startedAt.AddMinutes(-30)), 0, Elevated: false);

    [Fact]
    public void Pid_da_extensao_sem_janela_usa_o_filho_com_janela()
    {
        // The Delta case (D-M35-QUIT-JANELA): Playnite records the windowless starter
        // 'delta-launcher'; the window belongs to its child 'delta-shipping'.
        _source.Text = Record();
        _lookup.Running[4321] = "delta-launcher";
        _search.ById[4321] = Windowless(4321);
        _search.Descendants[4321] = [Game(999, "delta-shipping")];

        PauseTargetResult? result = _resolver.Resolve(_settings);

        result!.Source.ShouldBe(PauseTargetSources.Tree);
        result.Game!.Process.Id.ShouldBe(999);
        result.Game.Window.ShouldNotBe(0);
    }

    [Fact]
    public void Pid_da_extensao_sem_janela_usa_o_programa_com_janela_na_pasta()
    {
        _source.Text = Record();
        _lookup.Running[4321] = "delta-launcher";
        _search.ById[4321] = Windowless(4321);
        _search.InFolder.Add(Game(999, "delta-shipping"));

        _resolver.Resolve(_settings)!.Game!.Process.Id.ShouldBe(999);
    }

    [Fact]
    public void Pid_da_extensao_sem_janela_e_dois_com_janela_e_ambiguo()
    {
        _source.Text = Record();
        _lookup.Running[4321] = "delta-launcher";
        _search.ById[4321] = Windowless(4321);
        _search.InFolder.Add(Game(999, "delta-shipping"));
        _search.Descendants[4321] = [Game(998, "CrashReporter")];

        PauseTargetResult? result = _resolver.Resolve(_settings);

        result!.Game.ShouldBeNull();
        result.Refused.ShouldBe(new PauseOutcome(PauseResult.AmbiguousTarget));
    }

    [Fact]
    public void Pid_da_extensao_sem_janela_e_ninguem_com_janela_fica_como_antes()
    {
        _source.Text = Record();
        _lookup.Running[4321] = "delta-launcher";
        _search.ById[4321] = Windowless(4321);

        PauseTargetResult? result = _resolver.Resolve(_settings);

        result!.Source.ShouldBe(PauseTargetSources.Extension);
        result.Game!.Process.Id.ShouldBe(4321);
    }

    [Fact]
    public void Pid_da_extensao_de_administrador_sem_janela_vence_a_arvore()
    {
        _source.Text = Record();
        _lookup.Running[4321] = "Alpha";
        _search.ById[4321] = new FoundProcess(new ProcessIdentity(4321, "Alpha", _startedAt), 0, Elevated: true);
        _search.Descendants[4321] = [Game(999, "Child")];

        PauseTargetResult? result = _resolver.Resolve(_settings);

        result!.Source.ShouldBe(PauseTargetSources.Extension);
        result.Game!.Process.Id.ShouldBe(4321);
    }

    [Fact]
    public void Jogo_aberto_antes_da_sessao_vale_quando_vem_do_playnite()
    {
        _source.Text = Record();
        _lookup.Running[4321] = "Alpha";
        _search.ById[4321] = Game(4321); // started 30 minutes before "now"; the check of the session start is not used here

        _resolver.Resolve(_settings)!.Game.ShouldNotBeNull();
    }

    [Fact]
    public void Pid_invalido_cai_para_a_pasta_de_instalacao()
    {
        _source.Text = Record(processId: 4321);
        // 4321 is not running: not confirmed.
        _search.InFolder.Add(Game(777));

        PauseTargetResult? result = _resolver.Resolve(_settings);

        result!.Source.ShouldBe(PauseTargetSources.Tree);
        result.Game!.Process.Id.ShouldBe(777);
    }

    [Fact]
    public void Pid_invalido_cai_para_os_descendentes_do_pid_informado()
    {
        _source.Text = Record(processId: 4321, folder: string.Empty);
        _search.Descendants[4321] = [Game(888)];

        PauseTargetResult? result = _resolver.Resolve(_settings);

        result!.Source.ShouldBe(PauseTargetSources.Tree);
        result.Game!.Process.Id.ShouldBe(888);
    }

    [Fact]
    public void O_mesmo_programa_achado_pela_pasta_e_pela_arvore_conta_uma_vez()
    {
        _source.Text = Record();
        _search.InFolder.Add(Game(777));
        _search.Descendants[4321] = [Game(777)];

        _resolver.Resolve(_settings)!.Game!.Process.Id.ShouldBe(777);
    }

    [Fact]
    public void Dois_candidatos_com_janela_sao_ambiguos()
    {
        _source.Text = Record();
        _search.InFolder.Add(Game(777));
        _search.InFolder.Add(Game(778, "Launcher2"));

        PauseTargetResult? result = _resolver.Resolve(_settings);

        result!.Game.ShouldBeNull();
        result.Refused.ShouldBe(new PauseOutcome(PauseResult.AmbiguousTarget));
        result.Source.ShouldBe(PauseTargetSources.Tree);
    }

    [Fact]
    public void Candidato_protegido_nao_conta_para_a_ambiguidade()
    {
        _source.Text = Record();
        _search.InFolder.Add(Game(777));
        _search.InFolder.Add(Game(778, "Playnite.FullscreenApp"));

        _resolver.Resolve(_settings)!.Game!.Process.Id.ShouldBe(777);
    }

    [Fact]
    public void Ninguem_na_pasta_nem_na_arvore_deixa_para_a_janela_da_frente()
    {
        _source.Text = Record();

        _resolver.Resolve(_settings).ShouldBeNull();
    }

    [Theory]
    [InlineData("explorer")]
    [InlineData("SunshineHelper")]
    [InlineData("sunshine")]
    [InlineData("EasyAntiCheat")]
    [InlineData("BEService.exe")]
    [InlineData("vgc")]
    public void Windows_sunshine_o_app_e_anticheat_sao_recusados_mesmo_vindos_do_playnite(string name)
    {
        _source.Text = Record();
        _lookup.Running[4321] = name;
        _search.ById[4321] = Game(4321, name);

        PauseTargetResult? result = _resolver.Resolve(_settings);

        result!.Game.ShouldBeNull();
        result.Refused!.Result.ShouldBe(PauseResult.Protected);
        result.Source.ShouldBe(PauseTargetSources.Extension);
    }

    [Fact]
    public void A_lista_do_usuario_e_recusada_mesmo_vinda_do_playnite()
    {
        _settings = _settings with
        {
            Controller = new ControllerSettings { CloseGame = new CloseGameSettings { ProtectedNames = ["Alpha"] } },
        };
        _source.Text = Record();
        _lookup.Running[4321] = "Alpha";
        _search.ById[4321] = Game(4321);

        PauseTargetResult? result = _resolver.Resolve(_settings);

        result!.Game.ShouldBeNull();
        result.Refused.ShouldBe(new PauseOutcome(PauseResult.Protected, "on the protected list"));
    }

    [Fact]
    public void O_launcher_e_recusado_mesmo_vindo_do_playnite()
    {
        _source.Text = Record();
        _lookup.Running[4321] = "Playnite.FullscreenApp";
        _search.ById[4321] = Game(4321, "Playnite.FullscreenApp");

        _resolver.Resolve(_settings)!.Refused!.Result.ShouldBe(PauseResult.Protected);
    }

    [Fact]
    public void O_modo_janela_do_playnite_e_recusado_como_launcher_mesmo_sem_lista()
    {
        _settings = AppSettings.CreateDefault();
        _source.Text = Record();
        _lookup.Running[4321] = "Playnite.DesktopApp";
        _search.ById[4321] = Game(4321, "Playnite.DesktopApp");

        PauseTargetResult? result = _resolver.Resolve(_settings);

        result!.Game.ShouldBeNull();
        result.Refused.ShouldBe(new PauseOutcome(PauseResult.Protected, "the launcher"));
    }

    [Fact]
    public void Jogo_de_administrador_chega_marcado_como_elevado()
    {
        _source.Text = Record();
        _lookup.Running[4321] = "Alpha";
        _search.ById[4321] = Game(4321, elevated: true);

        _resolver.Resolve(_settings)!.Game!.Elevated.ShouldBeTrue();
    }

    [Fact]
    public void A_lista_de_anticheat_nao_tem_nomes_do_windows_nem_do_sunshine()
    {
        AntiCheatProcesses.Contains("EasyAntiCheat.exe").ShouldBeTrue();
        AntiCheatProcesses.Contains("explorer").ShouldBeFalse();
        foreach (string name in AntiCheatProcesses.Names)
        {
            LauncherSettings.ForbiddenNames.ShouldNotContain(name);
        }
    }

    private sealed class FakeSource : IPlayniteGameReader
    {
        public string? Text { get; set; }

        public PlayniteGameRecord? GameThatMayBeOpen() => PlayniteGameRecord.TryParse(Text);

        /// <summary>Whoever looks for the game never asks whether a game is open: the one left behind counts too.</summary>
        public bool GameIsOpen() => throw new NotSupportedException();

        public IDisposable Watch(Action changed) => throw new NotSupportedException();
    }

    private sealed class FakeLookup : IGameProcessLookup
    {
        public Dictionary<int, string> Running { get; } = [];

        public string? NameOfProcess(int processId, DateTimeOffset startedNoLaterThan) =>
            Running.TryGetValue(processId, out string? name) ? name : null;

        public IReadOnlyList<string> ExecutablePathsOf(string processName) => [];
    }

    private sealed class FakeSearch : IGameProcessSearch
    {
        public Dictionary<int, FoundProcess> ById { get; } = [];

        public List<FoundProcess> InFolder { get; } = [];

        public Dictionary<int, IReadOnlyList<FoundProcess>> Descendants { get; } = [];

        public int FolderSearches { get; private set; }

        public FoundProcess? Find(int processId) => ById.GetValueOrDefault(processId);

        public IReadOnlyList<FoundProcess> WindowedInFolder(string folder)
        {
            FolderSearches++;
            return folder == Folder ? InFolder : [];
        }

        public IReadOnlyList<FoundProcess> WindowedDescendantsOf(int processId) =>
            Descendants.TryGetValue(processId, out IReadOnlyList<FoundProcess>? list) ? list : [];

        public IReadOnlyList<FoundProcess> ByName(IReadOnlyList<string> processNames) => [];
    }
}
