using Shouldly;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Domain.Tests.Settings;

public class ShortcutsSettingsTests
{
    private static AppSettings With(params KeyShortcut[] items) =>
        AppSettings.CreateDefault() with { Shortcuts = new ShortcutsSettings { Items = items } };

    private static KeyShortcut Item(string id, params string[] keys) => new() { Id = id, Keys = keys };

    [Fact]
    public void Padrao_e_valido_e_usa_a_lista_de_fabrica()
    {
        var defaults = AppSettings.CreateDefault();

        SettingsValidator.Validate(defaults).IsValid.ShouldBeTrue();
        defaults.Shortcuts.IsFactory().ShouldBeTrue();
        defaults.Shortcuts.Effective().Select(s => s.Id).ShouldBe(["closeWindow", "switchWindow", "desktop", "escape"]);
        defaults.Shortcuts.Effective().Select(s => s.KeysText()).ShouldBe(["Alt + F4", "Alt + Tab", "Win + D", "Esc"]);
    }

    [Fact]
    public void Lista_de_fabrica_passa_na_validacao_de_cada_atalho()
    {
        foreach (var shortcut in ShortcutsSettings.FactoryDefaults)
        {
            SettingsValidator.ValidateShortcut(shortcut, "x").ShouldBeEmpty();
        }
    }

    [Fact]
    public void Lista_vazia_do_usuario_e_mantida()
    {
        var settings = With();

        SettingsValidator.Validate(settings).IsValid.ShouldBeTrue();
        settings.Shortcuts.IsFactory().ShouldBeFalse();
        settings.Shortcuts.Effective().ShouldBeEmpty();
    }

    [Fact]
    public void Lista_propria_substitui_a_de_fabrica()
    {
        var settings = With(Item("mine", "Ctrl", "Shift", "Esc"));

        SettingsValidator.Validate(settings).IsValid.ShouldBeTrue();
        settings.Shortcuts.Effective().Count.ShouldBe(1);
    }

    [Fact]
    public void Nome_proprio_valido_passa()
    {
        var shortcut = new KeyShortcut { Id = "a", Name = "Gerenciador de tarefas", Keys = ["Ctrl", "Shift", "Esc"] };

        SettingsValidator.ValidateShortcut(shortcut, "x").ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nome_em_branco_e_recusado(string name)
    {
        var shortcut = new KeyShortcut { Id = "a", Name = name, Keys = ["Esc"] };

        SettingsValidator.ValidateShortcut(shortcut, "x").ShouldNotBeEmpty();
    }

    [Fact]
    public void Nome_comprido_demais_e_recusado()
    {
        var shortcut = new KeyShortcut { Id = "a", Name = new string('n', 41), Keys = ["Esc"] };

        SettingsValidator.ValidateShortcut(shortcut, "x").ShouldNotBeEmpty();
    }

    [Fact]
    public void Id_em_branco_e_recusado()
    {
        SettingsValidator.ValidateShortcut(Item(" ", "Esc"), "x").ShouldNotBeEmpty();
    }

    [Fact]
    public void Id_repetido_e_recusado()
    {
        var result = SettingsValidator.Validate(With(Item("a", "Esc"), Item("a", "Tab")));

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Mais_de_30_atalhos_e_recusado()
    {
        var items = Enumerable.Range(0, ShortcutsSettings.MaxItems + 1)
            .Select(i => Item(string.Concat("s", i.ToString(System.Globalization.CultureInfo.InvariantCulture)), "Esc"))
            .ToArray();

        SettingsValidator.Validate(With(items)).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Tecla_desconhecida_e_recusada()
    {
        SettingsValidator.ValidateShortcut(Item("a", "Alt", "Banana"), "x").ShouldNotBeEmpty();
    }

    [Fact]
    public void Sem_teclas_e_recusado()
    {
        SettingsValidator.ValidateShortcut(Item("a"), "x").ShouldNotBeEmpty();
    }

    [Fact]
    public void Mais_de_4_teclas_e_recusado()
    {
        SettingsValidator.ValidateShortcut(Item("a", "Ctrl", "Alt", "Shift", "Win", "D"), "x").ShouldNotBeEmpty();
    }

    [Fact]
    public void Tecla_repetida_e_recusada()
    {
        SettingsValidator.ValidateShortcut(Item("a", "Alt", "alt", "Tab"), "x").ShouldNotBeEmpty();
    }

    [Fact]
    public void So_modificadoras_e_recusado()
    {
        SettingsValidator.ValidateShortcut(Item("a", "Ctrl", "Alt"), "x").ShouldNotBeEmpty();
    }

    [Fact]
    public void Duas_teclas_principais_e_recusado()
    {
        SettingsValidator.ValidateShortcut(Item("a", "A", "B"), "x").ShouldNotBeEmpty();
    }

    [Fact]
    public void Atalho_nulo_e_recusado()
    {
        SettingsValidator.ValidateShortcut(null!, "x").ShouldNotBeEmpty();
    }

    [Fact]
    public void Erro_cita_o_campo()
    {
        SettingsValidator.ValidateShortcut(Item("a", "Banana"), "shortcuts.items[2]").ShouldAllBe(e => e.Contains("shortcuts.items[2]", StringComparison.Ordinal));
    }
}
