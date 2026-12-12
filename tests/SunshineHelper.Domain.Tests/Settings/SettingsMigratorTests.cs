using System.Text.Json.Nodes;
using Shouldly;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Domain.Tests.Settings;

public class SettingsMigratorTests
{
    [Fact]
    public void Migrate_documento_ja_na_versao_atual_nao_muda_nada()
    {
        var document = new JsonObject { ["schemaVersion"] = SettingsSchema.CurrentVersion };

        var result = SettingsMigrator.Default.Migrate(document);

        result.Migrated.ShouldBeFalse();
        result.Document["schemaVersion"]!.GetValue<int>().ShouldBe(SettingsSchema.CurrentVersion);
    }

    [Fact]
    public void Migrate_documento_sem_schemaVersion_e_tratado_como_versao_0_e_migrado()
    {
        var document = new JsonObject
        {
            ["profiles"] = new JsonArray(),
        };

        var result = SettingsMigrator.Default.Migrate(document);

        result.Migrated.ShouldBeTrue();
        result.Document["schemaVersion"]!.GetValue<int>().ShouldBe(SettingsSchema.CurrentVersion);
    }

    [Fact]
    public void Migrate_adiciona_timing_padrao_quando_ausente()
    {
        var document = new JsonObject();

        var result = SettingsMigrator.Default.Migrate(document);

        var timing = result.Document["timing"].ShouldBeOfType<JsonObject>();
        timing["applyTargetMs"]!.GetValue<int>().ShouldBe(new TimingSettings().ApplyTargetMs);
        timing["barrierDefaultMs"]!.GetValue<int>().ShouldBe(new TimingSettings().BarrierDefaultMs);
        timing["barrierCeilingMs"]!.GetValue<int>().ShouldBe(new TimingSettings().BarrierCeilingMs);
    }

    [Fact]
    public void Migrate_preserva_timing_ja_presente()
    {
        var document = new JsonObject
        {
            ["timing"] = new JsonObject { ["applyTargetMs"] = 5_000 },
        };

        var result = SettingsMigrator.Default.Migrate(document);

        var timing = result.Document["timing"].ShouldBeOfType<JsonObject>();
        timing["applyTargetMs"]!.GetValue<int>().ShouldBe(5_000);
    }

    [Fact]
    public void Migrate_adiciona_lista_de_perfis_vazia_quando_ausente()
    {
        var document = new JsonObject();

        var result = SettingsMigrator.Default.Migrate(document);

        result.Document["profiles"].ShouldBeOfType<JsonArray>();
    }

    [Fact]
    public void Migrate_sem_caminho_de_migracao_lanca_SettingsFormatException()
    {
        var migrator = new SettingsMigrator([]);
        var document = new JsonObject { ["schemaVersion"] = 0 };

        Should.Throw<SettingsFormatException>(() => migrator.Migrate(document));
    }

    [Fact]
    public void Migrate_nao_modifica_o_documento_original()
    {
        var original = new JsonObject();

        SettingsMigrator.Default.Migrate(original);

        original.ContainsKey("schemaVersion").ShouldBeFalse();
    }

    [Fact]
    public void Migrate_da_versao_1_acrescenta_excecoes_da_pausa_vazias_e_preserva_o_resto()
    {
        var document = JsonNode.Parse(
            """{ "schemaVersion": 1, "controller": { "overlay": { "pauseGame": true, "takeFocus": false } } }""")!.AsObject();

        var result = SettingsMigrator.Default.Migrate(document);

        result.Migrated.ShouldBeTrue();
        result.Document["schemaVersion"]!.GetValue<int>().ShouldBe(SettingsSchema.CurrentVersion);
        var overlay = result.Document["controller"]!["overlay"]!.AsObject();
        overlay["pauseExceptions"].ShouldBeOfType<JsonArray>().Count.ShouldBe(0);
        overlay["pauseGame"]!.GetValue<bool>().ShouldBeTrue();
        overlay["takeFocus"]!.GetValue<bool>().ShouldBeFalse();
    }

    [Fact]
    public void Migrate_da_versao_1_nao_apaga_excecoes_ja_escritas_e_aceita_documento_sem_controle()
    {
        var withList = JsonNode.Parse(
            """{ "schemaVersion": 1, "controller": { "overlay": { "pauseExceptions": ["Game"] } } }""")!.AsObject();
        var bare = JsonNode.Parse("""{ "schemaVersion": 1 }""")!.AsObject();

        var kept = SettingsMigrator.Default.Migrate(withList);
        var untouched = SettingsMigrator.Default.Migrate(bare);

        kept.Document["controller"]!["overlay"]!["pauseExceptions"]!.AsArray()[0]!.GetValue<string>().ShouldBe("Game");
        untouched.Document["schemaVersion"]!.GetValue<int>().ShouldBe(SettingsSchema.CurrentVersion);
        untouched.Document["controller"].ShouldBeNull();
    }

    [Fact]
    public void Migrate_da_versao_2_da_a_cada_perfil_o_cartao_padrao_da_cortina()
    {
        var document = JsonNode.Parse(
            """{ "schemaVersion": 2, "profiles": [ { "id": "tv", "name": "TV" }, { "id": "tab", "name": "Tablet" } ] }""")!.AsObject();

        var result = SettingsMigrator.Default.Migrate(document);

        result.Migrated.ShouldBeTrue();
        result.Document["schemaVersion"]!.GetValue<int>().ShouldBe(3);
        foreach (var profile in result.Document["profiles"]!.AsArray())
        {
            var curtain = profile!["curtain"].ShouldBeOfType<JsonObject>();
            curtain["show"]!.GetValue<bool>().ShouldBeTrue();
            curtain["kind"]!.GetValue<string>().ShouldBe("icon");
            curtain["iconId"]!.GetValue<string>().ShouldBe("tv");
            curtain["colorHex"]!.GetValue<string>().ShouldBe("#107C10");
        }

        result.Document["profiles"]![1]!["name"]!.GetValue<string>().ShouldBe("Tablet");
    }

    [Fact]
    public void Migrate_da_versao_2_nao_troca_um_cartao_ja_escrito_nem_exige_perfis()
    {
        var written = JsonNode.Parse(
            """{ "schemaVersion": 2, "profiles": [ { "id": "tv", "curtain": { "iconId": "phone" } } ] }""")!.AsObject();
        var bare = JsonNode.Parse("""{ "schemaVersion": 2 }""")!.AsObject();

        var kept = SettingsMigrator.Default.Migrate(written);
        var untouched = SettingsMigrator.Default.Migrate(bare);

        kept.Document["profiles"]![0]!["curtain"]!["iconId"]!.GetValue<string>().ShouldBe("phone");
        untouched.Document["schemaVersion"]!.GetValue<int>().ShouldBe(3);
    }
}
