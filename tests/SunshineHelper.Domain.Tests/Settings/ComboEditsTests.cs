using Shouldly;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Domain.Tests.Settings;

public class ComboEditsTests
{
    private const string CloseGame = ControllerSettings.CloseGameComboId;
    private const string Overlay = ControllerSettings.OverlayComboId;

    private static readonly ComboSettings _shouldersY = new()
    {
        Buttons = [GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder, GamepadButtons.Y],
        HoldMs = 4000,
    };

    private static ClientProfile Profile(string id, ProfileControllerSettings? controller = null) => new()
    {
        Id = id,
        Name = id,
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.FollowClient },
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.FollowClient },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.FollowClient },
        },
        Controller = controller,
    };

    private static AppSettings Settings(params ClientProfile[] profiles) => AppSettings.CreateDefault() with { Profiles = profiles };

    [Fact]
    public void Gravar_para_o_perfil_muda_so_o_perfil()
    {
        var settings = Settings(Profile("celular"), Profile("tv"));

        var changed = ComboEdits.WithCombo(settings, CloseGame, _shouldersY, "celular");

        changed.Profiles[0].Controller!.CloseGameCombo.ShouldBe(_shouldersY);
        changed.Profiles[0].Controller!.OverlayCombo.ShouldBeNull();
        changed.Profiles[1].Controller.ShouldBeNull();
        changed.Controller.CloseGame.Combo.ShouldBe(settings.Controller.CloseGame.Combo);
        ComboEdits.HasOwn(changed, CloseGame, "celular").ShouldBeTrue();
        ComboEdits.InEffect(changed, CloseGame, "celular").ShouldBe(_shouldersY);
        ComboEdits.InEffect(changed, CloseGame, "tv").ShouldBe(settings.Controller.CloseGame.Combo);
    }

    [Fact]
    public void Gravar_o_overlay_do_perfil_mantem_o_fechar_do_perfil()
    {
        var settings = Settings(Profile("celular", new ProfileControllerSettings { CloseGameCombo = _shouldersY }));
        var triggers = new ComboSettings { Buttons = [GamepadButtons.LeftTrigger, GamepadButtons.RightTrigger], HoldMs = 3000 };

        var changed = ComboEdits.WithCombo(settings, Overlay, triggers, "celular");

        changed.Profiles[0].Controller!.CloseGameCombo.ShouldBe(_shouldersY);
        changed.Profiles[0].Controller!.OverlayCombo.ShouldBe(triggers);
    }

    [Fact]
    public void Gravar_sem_perfil_ou_com_perfil_que_nao_existe_muda_o_global()
    {
        var settings = Settings(Profile("celular"));

        var global = ComboEdits.WithCombo(settings, Overlay, _shouldersY, null);
        var missing = ComboEdits.WithCombo(settings, CloseGame, _shouldersY, "apagado");

        global.Controller.Overlay.Combo.ShouldBe(_shouldersY);
        missing.Controller.CloseGame.Combo.ShouldBe(_shouldersY);
        missing.Profiles[0].Controller.ShouldBeNull();
    }

    [Fact]
    public void Usar_o_global_apaga_o_combo_do_perfil()
    {
        var settings = Settings(Profile("celular", new ProfileControllerSettings { CloseGameCombo = _shouldersY, OverlayCombo = _shouldersY with { HoldMs = 3000 } }));

        var once = ComboEdits.UseGlobal(settings, CloseGame, "celular");
        var twice = ComboEdits.UseGlobal(once, Overlay, "celular");

        once.Profiles[0].Controller!.CloseGameCombo.ShouldBeNull();
        once.Profiles[0].Controller!.OverlayCombo.ShouldNotBeNull();
        twice.Profiles[0].Controller.ShouldBeNull();
    }

    [Fact]
    public void Usar_o_global_sem_combo_proprio_nao_muda_nada()
    {
        var settings = Settings(Profile("celular"));

        ComboEdits.UseGlobal(settings, CloseGame, "celular").ShouldBeSameAs(settings);
        ComboEdits.UseGlobal(settings, CloseGame, "apagado").ShouldBeSameAs(settings);
    }

    [Fact]
    public void Voltar_ao_padrao_poe_o_combo_de_fabrica_no_global()
    {
        var settings = ComboEdits.WithCombo(Settings(), CloseGame, _shouldersY, null);
        settings = ComboEdits.WithCombo(settings, Overlay, _shouldersY with { HoldMs = 3000 }, null);

        var closeGame = ComboEdits.ResetGlobal(settings, CloseGame);
        var overlay = ComboEdits.ResetGlobal(settings, Overlay);

        closeGame.Controller.CloseGame.Combo.ToMask().ShouldBe(new CloseGameSettings().Combo.ToMask());
        closeGame.Controller.CloseGame.Combo.HoldMs.ShouldBe(new CloseGameSettings().Combo.HoldMs);
        overlay.Controller.Overlay.Combo.ToMask().ShouldBe(new OverlaySettings().Combo.ToMask());
        overlay.Controller.Overlay.Combo.HoldMs.ShouldBe(new OverlaySettings().Combo.HoldMs);
    }

    [Fact]
    public void Tempo_muda_onde_o_combo_em_vigor_mora()
    {
        var settings = Settings(Profile("celular", new ProfileControllerSettings { CloseGameCombo = _shouldersY }), Profile("tv"));

        var profile = ComboEdits.ChangeHold(settings, CloseGame, "celular", ComboEdits.HoldStepMs);
        var global = ComboEdits.ChangeHold(settings, CloseGame, "tv", -ComboEdits.HoldStepMs);

        profile.Profiles[0].Controller!.CloseGameCombo!.HoldMs.ShouldBe(4500);
        profile.Controller.CloseGame.Combo.HoldMs.ShouldBe(5000);
        global.Controller.CloseGame.Combo.HoldMs.ShouldBe(4500);
        global.Profiles[1].Controller.ShouldBeNull();
    }

    [Fact]
    public void Tempo_fica_dentro_dos_limites()
    {
        var settings = Settings();

        ComboEdits.ChangeHold(settings, Overlay, null, -100_000).Controller.Overlay.Combo.HoldMs.ShouldBe(ComboSettings.MinHoldMs);
        ComboEdits.ChangeHold(settings, Overlay, null, 100_000).Controller.Overlay.Combo.HoldMs.ShouldBe(ComboSettings.MaxHoldMs);
    }

    [Fact]
    public void Outro_combo_em_vigor_e_o_do_outro_tipo()
    {
        var settings = Settings(Profile("celular", new ProfileControllerSettings { OverlayCombo = _shouldersY }));

        ComboEdits.OtherInEffect(settings, CloseGame, "celular").ShouldBe(_shouldersY);
        ComboEdits.OtherInEffect(settings, Overlay, "celular").ShouldBe(settings.Controller.CloseGame.Combo);
    }

    [Fact]
    public void Combo_desconhecido_e_recusado()
    {
        var settings = Settings();

        Should.Throw<ArgumentOutOfRangeException>(() => ComboEdits.InEffect(settings, "outro", null));
        Should.Throw<ArgumentOutOfRangeException>(() => ComboEdits.WithCombo(settings, "outro", _shouldersY, null));
        Should.Throw<ArgumentOutOfRangeException>(() => ComboEdits.UseGlobal(settings, "outro", "celular"));
        Should.Throw<ArgumentOutOfRangeException>(() => ComboEdits.OtherInEffect(settings, "outro", null));
    }

    [Fact]
    public void Achar_o_perfil()
    {
        var settings = Settings(Profile("celular"));

        ComboEdits.Find(settings, "celular").ShouldNotBeNull();
        ComboEdits.Find(settings, "CELULAR").ShouldBeNull();
        ComboEdits.Find(settings, null).ShouldBeNull();
    }
}
