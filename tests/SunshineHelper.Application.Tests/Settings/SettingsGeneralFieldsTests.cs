using Shouldly;
using SunshineHelper.Application.Settings;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Settings;

public class SettingsGeneralFieldsTests
{
    [Fact]
    public void Idioma_e_caminho_do_log_sobrevivem_a_gravar_e_ler()
    {
        var settings = AppSettings.CreateDefault() with
        {
            Language = "en",
            SunshineLogPath = @"C:\Sunshine\sunshine.log",
        };

        var roundTripped = SettingsSerializer.Deserialize(SettingsMigrator.Default.Migrate(
            SettingsSerializer.ParseRaw(SettingsSerializer.Serialize(settings))).Document);

        roundTripped.Language.ShouldBe("en");
        roundTripped.SunshineLogPath.ShouldBe(@"C:\Sunshine\sunshine.log");
    }

    [Fact]
    public void Tema_sobrevive_a_gravar_e_ler_e_arquivo_antigo_segue_o_windows()
    {
        var chosen = AppSettings.CreateDefault() with { Theme = "light" };
        var roundTripped = SettingsSerializer.Deserialize(SettingsMigrator.Default.Migrate(
            SettingsSerializer.ParseRaw(SettingsSerializer.Serialize(chosen))).Document);
        roundTripped.Theme.ShouldBe("light");

        var old = SettingsSerializer.Deserialize(SettingsMigrator.Default.Migrate(
            SettingsSerializer.ParseRaw(SettingsSerializer.Serialize(AppSettings.CreateDefault()))).Document);
        old.Theme.ShouldBeNull();
    }

    [Fact]
    public void Arquivo_antigo_sem_idioma_continua_valido_e_segue_o_windows()
    {
        var json = SettingsSerializer.Serialize(AppSettings.CreateDefault());

        var loaded = SettingsSerializer.Deserialize(SettingsMigrator.Default.Migrate(
            SettingsSerializer.ParseRaw(json)).Document);

        loaded.Language.ShouldBeNull();
        SettingsValidator.Validate(loaded).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Escolha_dos_launchers_silenciosos_sobrevive_a_gravar_e_ler_e_arquivo_antigo_usa_o_padrao()
    {
        var chosen = AppSettings.CreateDefault() with
        {
            Launcher = new LauncherSettings { SilentOpen = new Dictionary<string, bool> { ["steam"] = false, ["ea"] = true } },
        };
        var roundTripped = SettingsSerializer.Deserialize(SettingsMigrator.Default.Migrate(
            SettingsSerializer.ParseRaw(SettingsSerializer.Serialize(chosen))).Document);
        roundTripped.Launcher.SilentOpen.ShouldBe(chosen.Launcher.SilentOpen, ignoreOrder: true);

        var old = SettingsSerializer.Deserialize(SettingsMigrator.Default.Migrate(
            SettingsSerializer.ParseRaw("""{ "schemaVersion": 2, "launcher": { "processNames": [] } }""")).Document);
        old.Launcher.SilentOpen.ShouldBeEmpty();
        SettingsValidator.Validate(old).IsValid.ShouldBeTrue();
    }
}
