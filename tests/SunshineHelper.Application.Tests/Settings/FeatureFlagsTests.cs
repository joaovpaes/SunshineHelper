using Shouldly;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Settings;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Settings;

public class FeatureFlagsTests
{
    [Fact]
    public void Arquivo_sem_features_nao_liga_chave_desconhecida()
    {
        var settings = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw("""{ "schemaVersion": 3 }"""));

        settings.Features.IsEnabled("qualquer").ShouldBeFalse();
        SettingsValidator.Validate(settings).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Chave_desconhecida_ou_ausente_conta_como_desligada()
    {
        var features = new FeatureSettings().With("a", true);

        features.IsEnabled("a").ShouldBeTrue();
        features.IsEnabled("b").ShouldBeFalse();
    }

    [Fact]
    public void Chave_ausente_vale_o_padrao_do_catalogo_e_o_valor_do_arquivo_manda()
    {
        var empty = new FeatureSettings();

        foreach (var feature in FeatureCatalog.All)
        {
            empty.IsEnabled(feature.Key).ShouldBe(feature.OnByDefault);
            empty.With(feature.Key, false).IsEnabled(feature.Key).ShouldBeFalse();
        }

        // PV0 (decision of the author, 2026-12-21): every switch proven on a device comes on; "Mark problem", a tool for tests,
        // stays off, and so does what no device proved yet (CE1 to CE5).
        FeatureCatalog.All.Where(f => !f.OnByDefault).Select(f => f.Key).ShouldBe(
            [FeatureCatalog.MarkProblemKey, FeatureCatalog.EndStuckGameKey, FeatureCatalog.CurtainExitKey, FeatureCatalog.EndLeftoversKey, FeatureCatalog.EndOpenedBeforeKey, FeatureCatalog.DesktopModeKey], ignoreOrder: true);
    }

    [Fact]
    public void Ida_e_volta_mantem_as_chaves_inclusive_as_que_esta_versao_nao_conhece()
    {
        var original = AppSettings.CreateDefault() with
        {
            Features = new FeatureSettings().With("conhecida", true).With("de-versao-futura", false),
        };

        var loaded = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw(SettingsSerializer.Serialize(original)));

        loaded.Features.IsEnabled("conhecida").ShouldBeTrue();
        loaded.Features.Flags.ShouldContainKeyAndValue("de-versao-futura", false);
    }

    [Fact]
    public void With_nao_altera_o_original_e_preserva_as_outras_chaves()
    {
        var before = new FeatureSettings().With("a", true);

        var after = before.With("b", true).With("a", false);

        before.IsEnabled("a").ShouldBeTrue();
        after.IsEnabled("a").ShouldBeFalse();
        after.IsEnabled("b").ShouldBeTrue();
    }

    [Fact]
    public void Ligar_e_desligar_vale_na_hora_sem_reiniciar()
    {
        var holder = new CurrentSettingsHolder(AppSettings.CreateDefault());
        var flags = new FeatureFlags(holder);
        flags.IsEnabled("x").ShouldBeFalse();

        holder.Publish(holder.Current with { Features = holder.Current.Features.With("x", true) });
        flags.IsEnabled("x").ShouldBeTrue();

        holder.Publish(holder.Current with { Features = holder.Current.Features.With("x", false) });
        flags.IsEnabled("x").ShouldBeFalse();
    }

    [Fact]
    public void Toda_chave_do_catalogo_e_unica_e_tem_linha_no_registro()
    {
        FeatureCatalog.All.Select(f => f.Key).Distinct().Count().ShouldBe(FeatureCatalog.All.Count);

        string registry = File.ReadAllText(Path.Combine(FindRepoRoot(), "docs", "interruptores.md"));
        foreach (var feature in FeatureCatalog.All)
        {
            registry.ShouldContain($"`{feature.Key}`");
        }
    }

    [Fact]
    public void Tela_Geral_separa_preferencias_teste_e_debug()
    {
        // PV0b (decision of the author, 2026-12-21): permanent preferences, the tools for tests, and the launch switches
        // still waiting for a device; a proven launch switch leaves the screen until PV13 removes it.
        FeatureCatalog.InGroup(FeatureGroup.Preference).Select(f => f.Key).ShouldBe(
        [
            FeatureCatalog.MutePlayniteDuringGameKey,
            FeatureCatalog.HideTaskbarKey,
            FeatureCatalog.SessionBackdropKey,
            FeatureCatalog.HideCursorKey,
        ], ignoreOrder: true);
        FeatureCatalog.InGroup(FeatureGroup.Stores).Select(f => f.Key).ShouldBe([FeatureCatalog.SilentLaunchersKey]);
        FeatureCatalog.InGroup(FeatureGroup.Debug).Select(f => f.Key).ShouldBe(
            [FeatureCatalog.MarkProblemKey, FeatureCatalog.EventIdsKey], ignoreOrder: true);
        FeatureCatalog.InGroup(FeatureGroup.Testing).Select(f => f.Key).ShouldBe(
            [FeatureCatalog.EndStuckGameKey, FeatureCatalog.CurtainExitKey, FeatureCatalog.EndLeftoversKey, FeatureCatalog.EndOpenedBeforeKey, FeatureCatalog.DesktopModeKey]);
    }

    [Fact]
    public void Chave_em_teste_vem_desligada_e_chave_provada_vem_ligada()
    {
        FeatureCatalog.InGroup(FeatureGroup.Testing).ShouldAllBe(f => !f.OnByDefault);
        FeatureCatalog.InGroup(FeatureGroup.Proven).ShouldAllBe(f => f.OnByDefault);
        FeatureCatalog.InGroup(FeatureGroup.Preference).ShouldAllBe(f => f.OnByDefault);
    }

    [Fact]
    public void Preferencia_e_debug_sao_permanentes_no_registro_e_o_resto_e_de_lancamento()
    {
        string[] lines = File.ReadAllLines(Path.Combine(FindRepoRoot(), "docs", "interruptores.md"));
        foreach (var feature in FeatureCatalog.All)
        {
            string line = lines.Single(l => l.StartsWith($"| `{feature.Key}` |", StringComparison.Ordinal));
            string type = line.Split('|')[2].Trim();
            bool permanent = feature.Group is FeatureGroup.Preference or FeatureGroup.Stores or FeatureGroup.Debug;
            type.ShouldBe(permanent ? "permanente" : "lançamento", feature.Key);
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "docs")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("repo root");
    }
}
