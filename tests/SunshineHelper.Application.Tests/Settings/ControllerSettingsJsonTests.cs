using Shouldly;
using SunshineHelper.Application.Settings;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Settings;

public class ControllerSettingsJsonTests
{
    private static ClientProfile Celular(ProfileControllerSettings? controller) => new()
    {
        Id = "celular",
        Name = "Celular",
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.FollowClient },
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.FollowClient },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.FollowClient },
        },
        Controller = controller,
    };

    [Fact]
    public void Combo_do_perfil_vai_e_volta_do_arquivo()
    {
        var original = AppSettings.CreateDefault() with
        {
            Profiles =
            [
                Celular(new ProfileControllerSettings
                {
                    CloseGameCombo = new ComboSettings { Buttons = [GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder, GamepadButtons.Y], HoldMs = 4000 },
                }),
            ],
        };

        string json = SettingsSerializer.Serialize(original);
        var loaded = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw(json));

        json.ShouldContain("closeGameCombo");
        var own = loaded.Profiles[0].Controller.ShouldNotBeNull();
        own.OverlayCombo.ShouldBeNull();
        own.CloseGameCombo.ShouldNotBeNull().ToMask().ShouldBe(GamepadButtons.LeftShoulder | GamepadButtons.RightShoulder | GamepadButtons.Y);
        own.CloseGameCombo.HoldMs.ShouldBe(4000);
    }

    [Fact]
    public void Perfil_sem_controller_no_arquivo_usa_os_globais()
    {
        var original = AppSettings.CreateDefault() with { Profiles = [Celular(null)] };

        var loaded = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw(SettingsSerializer.Serialize(original)));

        loaded.Profiles[0].Controller.ShouldBeNull();
        loaded.Controller.CloseGameCombo(loaded.Profiles[0]).ShouldBe(loaded.Controller.CloseGame.Combo);
    }

    [Fact]
    public void Arquivo_sem_controller_carrega_os_padroes()
    {
        var settings = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw("""{ "schemaVersion": 2 }"""));

        settings.Controller.CloseGame.Enabled.ShouldBeFalse();
        settings.Controller.CloseGame.Combo.ToMask().ShouldBe(GamepadButtons.Back | GamepadButtons.Y);
        SettingsValidator.Validate(settings).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Botoes_sao_gravados_pelo_nome()
    {
        string json = SettingsSerializer.Serialize(AppSettings.CreateDefault());

        json.ShouldContain("\"controller\"");
        json.ShouldContain("\"closeGame\"");
        json.ShouldContain("\"back\"");
        json.ShouldContain("\"leftThumb\"");
        json.ShouldNotContain("\"mask\"");
    }

    [Fact]
    public void Ida_e_volta_mantem_o_que_o_usuario_escolheu()
    {
        var original = AppSettings.CreateDefault() with
        {
            Controller = new ControllerSettings
            {
                CloseGame = new CloseGameSettings
                {
                    Enabled = true,
                    Combo = new ComboSettings { Buttons = [GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder, GamepadButtons.Y], HoldMs = 3000 },
                    PoliteTimeoutMs = 8000,
                    ForceWithoutConfirm = true,
                    ReturnToLauncher = false,
                    ProtectedNames = ["Discord"],
                },
            },
        };

        var loaded = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw(SettingsSerializer.Serialize(original)));

        var closeGame = loaded.Controller.CloseGame;
        closeGame.Enabled.ShouldBeTrue();
        closeGame.Combo.ToMask().ShouldBe(GamepadButtons.LeftShoulder | GamepadButtons.RightShoulder | GamepadButtons.Y);
        closeGame.Combo.HoldMs.ShouldBe(3000);
        closeGame.PoliteTimeoutMs.ShouldBe(8000);
        closeGame.ForceWithoutConfirm.ShouldBeTrue();
        closeGame.ReturnToLauncher.ShouldBeFalse();
        closeGame.ProtectedNames.Count.ShouldBe(1);
        closeGame.ProtectedNames[0].ShouldBe("Discord");
    }

    [Fact]
    public void Secao_parcial_completa_com_os_padroes()
    {
        var settings = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw(
            """{ "schemaVersion": 2, "controller": { "closeGame": { "enabled": true } } }"""));

        settings.Controller.CloseGame.Enabled.ShouldBeTrue();
        settings.Controller.CloseGame.Combo.HoldMs.ShouldBe(5000);
        settings.Controller.Overlay.Combo.HoldMs.ShouldBe(3000);
    }

    [Fact]
    public void Pausa_do_jogo_vem_desligada_e_fica_gravada()
    {
        var defaults = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw("""{ "schemaVersion": 2 }"""));
        defaults.Controller.Overlay.PauseGame.ShouldBeFalse();

        var on = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw(
            """{ "schemaVersion": 2, "controller": { "overlay": { "pauseGame": true } } }"""));
        on.Controller.Overlay.PauseGame.ShouldBeTrue();
        on.Controller.Overlay.TakeFocus.ShouldBeTrue();

        var back = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw(SettingsSerializer.Serialize(on)));
        back.Controller.Overlay.PauseGame.ShouldBeTrue();
    }

    [Fact]
    public void Excecoes_da_pausa_vem_vazias_e_fazem_ida_e_volta()
    {
        var defaults = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw("""{ "schemaVersion": 2 }"""));
        defaults.Controller.Overlay.PauseExceptions.ShouldBeEmpty();

        var on = AppSettings.CreateDefault() with
        {
            Controller = new ControllerSettings { Overlay = new OverlaySettings { PauseExceptions = ["MeuJogo", "Outro"] } },
        };
        string json = SettingsSerializer.Serialize(on);
        var back = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw(json));

        json.ShouldContain("\"schemaVersion\": 2");
        json.ShouldContain("pauseExceptions");
        back.Controller.Overlay.PauseExceptions.ShouldBe(["MeuJogo", "Outro"]);
    }

    [Fact]
    public void Combo_com_gatilhos_e_lido_e_valido()
    {
        var settings = SettingsSerializer.Deserialize(SettingsSerializer.ParseRaw(
            """{ "schemaVersion": 2, "controller": { "overlay": { "combo": { "buttons": ["leftTrigger", "rightTrigger", "back"], "holdMs": 3000 } } } }"""));

        settings.Controller.Overlay.Combo.ToMask().ShouldBe(GamepadButtons.LeftTrigger | GamepadButtons.RightTrigger | GamepadButtons.Back);
        SettingsValidator.Validate(settings).IsValid.ShouldBeTrue();
    }
}
