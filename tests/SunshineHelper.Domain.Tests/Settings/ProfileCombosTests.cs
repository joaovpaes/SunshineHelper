using Shouldly;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Domain.Tests.Settings;

/// <summary>Combos per profile (docs/adr/0020-combos-por-perfil-e-gravacao-pelo-overlay.md).</summary>
public class ProfileCombosTests
{
    private static readonly ComboSettings _shouldersY = Combo(5000, GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder, GamepadButtons.Y);

    private static ComboSettings Combo(int holdMs, params GamepadButtons[] buttons) => new() { Buttons = buttons, HoldMs = holdMs };

    private static ClientProfile Profile(string id = "celular", ProfileControllerSettings? controller = null) => new()
    {
        Id = id,
        Name = "Celular",
        Match = new ClientMatchRule { ClientNames = ["Celular"] },
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.FollowClient },
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.FollowClient },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.FollowClient },
        },
        Controller = controller,
    };

    private static ControllerSettings BothOn() => new() { CloseGame = new CloseGameSettings { Enabled = true } };

    private static AppSettings Settings(ControllerSettings controller, params ClientProfile[] profiles) =>
        AppSettings.CreateDefault() with { Controller = controller, Profiles = profiles };

    [Fact]
    public void Sem_perfil_valem_os_combos_globais()
    {
        var controller = BothOn();

        controller.ActiveCombos(null).ShouldBe(controller.ActiveCombos());
    }

    [Fact]
    public void Perfil_sem_combo_proprio_usa_os_globais()
    {
        var controller = BothOn();

        controller.ActiveCombos(Profile()).ShouldBe(controller.ActiveCombos());
        controller.ActiveCombos(Profile(controller: new ProfileControllerSettings())).ShouldBe(controller.ActiveCombos());
    }

    [Fact]
    public void Combo_do_perfil_troca_so_aquele_combo()
    {
        var controller = BothOn();
        var profile = Profile(controller: new ProfileControllerSettings { CloseGameCombo = _shouldersY });

        var combos = controller.ActiveCombos(profile);

        combos.Count.ShouldBe(2);
        combos[0].Id.ShouldBe(ControllerSettings.CloseGameComboId);
        combos[0].Buttons.ShouldBe(GamepadButtons.LeftShoulder | GamepadButtons.RightShoulder | GamepadButtons.Y);
        combos[1].Id.ShouldBe(ControllerSettings.OverlayComboId);
        combos[1].Buttons.ShouldBe(GamepadButtons.LeftThumb | GamepadButtons.RightThumb);
    }

    [Fact]
    public void Combo_desligado_no_global_continua_desligado_no_perfil()
    {
        var controller = new ControllerSettings();
        var profile = Profile(controller: new ProfileControllerSettings { CloseGameCombo = _shouldersY });

        var combos = controller.ActiveCombos(profile);

        combos.Count.ShouldBe(1);
        combos[0].Id.ShouldBe(ControllerSettings.OverlayComboId);
    }

    [Fact]
    public void Diz_de_onde_vem_cada_combo()
    {
        var profile = Profile(controller: new ProfileControllerSettings { OverlayCombo = Combo(3000, GamepadButtons.LeftTrigger, GamepadButtons.RightTrigger) });

        ControllerSettings.IsFromProfile(profile, ControllerSettings.OverlayComboId).ShouldBeTrue();
        ControllerSettings.IsFromProfile(profile, ControllerSettings.CloseGameComboId).ShouldBeFalse();
        ControllerSettings.IsFromProfile(null, ControllerSettings.OverlayComboId).ShouldBeFalse();
        ControllerSettings.IsFromProfile(profile, "outro").ShouldBeFalse();
    }

    [Fact]
    public void Perfil_com_combo_valido_passa_na_validacao()
    {
        var settings = Settings(BothOn(), Profile(controller: new ProfileControllerSettings { CloseGameCombo = _shouldersY }));

        SettingsValidator.Validate(settings).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Combo_do_perfil_segue_as_regras_de_sempre()
    {
        var oneButton = Combo(5000, GamepadButtons.Y);
        var settings = Settings(BothOn(), Profile(controller: new ProfileControllerSettings { CloseGameCombo = oneButton }));

        var result = SettingsValidator.Validate(settings);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(error => error.Contains("Perfil 'celular': controller.closeGameCombo", StringComparison.Ordinal));
    }

    [Fact]
    public void Tempo_do_combo_do_perfil_tem_os_mesmos_limites()
    {
        var tooShort = Combo(100, GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder);
        var settings = Settings(BothOn(), Profile(controller: new ProfileControllerSettings { OverlayCombo = tooShort }));

        SettingsValidator.Validate(settings).Errors.ShouldContain(error => error.Contains("controller.overlayCombo.holdMs", StringComparison.Ordinal));
    }

    [Fact]
    public void Combo_do_perfil_igual_ao_outro_combo_em_vigor_e_recusado()
    {
        // The profile's close-game combo equals the global overlay combo (L3 + R3).
        var clash = Combo(5000, GamepadButtons.LeftThumb, GamepadButtons.RightThumb);
        var settings = Settings(BothOn(), Profile(controller: new ProfileControllerSettings { CloseGameCombo = clash }));

        SettingsValidator.Validate(settings).Errors.ShouldContain("No perfil 'celular', o combo de fechar o jogo e o do overlay não podem ter os mesmos botões.");
    }

    [Fact]
    public void Global_novo_igual_ao_combo_de_um_perfil_e_recusado_com_o_nome_do_perfil()
    {
        // The profile keeps L1 + R1 + Y to open the overlay; the global close-game combo is changed to the same.
        var controller = BothOn() with { CloseGame = new CloseGameSettings { Enabled = true, Combo = _shouldersY } };
        var settings = Settings(controller, Profile(controller: new ProfileControllerSettings { OverlayCombo = _shouldersY with { HoldMs = 3000 } }));

        SettingsValidator.Validate(settings).Errors.ShouldContain(error => error.StartsWith("No perfil 'celular'", StringComparison.Ordinal));
    }

    [Fact]
    public void Perfil_sem_combo_proprio_nao_repete_o_erro_do_global()
    {
        var same = Combo(3000, GamepadButtons.LeftThumb, GamepadButtons.RightThumb);
        var controller = BothOn() with { CloseGame = new CloseGameSettings { Enabled = true, Combo = same } };
        var settings = Settings(controller, Profile(controller: new ProfileControllerSettings()));

        var errors = SettingsValidator.Validate(settings).Errors;

        errors.ShouldContain("O combo de fechar o jogo e o do overlay não podem ter os mesmos botões.");
        errors.ShouldNotContain(error => error.StartsWith("No perfil", StringComparison.Ordinal));
    }
}
