using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Tests.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Playnite;

public sealed class GameNameResolverTests
{
    private static readonly DateTimeOffset _startedAt = new(2026, 11, 29, 22, 0, 0, TimeSpan.Zero);

    private readonly FakeSource _source = new();
    private readonly FakeLookup _processes = new();
    private readonly ListDiagnosticLog _log = new();
    private readonly GameNameResolver _resolver;

    public GameNameResolverTests()
    {
        _resolver = new GameNameResolver(_source, _processes, _log);
    }

    private static string Record(string name = "Super Mario Odyssey", int processId = 4321, string folder = "") =>
        "{ \"schemaVersion\": 1, \"name\": \"" + name + "\", \"processId\": " + processId.ToString(System.Globalization.CultureInfo.InvariantCulture)
        + ", \"installDirectory\": \"" + folder.Replace("\\", "\\\\", StringComparison.Ordinal) + "\", \"startedAt\": \"2026-11-29T22:00:00Z\" }";

    [Fact]
    public void Pid_informado_so_vale_quando_o_processo_existe()
    {
        _source.Text = Record(processId: 4321);

        _resolver.ConfirmedProcessId().ShouldBeNull();

        _processes.Running[4321] = "SuperOdysseyRecomp";

        _resolver.ConfirmedProcessId().ShouldBe(4321);
    }

    [Fact]
    public void Pid_zero_ou_sem_arquivo_nao_e_confirmado()
    {
        _resolver.ConfirmedProcessId().ShouldBeNull();

        _source.Text = Record(processId: 0);
        _processes.Running[0] = "System";

        _resolver.ConfirmedProcessId().ShouldBeNull();
    }

    [Fact]
    public void Sem_a_extensao_nao_se_sabe_o_nome()
    {
        _resolver.Resolve("SuperOdysseyRecomp").ShouldBeNull();
        _resolver.Display("SuperOdysseyRecomp").ShouldBe("SuperOdysseyRecomp");
    }

    [Fact]
    public void Processo_do_registro_ganha_o_nome_do_playnite()
    {
        _source.Text = Record();
        _processes.Running[4321] = "SuperOdysseyRecomp";

        _resolver.Resolve("SuperOdysseyRecomp").ShouldBe("Super Mario Odyssey");
        _resolver.Display("SuperOdysseyRecomp").ShouldBe("Super Mario Odyssey");
    }

    [Theory]
    [InlineData("superodysseyrecomp")]
    [InlineData("SuperOdysseyRecomp.exe")]
    [InlineData("  SuperOdysseyRecomp ")]
    public void Compara_sem_ligar_para_maiusculas_nem_para_o_exe(string asked)
    {
        _source.Text = Record();
        _processes.Running[4321] = "SuperOdysseyRecomp";

        _resolver.Resolve(asked).ShouldBe("Super Mario Odyssey");
    }

    [Fact]
    public void Outro_programa_nao_ganha_o_nome()
    {
        _source.Text = Record();
        _processes.Running[4321] = "SuperOdysseyRecomp";

        _resolver.Resolve("Playnite.FullscreenApp").ShouldBeNull();
        _resolver.Display("Playnite.FullscreenApp").ShouldBe("Playnite.FullscreenApp");
    }

    [Fact]
    public void Pergunta_pelo_processo_com_o_limite_de_inicio_do_registro()
    {
        _source.Text = Record();
        _processes.Running[4321] = "SuperOdysseyRecomp";

        _resolver.Resolve("SuperOdysseyRecomp").ShouldNotBeNull();

        _processes.AskedNoLaterThan.ShouldBe(_startedAt.AddMinutes(1));
    }

    [Fact]
    public void Intermediario_no_processo_acha_o_jogo_pela_pasta_de_instalacao()
    {
        _source.Text = Record(name: "Super Mario Bros. Wonder", processId: 777, folder: "D:\\Games\\Wonder");
        _processes.Running[777] = "launcher-stub";
        _processes.Paths["wonder"] = ["D:\\Games\\Wonder\\bin\\wonder.exe"];

        _resolver.Resolve("wonder").ShouldBe("Super Mario Bros. Wonder");
    }

    [Theory]
    [InlineData("D:\\Games\\Wonder2\\wonder.exe")]
    [InlineData("D:\\Games\\wonder.exe")]
    [InlineData("E:\\Games\\Wonder\\wonder.exe")]
    public void Pasta_parecida_ou_diferente_nao_conta(string path)
    {
        _source.Text = Record(name: "Super Mario Bros. Wonder", folder: "D:\\Games\\Wonder");
        _processes.Paths["wonder"] = [path];

        _resolver.Resolve("wonder").ShouldBeNull();
    }

    [Fact]
    public void Pasta_de_instalacao_ignora_maiusculas_e_barra_no_fim()
    {
        _source.Text = Record(name: "Wonder", folder: "d:\\games\\wonder\\");
        _processes.Paths["wonder"] = ["D:\\Games\\Wonder\\wonder.exe"];

        _resolver.Resolve("wonder").ShouldBe("Wonder");
    }

    [Fact]
    public void Sem_pasta_nem_processo_conhecido_nao_adivinha()
    {
        _source.Text = Record(processId: 0, folder: string.Empty);
        _processes.Paths["wonder"] = ["D:\\Games\\Wonder\\wonder.exe"];

        _resolver.Resolve("wonder").ShouldBeNull();
    }

    [Fact]
    public void Lembra_o_nome_depois_que_o_jogo_fecha_e_o_arquivo_some()
    {
        _source.Text = Record();
        _processes.Running[4321] = "SuperOdysseyRecomp";
        _resolver.Resolve("SuperOdysseyRecomp").ShouldBe("Super Mario Odyssey");

        _source.Text = null;
        _processes.Running.Clear();

        _resolver.Resolve("SuperOdysseyRecomp").ShouldBe("Super Mario Odyssey");
    }

    [Fact]
    public void Registro_novo_do_mesmo_programa_troca_o_nome()
    {
        _source.Text = Record(name: "Jogo A", processId: 10);
        _processes.Running[10] = "retroarch";
        _resolver.Resolve("retroarch").ShouldBe("Jogo A");

        _source.Text = Record(name: "Jogo B", processId: 11);
        _processes.Running[11] = "retroarch";

        _resolver.Resolve("retroarch").ShouldBe("Jogo B");
    }

    [Fact]
    public void Diz_no_log_uma_vez_quando_acha_o_nome()
    {
        _source.Text = Record();
        _processes.Running[4321] = "SuperOdysseyRecomp";

        _resolver.Resolve("SuperOdysseyRecomp");
        _resolver.Resolve("SuperOdysseyRecomp");

        _log.Entries.Count(e => e.Message.Contains("is the game 'Super Mario Odyssey'", StringComparison.Ordinal)).ShouldBe(1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Sem_nome_de_processo_nao_se_sabe_nada(string? name)
    {
        _source.Text = Record();

        _resolver.Resolve(name).ShouldBeNull();
        _resolver.Display(name).ShouldBe(name ?? string.Empty);
    }

    [Fact]
    public void Arquivo_que_nao_pode_ser_lido_cai_no_nome_do_processo()
    {
        _source.Throw = new IOException("em uso");

        _resolver.Display("wonder").ShouldBe("wonder");
    }

    [Fact]
    public void Registro_quebrado_cai_no_nome_do_processo()
    {
        _source.Text = "{ quebrado";

        _resolver.Display("wonder").ShouldBe("wonder");
    }

    private sealed class FakeSource : IPlayniteGameSource
    {
        public string? Text { get; set; }

        public Exception? Throw { get; set; }

        public string? Read() => Throw is null ? Text : throw Throw;
    }

    private sealed class FakeLookup : IGameProcessLookup
    {
        public Dictionary<int, string> Running { get; } = [];

        public Dictionary<string, IReadOnlyList<string>> Paths { get; } = new(StringComparer.OrdinalIgnoreCase);

        public DateTimeOffset? AskedNoLaterThan { get; private set; }

        public string? NameOfProcess(int processId, DateTimeOffset startedNoLaterThan)
        {
            AskedNoLaterThan = startedNoLaterThan;
            return Running.TryGetValue(processId, out string? name) ? name : null;
        }

        public IReadOnlyList<string> ExecutablePathsOf(string processName) =>
            Paths.TryGetValue(processName, out IReadOnlyList<string>? paths) ? paths : [];
    }
}
