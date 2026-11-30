using Shouldly;
using SunshineHelper.Application.Playnite;
using Xunit;

namespace SunshineHelper.Application.Tests.Playnite;

public sealed class PlayniteExtensionServiceTests
{
    private const string Source = "C:\\App\\playnite-extension\\SunshineHelper.PlayniteBridge";
    private const string Folder = "C:\\Users\\me\\AppData\\Roaming\\Playnite";
    private const string Target = Folder + "\\Extensions\\SunshineHelper.PlayniteBridge";

    private readonly FakeFiles _files = new();
    private readonly PlayniteExtensionService _service;

    public PlayniteExtensionServiceTests()
    {
        _service = new PlayniteExtensionService(_files, Source);
        _files.Files[Source + "\\extension.yaml"] = Manifest("0.1.0");
        _files.Directories.Add(Folder);
        _files.Files[Folder + "\\config.json"] = "{}";
    }

    private static string Manifest(string version, string id = PlayniteExtensionService.ExtensionId) =>
        "Id: " + id + "\nName: SunshineHelper bridge\nVersion: " + version + "\nType: Script\n";

    [Fact]
    public void Sem_pasta_nao_ha_o_que_fazer()
    {
        _service.GetState(null).ShouldBe(PlayniteExtensionState.FolderNotSet);
        _service.GetState("   ").ShouldBe(PlayniteExtensionState.FolderNotSet);
    }

    [Theory]
    [InlineData("C:\\Nao\\Existe")]
    [InlineData("relativa")]
    public void Pasta_que_nao_e_do_playnite_e_recusada(string folder)
    {
        _service.GetState(folder).ShouldBe(PlayniteExtensionState.FolderInvalid);
    }

    [Fact]
    public void Pasta_sem_config_nem_biblioteca_nao_e_do_playnite()
    {
        _files.Files.Remove(Folder + "\\config.json");

        _service.GetState(Folder).ShouldBe(PlayniteExtensionState.FolderInvalid);
    }

    [Fact]
    public void Pasta_com_a_biblioteca_basta_para_o_playnite_portatil()
    {
        _files.Files.Remove(Folder + "\\config.json");
        _files.Directories.Add(Folder + "\\library");

        _service.GetState(Folder).ShouldBe(PlayniteExtensionState.NotInstalled);
    }

    [Fact]
    public void Aceita_a_pasta_entre_aspas_e_com_espacos()
    {
        _service.GetState("  \"" + Folder + "\" ").ShouldBe(PlayniteExtensionState.NotInstalled);
    }

    [Fact]
    public void Sem_os_arquivos_da_extensao_no_app_diz_que_faltam()
    {
        _files.Files.Remove(Source + "\\extension.yaml");

        _service.GetState(Folder).ShouldBe(PlayniteExtensionState.SourceMissing);
        _service.Install(Folder).Outcome.ShouldBe(PlayniteExtensionOutcome.Refused);
    }

    [Fact]
    public void Instala_so_na_pasta_da_extensao()
    {
        var result = _service.Install(Folder);

        result.Outcome.ShouldBe(PlayniteExtensionOutcome.Done);
        result.State.ShouldBe(PlayniteExtensionState.Installed);
        _files.Replaced.ShouldBe([(Source, Target)]);
    }

    [Fact]
    public void Instala_na_pasta_dada_sem_as_aspas()
    {
        _service.Install("\"" + Folder + "\"");

        _files.Replaced.ShouldBe([(Source, Target)]);
    }

    [Fact]
    public void Versao_diferente_pede_atualizar_e_atualizar_funciona()
    {
        _files.Directories.Add(Target);
        _files.Files[Target + "\\extension.yaml"] = Manifest("0.0.9");

        _service.GetState(Folder).ShouldBe(PlayniteExtensionState.Outdated);

        var result = _service.Install(Folder);

        result.Outcome.ShouldBe(PlayniteExtensionOutcome.Done);
        _files.Replaced.ShouldHaveSingleItem();
    }

    [Fact]
    public void Mesma_versao_conta_como_instalada()
    {
        _files.Directories.Add(Target);
        _files.Files[Target + "\\extension.yaml"] = Manifest("0.1.0");

        _service.GetState(Folder).ShouldBe(PlayniteExtensionState.Installed);
    }

    [Fact]
    public void Pasta_com_o_nome_da_extensao_que_nao_e_a_nossa_nunca_e_tocada()
    {
        _files.Directories.Add(Target);
        _files.Files[Target + "\\extension.yaml"] = Manifest("1.0.0", id: "OutraCoisa");

        _service.GetState(Folder).ShouldBe(PlayniteExtensionState.NotOurs);
        _service.Install(Folder).Outcome.ShouldBe(PlayniteExtensionOutcome.Refused);
        _service.Remove(Folder).Outcome.ShouldBe(PlayniteExtensionOutcome.Refused);
        _files.Replaced.ShouldBeEmpty();
        _files.Deleted.ShouldBeEmpty();
    }

    [Fact]
    public void Pasta_com_o_nome_da_extensao_sem_manifesto_tambem_nao_e_tocada()
    {
        _files.Directories.Add(Target);

        _service.GetState(Folder).ShouldBe(PlayniteExtensionState.NotOurs);
    }

    [Fact]
    public void Remove_so_o_que_e_nosso()
    {
        _files.Directories.Add(Target);
        _files.Files[Target + "\\extension.yaml"] = Manifest("0.1.0");

        var result = _service.Remove(Folder);

        result.Outcome.ShouldBe(PlayniteExtensionOutcome.Done);
        _files.Deleted.ShouldBe([Target]);
        result.State.ShouldBe(PlayniteExtensionState.NotInstalled);
    }

    [Fact]
    public void Remover_o_que_nao_esta_instalado_e_recusado()
    {
        var result = _service.Remove(Folder);

        result.Outcome.ShouldBe(PlayniteExtensionOutcome.Refused);
        result.State.ShouldBe(PlayniteExtensionState.NotInstalled);
        _files.Deleted.ShouldBeEmpty();
    }

    [Fact]
    public void Disco_que_recusa_volta_como_falha_com_o_motivo()
    {
        _files.Throw = new UnauthorizedAccessException("sem permissão");

        var result = _service.Install(Folder);

        result.Outcome.ShouldBe(PlayniteExtensionOutcome.Failed);
        result.Error.ShouldBe("sem permissão");
    }

    [Fact]
    public void Disco_que_recusa_ao_remover_volta_como_falha()
    {
        _files.Directories.Add(Target);
        _files.Files[Target + "\\extension.yaml"] = Manifest("0.1.0");
        _files.Throw = new IOException("em uso");

        var result = _service.Remove(Folder);

        result.Outcome.ShouldBe(PlayniteExtensionOutcome.Failed);
        result.Error.ShouldBe("em uso");
    }

    [Fact]
    public void Sugere_a_pasta_do_playnite_instalado_quando_ela_existe()
    {
        _service.SuggestFolder("C:\\Users\\me\\AppData\\Roaming").ShouldBe(Folder);
        _service.SuggestFolder("C:\\Outro").ShouldBeNull();
    }

    [Fact]
    public void Valor_do_manifesto_ignora_aspas_e_espacos()
    {
        _files.Directories.Add(Target);
        _files.Files[Target + "\\extension.yaml"] = "Id: \"" + PlayniteExtensionService.ExtensionId + "\"\r\nVersion:   '0.1.0'  \r\n";

        _service.GetState(Folder).ShouldBe(PlayniteExtensionState.Installed);
    }

    private sealed class FakeFiles : IPlayniteFiles
    {
        public HashSet<string> Directories { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, string> Files { get; } = new(StringComparer.OrdinalIgnoreCase);

        public List<(string Source, string Destination)> Replaced { get; } = [];

        public List<string> Deleted { get; } = [];

        public Exception? Throw { get; set; }

        public bool DirectoryExists(string path) => Directories.Contains(path);

        public bool FileExists(string path) => Files.ContainsKey(path);

        public string? ReadText(string path) => Files.TryGetValue(path, out string? text) ? text : null;

        public void ReplaceDirectory(string source, string destination)
        {
            if (Throw is not null)
            {
                throw Throw;
            }

            Replaced.Add((source, destination));
            Directories.Add(destination);
            Files[destination + "\\extension.yaml"] = Files[source + "\\extension.yaml"];
        }

        public void DeleteDirectory(string path)
        {
            if (Throw is not null)
            {
                throw Throw;
            }

            Deleted.Add(path);
            Directories.Remove(path);
            Files.Remove(path + "\\extension.yaml");
        }
    }
}
