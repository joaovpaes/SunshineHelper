using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

/// <summary>Recording a combo from the overlay (docs/adr/0020-combos-por-perfil-e-gravacao-pelo-overlay.md).</summary>
public class ComboRecordingTests
{
    private const string CloseGame = ControllerSettings.CloseGameComboId;
    private const string Overlay = ControllerSettings.OverlayComboId;
    private const GamepadButtons ShouldersY = GamepadButtons.LeftShoulder | GamepadButtons.RightShoulder | GamepadButtons.Y;
    private const GamepadButtons Triggers = GamepadButtons.LeftTrigger | GamepadButtons.RightTrigger;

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

    private static GamepadSample Held(GamepadButtons buttons) => new(true, buttons);

    private ComboRecording Start(AppSettings settings, string comboId, string? profileId = null) =>
        new(settings, comboId, profileId, _time);

    /// <summary>Feeds the same buttons every 16 ms for <paramref name="milliseconds"/>.</summary>
    private void Hold(ComboRecording recording, GamepadButtons buttons, int milliseconds)
    {
        for (int elapsed = 0; elapsed < milliseconds; elapsed += 16)
        {
            recording.Feed(Held(buttons));
            _time.AdvanceMilliseconds(16);
        }
    }

    /// <summary>The whole recording: let go of the button that chose Record, press the combo, let go.</summary>
    private void Record(ComboRecording recording, GamepadButtons combo)
    {
        Hold(recording, GamepadButtons.None, 32);
        Hold(recording, combo, 300);
        Hold(recording, GamepadButtons.None, 16);
    }

    [Fact]
    public void Comeca_esperando_soltar_o_botao_que_escolheu_gravar()
    {
        var recording = Start(Settings(), CloseGame);

        Hold(recording, GamepadButtons.A, 500);

        recording.Stage.ShouldBe(ComboRecordingStage.Releasing);
        recording.SuspendsCombos.ShouldBeTrue();
        recording.Recorded.ShouldBe(GamepadButtons.None);
    }

    [Fact]
    public void O_botao_de_gravar_nao_entra_no_combo()
    {
        var recording = Start(Settings(), CloseGame);

        Hold(recording, GamepadButtons.A, 200);
        Record(recording, ShouldersY);

        recording.Stage.ShouldBe(ComboRecordingStage.Proposed);
        recording.Recorded.ShouldBe(ShouldersY);
        recording.SuspendsCombos.ShouldBeFalse();
    }

    [Fact]
    public void Junta_todos_os_botoes_vistos_ate_soltar_tudo()
    {
        var recording = Start(Settings(), CloseGame);

        Hold(recording, GamepadButtons.None, 32);
        Hold(recording, GamepadButtons.LeftShoulder, 100);
        Hold(recording, GamepadButtons.LeftShoulder | GamepadButtons.RightShoulder, 100);
        recording.Stage.ShouldBe(ComboRecordingStage.Pressing);
        Hold(recording, ShouldersY, 100);
        Hold(recording, GamepadButtons.None, 16);

        recording.Recorded.ShouldBe(ShouldersY);
        recording.Stage.ShouldBe(ComboRecordingStage.Proposed);
    }

    [Fact]
    public void Salvar_o_fechar_o_jogo_termina_com_as_configuracoes_novas()
    {
        var recording = Start(Settings(), CloseGame);
        Record(recording, ShouldersY);

        recording.Save();

        recording.Stage.ShouldBe(ComboRecordingStage.Saved);
        recording.IsOver.ShouldBeTrue();
        var saved = recording.Result.ShouldNotBeNull();
        saved.Controller.CloseGame.Combo.ToMask().ShouldBe(ShouldersY);
        saved.Controller.CloseGame.Combo.HoldMs.ShouldBe(5000);
        SettingsValidator.Validate(saved).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Gravar_para_o_perfil_salva_no_perfil()
    {
        var recording = Start(Settings(Profile("celular")), CloseGame, "celular");
        Record(recording, ShouldersY);

        recording.Save();

        recording.ProfileId.ShouldBe("celular");
        var saved = recording.Result.ShouldNotBeNull();
        saved.Profiles[0].Controller!.CloseGameCombo!.ToMask().ShouldBe(ShouldersY);
        saved.Controller.CloseGame.Combo.ToMask().ShouldBe(GamepadButtons.Back | GamepadButtons.Y);
    }

    [Fact]
    public void Perfil_que_nao_existe_grava_o_global()
    {
        var recording = Start(Settings(), CloseGame, "apagado");

        recording.ProfileId.ShouldBeNull();
    }

    [Fact]
    public void O_combo_novo_fica_com_o_tempo_do_combo_que_substitui()
    {
        var own = new ComboSettings { Buttons = [GamepadButtons.X, GamepadButtons.Y], HoldMs = 2500 };
        var recording = Start(Settings(Profile("celular", new ProfileControllerSettings { CloseGameCombo = own })), CloseGame, "celular");
        Record(recording, ShouldersY);

        recording.Save();

        recording.HoldMs.ShouldBe(2500);
        recording.Result!.Profiles[0].Controller!.CloseGameCombo!.HoldMs.ShouldBe(2500);
    }

    [Fact]
    public void Combo_que_quebra_uma_regra_e_recusado_com_o_motivo()
    {
        var recording = Start(Settings(), CloseGame);
        Record(recording, GamepadButtons.Start | GamepadButtons.Back);

        recording.Stage.ShouldBe(ComboRecordingStage.Rejected);
        recording.Issues.ShouldContain(ComboIssue.StartAndBack);
        recording.Result.ShouldBeNull();

        recording.Save();
        recording.Stage.ShouldBe(ComboRecordingStage.Rejected);
    }

    [Fact]
    public void Um_botao_so_e_recusado()
    {
        var recording = Start(Settings(), CloseGame);
        Record(recording, GamepadButtons.Y);

        recording.Issues.Count.ShouldBe(1);
        recording.Issues[0].ShouldBe(ComboIssue.TooFewButtons);
    }

    [Fact]
    public void Igual_ao_outro_combo_em_vigor_e_recusado()
    {
        var recording = Start(Settings(), CloseGame);
        Record(recording, GamepadButtons.LeftThumb | GamepadButtons.RightThumb);

        recording.Issues.ShouldContain(ComboIssue.SameAsOther);
    }

    [Fact]
    public void Global_igual_ao_outro_combo_de_um_perfil_e_recusado_com_o_nome_do_perfil()
    {
        var own = new ComboSettings { Buttons = [GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder, GamepadButtons.Y], HoldMs = 3000 };
        var settings = Settings(Profile("celular", new ProfileControllerSettings { OverlayCombo = own }));
        var recording = Start(settings, CloseGame);
        Record(recording, ShouldersY);

        recording.Stage.ShouldBe(ComboRecordingStage.Rejected);
        recording.Issues.ShouldContain(ComboIssue.SameAsOtherInProfile);
        recording.ConflictProfileName.ShouldBe("Perfil celular");
    }

    [Fact]
    public void Perfil_com_os_dois_combos_proprios_nao_conflita_com_o_global()
    {
        var own = new ProfileControllerSettings
        {
            OverlayCombo = new ComboSettings { Buttons = [GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder, GamepadButtons.Y], HoldMs = 3000 },
            CloseGameCombo = new ComboSettings { Buttons = [GamepadButtons.X, GamepadButtons.Y], HoldMs = 5000 },
        };
        var recording = Start(Settings(Profile("celular", own)), CloseGame);
        Record(recording, ShouldersY);

        recording.Stage.ShouldBe(ComboRecordingStage.Proposed);
    }

    [Fact]
    public void Gravar_de_novo_recomeca()
    {
        var recording = Start(Settings(), CloseGame);
        Record(recording, GamepadButtons.Y);
        recording.Stage.ShouldBe(ComboRecordingStage.Rejected);

        recording.RecordAgain();
        recording.Stage.ShouldBe(ComboRecordingStage.Releasing);
        recording.Issues.ShouldBeEmpty();

        Record(recording, ShouldersY);
        recording.Stage.ShouldBe(ComboRecordingStage.Proposed);
        recording.Recorded.ShouldBe(ShouldersY);

        recording.RecordAgain();
        recording.Recorded.ShouldBe(GamepadButtons.None);
    }

    [Fact]
    public void Sem_soltar_em_10_segundos_cancela()
    {
        var recording = Start(Settings(), CloseGame);

        Hold(recording, GamepadButtons.A, 10_100);

        recording.Stage.ShouldBe(ComboRecordingStage.Cancelled);
        recording.CancelReason.ShouldBe(ComboRecordingCancelReason.TimedOut);
        recording.SuspendsCombos.ShouldBeFalse();
    }

    [Fact]
    public void Sem_apertar_nada_em_10_segundos_cancela()
    {
        var recording = Start(Settings(), CloseGame);

        Hold(recording, GamepadButtons.None, 9_000);
        recording.Stage.ShouldBe(ComboRecordingStage.Waiting);
        (recording.TimeLeft > TimeSpan.Zero).ShouldBeTrue();

        Hold(recording, GamepadButtons.None, 1_200);
        recording.Stage.ShouldBe(ComboRecordingStage.Cancelled);
        recording.CancelReason.ShouldBe(ComboRecordingCancelReason.TimedOut);
        recording.TimeLeft.ShouldBeNull();
    }

    [Fact]
    public void Controle_desconectado_cancela()
    {
        var recording = Start(Settings(), CloseGame);
        Hold(recording, GamepadButtons.None, 32);
        Hold(recording, GamepadButtons.Y, 100);

        recording.Feed(default);

        recording.Stage.ShouldBe(ComboRecordingStage.Cancelled);
        recording.CancelReason.ShouldBe(ComboRecordingCancelReason.Disconnected);
    }

    [Fact]
    public void Cancelar_e_abortar_nao_salvam()
    {
        var byUser = Start(Settings(), CloseGame);
        Record(byUser, ShouldersY);
        byUser.Cancel();

        var aborted = Start(Settings(), CloseGame);
        Hold(aborted, GamepadButtons.None, 32);
        aborted.Abort();

        byUser.CancelReason.ShouldBe(ComboRecordingCancelReason.ByUser);
        byUser.Result.ShouldBeNull();
        aborted.CancelReason.ShouldBe(ComboRecordingCancelReason.Aborted);
        aborted.Result.ShouldBeNull();
    }

    [Fact]
    public void Depois_de_terminar_nada_muda()
    {
        var recording = Start(Settings(), CloseGame);
        Record(recording, ShouldersY);
        recording.Save();

        recording.Cancel();
        recording.Abort();
        recording.RecordAgain();
        Hold(recording, GamepadButtons.A, 100);

        recording.Stage.ShouldBe(ComboRecordingStage.Saved);
        recording.Result.ShouldNotBeNull();
    }

    [Fact]
    public void Combo_do_overlay_pede_para_segurar_antes_de_salvar()
    {
        var recording = Start(Settings(), Overlay);
        Record(recording, Triggers);

        recording.Save();

        recording.Stage.ShouldBe(ComboRecordingStage.Confirming);
        recording.SuspendsCombos.ShouldBeTrue();
        recording.Result.ShouldBeNull();
    }

    [Fact]
    public void Segurar_o_combo_novo_do_overlay_pelo_tempo_todo_salva()
    {
        var recording = Start(Settings(), Overlay);
        Record(recording, Triggers);
        recording.Save();

        Hold(recording, Triggers, 1_500);
        recording.ConfirmProgress.ShouldBeInRange(0.4, 0.6);
        Hold(recording, Triggers, 1_600);

        recording.Stage.ShouldBe(ComboRecordingStage.Saved);
        recording.Result!.Controller.Overlay.Combo.ToMask().ShouldBe(Triggers);
    }

    [Fact]
    public void Soltar_antes_do_tempo_recomeca_a_barra_da_confirmacao()
    {
        var recording = Start(Settings(), Overlay);
        Record(recording, Triggers);
        recording.Save();

        Hold(recording, Triggers, 2_000);
        Hold(recording, GamepadButtons.None, 100);

        recording.ConfirmProgress.ShouldBe(0);
        recording.Stage.ShouldBe(ComboRecordingStage.Confirming);
    }

    [Fact]
    public void Sem_confirmar_em_15_segundos_volta_ao_combo_anterior()
    {
        var recording = Start(Settings(), Overlay);
        Record(recording, Triggers);
        recording.Save();

        Hold(recording, GamepadButtons.A, 15_100);

        recording.Stage.ShouldBe(ComboRecordingStage.Cancelled);
        recording.CancelReason.ShouldBe(ComboRecordingCancelReason.NotConfirmed);
        recording.Result.ShouldBeNull();
    }

    [Fact]
    public void Cancelar_fechar_ou_perder_o_controle_na_confirmacao_volta_ao_anterior()
    {
        var cancelled = Start(Settings(), Overlay);
        Record(cancelled, Triggers);
        cancelled.Save();
        cancelled.Cancel();

        var aborted = Start(Settings(), Overlay);
        Record(aborted, Triggers);
        aborted.Save();
        aborted.Abort();

        var dropped = Start(Settings(), Overlay);
        Record(dropped, Triggers);
        dropped.Save();
        dropped.Feed(default);

        cancelled.CancelReason.ShouldBe(ComboRecordingCancelReason.NotConfirmed);
        aborted.CancelReason.ShouldBe(ComboRecordingCancelReason.NotConfirmed);
        dropped.CancelReason.ShouldBe(ComboRecordingCancelReason.NotConfirmed);
    }

    [Fact]
    public void Combo_desconhecido_e_recusado()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Start(Settings(), "outro"));
    }
}
