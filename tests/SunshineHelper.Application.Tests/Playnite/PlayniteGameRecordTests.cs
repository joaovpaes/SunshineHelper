using Shouldly;
using SunshineHelper.Application.Playnite;
using Xunit;

namespace SunshineHelper.Application.Tests.Playnite;

public sealed class PlayniteGameRecordTests
{
    private const string Valid = """
        { "schemaVersion": 1, "name": "Alpha Game", "processId": 4321,
          "installDirectory": "D:\\Games\\Alpha", "startedAt": "2026-11-29T22:00:00.0000000Z" }
        """;

    [Fact]
    public void Le_o_que_a_extensao_grava()
    {
        var record = PlayniteGameRecord.TryParse(Valid);

        record.ShouldNotBeNull();
        record.Name.ShouldBe("Alpha Game");
        record.ProcessId.ShouldBe(4321);
        record.InstallDirectory.ShouldBe("D:\\Games\\Alpha");
        record.StartedAt.ShouldBe(new DateTimeOffset(2026, 11, 29, 22, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void Le_a_origem_do_jogo_e_limpa_o_texto()
    {
        var record = PlayniteGameRecord.TryParse("""{ "schemaVersion": 1, "name": "Jogo", "source": "  Ste\tam  " }""");

        record.ShouldNotBeNull();
        record.Source.ShouldBe("Steam");
    }

    [Fact]
    public void Origem_ausente_ou_do_tipo_errado_fica_vazia_e_o_registro_continua_valendo()
    {
        PlayniteGameRecord.TryParse("""{ "schemaVersion": 1, "name": "Jogo" }""")!.Source.ShouldBeEmpty();
        PlayniteGameRecord.TryParse("""{ "schemaVersion": 1, "name": "Jogo", "source": 5 }""")!.Source.ShouldBeEmpty();
    }

    [Fact]
    public void Origem_comprida_e_cortada()
    {
        var record = PlayniteGameRecord.TryParse("{ \"schemaVersion\": 1, \"name\": \"Jogo\", \"source\": \"" + new string('x', 200) + "\" }");

        record!.Source.Length.ShouldBe(PlayniteGameRecord.MaxNameLength);
    }

    [Fact]
    public void Aceita_o_marcador_de_ordem_de_bytes_no_inicio()
    {
        PlayniteGameRecord.TryParse("\uFEFF" + Valid).ShouldNotBeNull();
    }

    [Fact]
    public void Sem_processo_nem_pasta_ainda_vale()
    {
        var record = PlayniteGameRecord.TryParse("""{ "schemaVersion": 1, "name": "Jogo" }""");

        record.ShouldNotBeNull();
        record.ProcessId.ShouldBe(0);
        record.InstallDirectory.ShouldBeEmpty();
        record.StartedAt.ShouldBe(DateTimeOffset.MinValue);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("não é json")]
    [InlineData("[]")]
    [InlineData("""{ "name": "Sem versão" }""")]
    [InlineData("""{ "schemaVersion": 3, "name": "Versão que não conheço" }""")]
    [InlineData("""{ "schemaVersion": "1", "name": "Versão em texto" }""")]
    [InlineData("""{ "schemaVersion": 1 }""")]
    [InlineData("""{ "schemaVersion": 1, "name": "   " }""")]
    [InlineData("""{ "schemaVersion": 1, "name": 7 }""")]
    public void Texto_que_nao_e_um_registro_e_ignorado(string? json)
    {
        PlayniteGameRecord.TryParse(json).ShouldBeNull();
    }

    [Fact]
    public void Arquivo_grande_demais_e_ignorado()
    {
        string big = "{ \"schemaVersion\": 1, \"name\": \"Jogo\", \"installDirectory\": \"" + new string('a', PlayniteGameRecord.MaxBytes) + "\" }";

        PlayniteGameRecord.TryParse(big).ShouldBeNull();
    }

    [Fact]
    public void Processo_negativo_ou_data_ruim_viram_zero_e_minimo()
    {
        var record = PlayniteGameRecord.TryParse("""{ "schemaVersion": 1, "name": "Jogo", "processId": -5, "startedAt": "ontem" }""");

        record.ShouldNotBeNull();
        record.ProcessId.ShouldBe(0);
        record.StartedAt.ShouldBe(DateTimeOffset.MinValue);
    }

    [Fact]
    public void Nome_perde_os_caracteres_de_controle_e_e_cortado()
    {
        PlayniteGameRecord.CleanName("  Jogo\tbom\r\nmesmo  ").ShouldBe("Jogobommesmo");

        string cut = PlayniteGameRecord.CleanName(new string('x', 200));

        cut.Length.ShouldBe(PlayniteGameRecord.MaxNameLength);
    }

    [Fact]
    public void Le_o_schema_2_com_o_caminho_da_capa_e_o_schema_1_sem_capa()
    {
        var v2 = PlayniteGameRecord.TryParse("""{ "schemaVersion": 2, "name": "Jogo", "coverPath": "  D:\\Capas\\jogo.png " }""");
        var v1 = PlayniteGameRecord.TryParse("""{ "schemaVersion": 1, "name": "Jogo", "coverPath": "D:\\x.png" }""");

        v2.ShouldNotBeNull();
        v2.CoverPath.ShouldBe("D:\\Capas\\jogo.png");
        v1.ShouldNotBeNull();
        v1.CoverPath.ShouldBe("D:\\x.png");
        PlayniteGameRecord.TryParse("""{ "schemaVersion": 2, "name": "Jogo" }""")!.CoverPath.ShouldBeEmpty();
    }

    [Fact]
    public void Caminho_de_capa_longo_demais_vira_sem_capa()
    {
        string path = "D:\\" + new string('a', PlayniteGameRecord.MaxPathLength);

        PlayniteGameRecord.CleanPath(path).ShouldBeEmpty();
        PlayniteGameRecord.CleanPath("D:\\a\tb\n.png").ShouldBe("D:\\ab.png");
    }
}
