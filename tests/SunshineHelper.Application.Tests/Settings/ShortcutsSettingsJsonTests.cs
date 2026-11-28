using Shouldly;
using SunshineHelper.Application.Settings;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Settings;

public class ShortcutsSettingsJsonTests
{
    [Fact]
    public void Arquivo_sem_shortcuts_carrega_a_lista_de_fabrica()
    {
        var settings = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw("""{ "schemaVersion": 1 }"""));

        settings.Shortcuts.IsFactory().ShouldBeTrue();
        settings.Shortcuts.Effective().Count.ShouldBe(4);
        SettingsValidator.Validate(settings).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Lista_de_fabrica_nao_grava_itens()
    {
        string json = SettingsSerializer.Serialize(AppSettings.CreateDefault());

        json.ShouldContain("\"shortcuts\"");
        json.ShouldNotContain("\"keysText\"");
        var loaded = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw(json));
        loaded.Shortcuts.IsFactory().ShouldBeTrue();
    }

    [Fact]
    public void Ida_e_volta_mantem_a_lista_do_usuario()
    {
        var original = AppSettings.CreateDefault() with
        {
            Shortcuts = new ShortcutsSettings
            {
                Items =
                [
                    new KeyShortcut { Id = "tasks", Name = "Tarefas", Keys = ["Ctrl", "Shift", "Esc"] },
                    new KeyShortcut { Id = "escape", Keys = ["Esc"] },
                ],
            },
        };

        var loaded = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw(SettingsSerializer.Serialize(original)));

        loaded.Shortcuts.IsFactory().ShouldBeFalse();
        loaded.Shortcuts.Effective().Count.ShouldBe(2);
        loaded.Shortcuts.Effective()[0].Name.ShouldBe("Tarefas");
        loaded.Shortcuts.Effective()[0].Keys.ShouldBe(["Ctrl", "Shift", "Esc"]);
        loaded.Shortcuts.Effective()[1].Name.ShouldBeNull();
    }

    [Fact]
    public void Lista_vazia_do_usuario_continua_vazia()
    {
        var original = AppSettings.CreateDefault() with { Shortcuts = new ShortcutsSettings { Items = [] } };

        var loaded = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw(SettingsSerializer.Serialize(original)));

        loaded.Shortcuts.IsFactory().ShouldBeFalse();
        loaded.Shortcuts.Effective().ShouldBeEmpty();
    }
}
