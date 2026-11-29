using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

/// <summary>The overlay's Controle screen (docs/adr/0020-combos-por-perfil-e-gravacao-pelo-overlay.md).</summary>
public class ControlModelTests
{
    private const string CloseGame = ControllerSettings.CloseGameComboId;
    private const string Overlay = ControllerSettings.OverlayComboId;
    private const GamepadButtons ShouldersY = GamepadButtons.LeftShoulder | GamepadButtons.RightShoulder | GamepadButtons.Y;

    private readonly ManualTimeProvider _time = new();

    private static ClientProfile Profile(string id, ProfileControllerSettings? controller = null) => new()
    {
        Id = id,
        Name = "Perfil " + id,
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.FollowClient },
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.FollowClient },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.FollowClient },
        },
        Controller = controller,
    };

    private static AppSettings Settings(params ClientProfile[] profiles) => AppSettings.CreateDefault() with
    {
        Controller = new ControllerSettings { CloseGame = new CloseGameSettings { Enabled = true } },
        Profiles = profiles,
    };

    private static ComboSettings Own(int holdMs, params GamepadButtons[] buttons) => new() { Buttons = buttons, HoldMs = holdMs };

    private ControlModel Create(AppSettings settings, string? profileId = null) => new(settings, profileId, _time);

    private static void GoTo(ControlModel model, ControlRowKind kind, string? comboId)
    {
        var wanted = new ControlRow(kind, comboId);
        for (int i = 0; i < 20 && model.SelectedRow != wanted; i++)
        {
            model.Handle(NavInput.Down);
        }

        model.SelectedRow.ShouldBe(wanted);
    }

    /// <summary>Feeds the same buttons every 16 ms; stops at the first request.</summary>
    private ControlRequest Pump(ControlModel model, GamepadButtons buttons, int milliseconds)
    {
        for (int elapsed = 0; elapsed < milliseconds; elapsed += 16)
        {
            var request = model.Feed(new GamepadSample(true, buttons));
            _time.AdvanceMilliseconds(16);
            if (request != ControlRequest.None)
            {
                return request;
            }
        }

        return ControlRequest.None;
    }

    /// <summary>Starts a recording on the selected row and records <paramref name="combo"/>.</summary>
    private void StartAndRecord(ControlModel model, ControlRowKind kind, string comboId, GamepadButtons combo)
    {
        GoTo(model, kind, comboId);
        model.Handle(NavInput.Confirm).ShouldBe(ControlRequest.None);
        model.SuspendsCombos.ShouldBeTrue();
        Pump(model, GamepadButtons.None, 32);
        Pump(model, combo, 300);
        Pump(model, GamepadButtons.None, 16);
    }

    private static AppSettings Apply(ControlModel model, AppSettings settings)
    {
        var edit = model.PendingEdit.ShouldNotBeNull();
        return edit(settings);
    }

    [Fact]
    public void Sem_perfil_so_ha_gravar_para_todos()
    {
        var model = Create(Settings());

        model.ProfileId.ShouldBeNull();
        model.ProfileName.ShouldBeNull();
        model.Rows.ShouldNotContain(row => row.Kind == ControlRowKind.RecordForProfile);
        model.Rows.ShouldContain(new ControlRow(ControlRowKind.RecordForAll, CloseGame));
        model.Rows.ShouldContain(new ControlRow(ControlRowKind.RecordForAll, Overlay));
        model.Rows[^1].ShouldBe(new ControlRow(ControlRowKind.ToggleCloseGame, null));
    }

    [Fact]
    public void Perfil_que_nao_existe_mais_vale_como_nenhum()
    {
        var model = Create(Settings(Profile("celular")), "sumiu");

        model.ProfileId.ShouldBeNull();
    }

    [Fact]
    public void Com_perfil_ha_gravar_para_este_perfil_e_o_nome()
    {
        var model = Create(Settings(Profile("celular")), "celular");

        model.ProfileId.ShouldBe("celular");
        model.ProfileName.ShouldBe("Perfil celular");
        model.Rows.ShouldContain(new ControlRow(ControlRowKind.RecordForProfile, CloseGame));
        model.Rows.ShouldContain(new ControlRow(ControlRowKind.RecordForProfile, Overlay));
    }

    [Fact]
    public void Usar_o_global_so_aparece_para_o_combo_proprio_do_perfil()
    {
        var own = Profile("celular", new ProfileControllerSettings { CloseGameCombo = Own(5000, GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder, GamepadButtons.Y) });
        var model = Create(Settings(own), "celular");

        model.Rows.ShouldContain(new ControlRow(ControlRowKind.UseGlobal, CloseGame));
        model.Rows.ShouldNotContain(new ControlRow(ControlRowKind.UseGlobal, Overlay));
        model.IsOwn(CloseGame).ShouldBeTrue();
        model.IsOwn(Overlay).ShouldBeFalse();
    }

    [Fact]
    public void Voltar_ao_padrao_so_aparece_quando_o_global_difere_do_de_fabrica()
    {
        Create(Settings()).Rows.ShouldNotContain(row => row.Kind == ControlRowKind.ResetGlobal);

        var changed = Settings() with
        {
            Controller = new ControllerSettings
            {
                CloseGame = new CloseGameSettings { Enabled = true, Combo = Own(5000, GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder, GamepadButtons.Y) },
            },
        };
        var model = Create(changed);

        model.Rows.ShouldContain(new ControlRow(ControlRowKind.ResetGlobal, CloseGame));
        model.Rows.ShouldNotContain(new ControlRow(ControlRowKind.ResetGlobal, Overlay));
    }

    [Fact]
    public void Move_sem_sair_da_lista_e_B_volta()
    {
        var model = Create(Settings());

        model.Handle(NavInput.Up).ShouldBe(ControlRequest.None);
        model.SelectedIndex.ShouldBe(0);

        for (int i = 0; i < model.Rows.Count + 3; i++)
        {
            model.Handle(NavInput.Down);
        }

        model.SelectedIndex.ShouldBe(model.Rows.Count - 1);
        model.Handle(NavInput.Back).ShouldBe(ControlRequest.Back);
        model.Handle(NavInput.X).ShouldBe(ControlRequest.None);
    }

    [Fact]
    public void Direita_aumenta_o_tempo_de_segurar_de_meio_em_meio_segundo()
    {
        var settings = Settings();
        var model = Create(settings);

        GoTo(model, ControlRowKind.HoldTime, CloseGame);
        model.Handle(NavInput.Right).ShouldBe(ControlRequest.Save);

        Apply(model, settings).Controller.CloseGame.Combo.HoldMs.ShouldBe(5500);
        model.IsSaving.ShouldBeTrue();
        model.PendingEditLog.ShouldNotBeNull();
    }

    [Fact]
    public void Esquerda_diminui_e_no_limite_nao_pede_nada()
    {
        var settings = Settings() with
        {
            Controller = new ControllerSettings
            {
                CloseGame = new CloseGameSettings { Enabled = true, Combo = Own(ComboSettings.MinHoldMs, GamepadButtons.Back, GamepadButtons.Y) },
            },
        };
        var model = Create(settings);

        GoTo(model, ControlRowKind.HoldTime, CloseGame);
        model.Handle(NavInput.Left).ShouldBe(ControlRequest.None);
        model.IsSaving.ShouldBeFalse();

        GoTo(model, ControlRowKind.HoldTime, Overlay);
        model.Handle(NavInput.Left).ShouldBe(ControlRequest.Save);
        Apply(model, settings).Controller.Overlay.Combo.HoldMs.ShouldBe(2500);
    }

    [Fact]
    public void Esquerda_e_direita_fora_da_linha_do_tempo_nao_fazem_nada()
    {
        var model = Create(Settings());

        GoTo(model, ControlRowKind.RecordForAll, CloseGame);

        model.Handle(NavInput.Right).ShouldBe(ControlRequest.None);
        model.Handle(NavInput.Left).ShouldBe(ControlRequest.None);
    }

    [Fact]
    public void O_tempo_muda_onde_o_combo_em_vigor_mora()
    {
        var own = Profile("celular", new ProfileControllerSettings { CloseGameCombo = Own(5000, GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder, GamepadButtons.Y) });
        var settings = Settings(own);
        var model = Create(settings, "celular");

        GoTo(model, ControlRowKind.HoldTime, CloseGame);
        model.Handle(NavInput.Right);

        var result = Apply(model, settings);
        result.Profiles[0].Controller!.CloseGameCombo!.HoldMs.ShouldBe(5500);
        result.Controller.CloseGame.Combo.HoldMs.ShouldBe(5000);
    }

    [Fact]
    public void Ignora_tudo_enquanto_salva()
    {
        var model = Create(Settings());
        GoTo(model, ControlRowKind.HoldTime, CloseGame);
        model.Handle(NavInput.Right).ShouldBe(ControlRequest.Save);

        model.Handle(NavInput.Down).ShouldBe(ControlRequest.None);
        model.Handle(NavInput.Back).ShouldBe(ControlRequest.None);
        model.Feed(new GamepadSample(true, GamepadButtons.A)).ShouldBe(ControlRequest.None);

        model.EditFinished(succeeded: true);

        model.IsSaving.ShouldBeFalse();
        model.PendingEdit.ShouldBeNull();
        model.Handle(NavInput.Back).ShouldBe(ControlRequest.Back);
    }

    [Fact]
    public void Gravar_o_combo_de_fechar_o_jogo_para_todos_salva_logo_ao_confirmar()
    {
        var settings = Settings();
        var model = Create(settings);

        StartAndRecord(model, ControlRowKind.RecordForAll, CloseGame, ShouldersY);

        model.Recording.ShouldNotBeNull().Stage.ShouldBe(ComboRecordingStage.Proposed);
        model.SuspendsCombos.ShouldBeFalse();
        model.Handle(NavInput.Confirm).ShouldBe(ControlRequest.Save);

        var saved = Apply(model, settings).Controller.CloseGame.Combo;
        saved.ToMask().ShouldBe(ShouldersY);
        saved.HoldMs.ShouldBe(5000);
        model.Recording.ShouldBeNull();
    }

    [Fact]
    public void Gravar_para_este_perfil_salva_no_perfil()
    {
        var settings = Settings(Profile("celular"));
        var model = Create(settings, "celular");

        StartAndRecord(model, ControlRowKind.RecordForProfile, CloseGame, ShouldersY);
        model.Handle(NavInput.Confirm).ShouldBe(ControlRequest.Save);

        var result = Apply(model, settings);
        result.Profiles[0].Controller!.CloseGameCombo!.ToMask().ShouldBe(ShouldersY);
        result.Controller.CloseGame.Combo.ToMask().ShouldNotBe(ShouldersY);
    }

    [Fact]
    public void A_edicao_vale_sobre_as_configuracoes_de_na_hora_de_salvar()
    {
        var settings = Settings();
        var model = Create(settings);
        StartAndRecord(model, ControlRowKind.RecordForAll, CloseGame, ShouldersY);
        model.Handle(NavInput.Confirm);

        // Someone changed another setting in the app while the person was recording.
        var newer = settings with { SunshineLogPath = "novo.log" };

        var result = Apply(model, newer);

        result.SunshineLogPath.ShouldBe("novo.log");
        result.Controller.CloseGame.Combo.ToMask().ShouldBe(ShouldersY);
    }

    [Fact]
    public void O_combo_do_overlay_precisa_ser_segurado_antes_de_ser_salvo()
    {
        var settings = Settings();
        var model = Create(settings);
        StartAndRecord(model, ControlRowKind.RecordForAll, Overlay, ShouldersY);

        model.Handle(NavInput.Confirm).ShouldBe(ControlRequest.None);

        model.Recording.ShouldNotBeNull().Stage.ShouldBe(ComboRecordingStage.Confirming);
        model.SuspendsCombos.ShouldBeTrue();
        model.IsSaving.ShouldBeFalse();

        Pump(model, ShouldersY, 3100).ShouldBe(ControlRequest.Save);

        Apply(model, settings).Controller.Overlay.Combo.ToMask().ShouldBe(ShouldersY);
        model.SuspendsCombos.ShouldBeFalse();
    }

    [Fact]
    public void Sem_segurar_o_combo_novo_do_overlay_fica_o_de_antes()
    {
        var model = Create(Settings());
        StartAndRecord(model, ControlRowKind.RecordForAll, Overlay, ShouldersY);
        model.Handle(NavInput.Confirm);

        Pump(model, GamepadButtons.None, 15_200).ShouldBe(ControlRequest.None);

        model.Recording.ShouldBeNull();
        model.IsSaving.ShouldBeFalse();
        model.TakeNotice().ShouldBe(ControlNotice.NotConfirmed);
        model.TakeNotice().ShouldBe(ControlNotice.None);
    }

    [Fact]
    public void Combo_recusado_pode_ser_gravado_de_novo_com_A_ou_X()
    {
        var model = Create(Settings());
        StartAndRecord(model, ControlRowKind.RecordForAll, CloseGame, GamepadButtons.Y);

        model.Recording.ShouldNotBeNull().Stage.ShouldBe(ComboRecordingStage.Rejected);
        model.Handle(NavInput.Down).ShouldBe(ControlRequest.None);
        model.Handle(NavInput.Confirm).ShouldBe(ControlRequest.None);
        model.Recording.ShouldNotBeNull().Stage.ShouldBe(ComboRecordingStage.Releasing);

        Pump(model, GamepadButtons.None, 32);
        Pump(model, ShouldersY, 300);
        Pump(model, GamepadButtons.None, 16);
        model.Recording.ShouldNotBeNull().Stage.ShouldBe(ComboRecordingStage.Proposed);

        model.Handle(NavInput.X).ShouldBe(ControlRequest.None);
        model.Recording.ShouldNotBeNull().Stage.ShouldBe(ComboRecordingStage.Releasing);
    }

    [Fact]
    public void B_cancela_um_combo_proposto_ou_recusado_sem_salvar()
    {
        var model = Create(Settings());
        StartAndRecord(model, ControlRowKind.RecordForAll, CloseGame, ShouldersY);

        model.Handle(NavInput.Back).ShouldBe(ControlRequest.None);

        model.Recording.ShouldBeNull();
        model.IsSaving.ShouldBeFalse();
        model.TakeNotice().ShouldBe(ControlNotice.Cancelled);

        StartAndRecord(model, ControlRowKind.RecordForAll, CloseGame, GamepadButtons.Y);
        model.Handle(NavInput.Back);
        model.Recording.ShouldBeNull();
        model.TakeNotice().ShouldBe(ControlNotice.Cancelled);
    }

    [Fact]
    public void Nada_apertado_por_10_s_cancela_e_solta_os_combos()
    {
        var model = Create(Settings());
        GoTo(model, ControlRowKind.RecordForAll, CloseGame);
        model.Handle(NavInput.Confirm);

        Pump(model, GamepadButtons.None, 10_500);

        model.Recording.ShouldBeNull();
        model.SuspendsCombos.ShouldBeFalse();
        model.TakeNotice().ShouldBe(ControlNotice.TimedOut);
    }

    [Fact]
    public void Controle_que_cai_no_meio_cancela()
    {
        var model = Create(Settings());
        GoTo(model, ControlRowKind.RecordForAll, CloseGame);
        model.Handle(NavInput.Confirm);

        model.Feed(new GamepadSample(false, GamepadButtons.None)).ShouldBe(ControlRequest.None);

        model.Recording.ShouldBeNull();
        model.TakeNotice().ShouldBe(ControlNotice.Disconnected);
    }

    [Fact]
    public void Fechar_o_overlay_no_meio_cancela_sem_salvar()
    {
        var model = Create(Settings());
        GoTo(model, ControlRowKind.RecordForAll, CloseGame);
        model.Handle(NavInput.Confirm);
        Pump(model, GamepadButtons.None, 32);

        model.AbortRecording();

        model.Recording.ShouldBeNull();
        model.SuspendsCombos.ShouldBeFalse();
        model.IsSaving.ShouldBeFalse();
        model.TakeNotice().ShouldBe(ControlNotice.Aborted);

        model.AbortRecording();
        model.TakeNotice().ShouldBe(ControlNotice.None);
    }

    [Fact]
    public void Fechar_o_overlay_durante_a_confirmacao_mantem_o_combo_de_antes()
    {
        var model = Create(Settings());
        StartAndRecord(model, ControlRowKind.RecordForAll, Overlay, ShouldersY);
        model.Handle(NavInput.Confirm);

        model.AbortRecording();

        model.IsSaving.ShouldBeFalse();
        model.TakeNotice().ShouldBe(ControlNotice.NotConfirmed);
    }

    [Fact]
    public void Ligar_e_desligar_o_fechar_o_jogo_e_global()
    {
        var settings = Settings();
        var model = Create(settings);

        GoTo(model, ControlRowKind.ToggleCloseGame, null);
        model.Handle(NavInput.Confirm).ShouldBe(ControlRequest.Save);
        Apply(model, settings).Controller.CloseGame.Enabled.ShouldBeFalse();
        model.EditFinished(succeeded: true);

        var off = settings with { Controller = new ControllerSettings() };
        var other = Create(off);
        other.CloseGameEnabled.ShouldBeFalse();
        GoTo(other, ControlRowKind.ToggleCloseGame, null);
        other.Handle(NavInput.Confirm);
        Apply(other, off).Controller.CloseGame.Enabled.ShouldBeTrue();
    }

    [Fact]
    public void Nao_ha_linha_para_desligar_o_combo_do_overlay()
    {
        var model = Create(Settings());

        model.Rows.ShouldNotContain(row => row.Kind == ControlRowKind.ToggleCloseGame && row.ComboId == Overlay);
        model.Rows.Where(row => row.Kind == ControlRowKind.ToggleCloseGame).ShouldHaveSingleItem();
    }

    [Fact]
    public void Usar_o_global_apaga_o_combo_do_perfil()
    {
        var own = Profile("celular", new ProfileControllerSettings { CloseGameCombo = Own(5000, GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder, GamepadButtons.Y) });
        var settings = Settings(own);
        var model = Create(settings, "celular");

        GoTo(model, ControlRowKind.UseGlobal, CloseGame);
        model.Handle(NavInput.Confirm).ShouldBe(ControlRequest.Save);

        Apply(model, settings).Profiles[0].Controller?.CloseGameCombo.ShouldBeNull();
    }

    [Fact]
    public void Voltar_ao_padrao_poe_o_combo_global_de_fabrica()
    {
        var settings = Settings() with
        {
            Controller = new ControllerSettings
            {
                CloseGame = new CloseGameSettings { Enabled = true, Combo = Own(7000, GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder, GamepadButtons.Y) },
            },
        };
        var model = Create(settings);

        GoTo(model, ControlRowKind.ResetGlobal, CloseGame);
        model.Handle(NavInput.Confirm).ShouldBe(ControlRequest.Save);

        var combo = Apply(model, settings).Controller.CloseGame.Combo;
        combo.HoldMs.ShouldBe(new CloseGameSettings().Combo.HoldMs);
        combo.ToMask().ShouldBe(new CloseGameSettings().Combo.ToMask());
    }

    [Fact]
    public void Atualizar_troca_as_configuracoes_e_o_perfil_e_guarda_a_linha()
    {
        var model = Create(Settings());
        GoTo(model, ControlRowKind.RecordForAll, Overlay);

        model.Update(Settings(Profile("celular")), "celular");

        model.ProfileId.ShouldBe("celular");
        model.Rows.ShouldContain(new ControlRow(ControlRowKind.RecordForProfile, Overlay));
        model.SelectedRow.ShouldBe(new ControlRow(ControlRowKind.RecordForAll, Overlay));
    }

    [Fact]
    public void Atualizar_e_ignorado_durante_a_gravacao_e_durante_o_salvamento()
    {
        var model = Create(Settings());
        GoTo(model, ControlRowKind.RecordForAll, CloseGame);
        model.Handle(NavInput.Confirm);

        model.Update(Settings(Profile("celular")), "celular");

        model.ProfileId.ShouldBeNull();

        var saving = Create(Settings());
        GoTo(saving, ControlRowKind.HoldTime, CloseGame);
        saving.Handle(NavInput.Right);
        saving.Update(Settings(Profile("celular")), "celular");
        saving.ProfileId.ShouldBeNull();
    }

    [Fact]
    public void Se_o_salvamento_falha_a_tela_volta_ao_que_esta_no_arquivo()
    {
        var model = Create(Settings());
        GoTo(model, ControlRowKind.HoldTime, CloseGame);
        model.Handle(NavInput.Right);

        model.EditFinished(succeeded: false);

        model.IsSaving.ShouldBeFalse();
        model.InEffect(CloseGame).HoldMs.ShouldBe(5000);
    }

    [Fact]
    public void Ler_o_controle_sem_gravacao_nao_faz_nada()
    {
        var model = Create(Settings());

        model.Feed(new GamepadSample(true, GamepadButtons.A)).ShouldBe(ControlRequest.None);

        model.SuspendsCombos.ShouldBeFalse();
    }
}
