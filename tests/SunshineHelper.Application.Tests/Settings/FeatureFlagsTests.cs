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

        // 0.1.0 candidate (decision of 2026-12-09): later ones added by decision of the author (the last two on 2026-12-20,
        // D-OVERLAY-PRIMEIRA-ABERTURA); "Mark problem" off.
        FeatureCatalog.All.Count(f => f.OnByDefault).ShouldBe(12);
        empty.IsEnabled(FeatureCatalog.MarkProblemKey).ShouldBeFalse();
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
