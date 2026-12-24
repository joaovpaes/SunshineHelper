using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>What the overlay does with the controller buttons (ROADMAP Q1): what <see cref="OverlayInputGate"/>
/// reads, when it counts a press, how long it waits for the buttons to be released and when the combos
/// are suspended, without the overlay window around it.</summary>
public sealed class OverlayInputGateTests : OverlayHostTest
{
    private OverlayInputGate NewGate()
    {
        Start();
        return new OverlayInputGate(Services, Clock, ownThread: false);
    }

    private void Wait(TimeSpan time) => Clock.Advance(time);

    private OverlayInputGate NewThreadedGate()
    {
        Start();
        return new OverlayInputGate(Services, Clock);
    }

    private static void WaitUntil(Func<bool> condition) =>
        SpinWait.SpinUntil(condition, TimeSpan.FromSeconds(5)).ShouldBeTrue("the condition was not met in time");

    [Fact]
    public void Antes_de_iniciar_nao_ha_leitura()
    {
        var gate = NewGate();

        gate.Started.ShouldBeFalse();
        gate.AnyConnected.ShouldBeFalse();
        Should.Throw<InvalidOperationException>(() => gate.Read(Clock.Elapsed));
    }

    /// <summary>A frame: reads the controller and answers what counted.</summary>
    private IReadOnlyList<NavInput> PressesNow(OverlayInputGate gate)
    {
        _ = gate.Read(Clock.Elapsed);
        return gate.Presses(Clock.Elapsed);
    }

    [Fact]
    public void Botao_segurado_ao_abrir_nao_conta_como_toque()
    {
        var gate = NewGate();
        Services.Gamepad.Held = GamepadButtons.A;
        gate.Start();

        _ = gate.Read(Clock.Elapsed);

        gate.Started.ShouldBeTrue();
        gate.AnyConnected.ShouldBeTrue();
        gate.Presses(Clock.Elapsed).ShouldBeEmpty();
    }

    [Fact]
    public void Botao_apertado_depois_conta_uma_vez_e_a_direcao_repete()
    {
        var gate = NewGate();
        gate.Start();

        Services.Gamepad.Held = GamepadButtons.DPadDown;
        PressesNow(gate).ShouldBe([NavInput.Down]);

        Wait(TimeSpan.FromMilliseconds(100));
        PressesNow(gate).ShouldBeEmpty();

        Wait(GamepadNavigator.RepeatDelay);
        PressesNow(gate).ShouldBe([NavInput.Down]);
    }

    [Fact]
    public void Um_toque_perguntado_duas_vezes_no_mesmo_quadro_conta_uma_vez()
    {
        var gate = NewGate();
        gate.Start();

        Services.Gamepad.Held = GamepadButtons.DPadDown;
        PressesNow(gate).ShouldBe([NavInput.Down]);

        gate.Presses(Clock.Elapsed).ShouldBeEmpty();
    }

    [Fact]
    public void Regravar_a_leitura_faz_o_que_esta_segurado_nao_contar()
    {
        var gate = NewGate();
        gate.Start();
        Services.Gamepad.Held = GamepadButtons.B;
        var held = gate.Read(Clock.Elapsed);

        gate.Rearm(held);

        gate.Presses(Clock.Elapsed).ShouldBeEmpty();
        gate.Sample(held).Buttons.ShouldBe(GamepadButtons.B);
    }

    [Fact]
    public async Task Espera_soltar_termina_quando_o_ultimo_botao_sobe()
    {
        var gate = NewGate();
        gate.Start();
        Services.Gamepad.Held = GamepadButtons.A;

        var waiting = gate.WaitForReleaseAsync();
        Wait(TimeSpan.FromMilliseconds(100));
        waiting.IsCompleted.ShouldBeFalse();

        Services.Gamepad.Held = GamepadButtons.None;
        Wait(TimeSpan.FromMilliseconds(20));

        await waiting;
        Logged("3 s after closing").ShouldBeFalse();
    }

    [Fact]
    public async Task Botao_preso_por_3_segundos_libera_assim_mesmo_e_registra()
    {
        var gate = NewGate();
        gate.Start();
        Services.Gamepad.Held = GamepadButtons.A;

        var waiting = gate.WaitForReleaseAsync();
        Wait(TimeSpan.FromSeconds(4));

        await waiting;
        Logged("a controller button was still held 3 s after closing").ShouldBeTrue();
    }

    [Fact]
    public async Task Sem_leitura_iniciada_a_espera_termina_na_hora()
    {
        var gate = NewGate();

        await gate.WaitForReleaseAsync();

        Services.Lines.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void Combos_suspensos_so_uma_vez_enquanto_a_gravacao_segura_os_botoes()
    {
        var gate = NewGate();

        gate.SyncSuspension(wanted: true);
        gate.SyncSuspension(wanted: true);

        gate.Suspended.ShouldBeTrue();
        Services.SuspendCount.ShouldBe(1);
        Services.SuspendedNow.ShouldBe(1);
        Logged("the combos are suspended").ShouldBeTrue();

        gate.SyncSuspension(wanted: false);

        gate.Suspended.ShouldBeFalse();
        Services.SuspendedNow.ShouldBe(0);
        Logged("the combos work again").ShouldBeTrue();
    }

    [Fact]
    public void Soltar_os_combos_sem_ter_suspendido_nao_faz_nada()
    {
        var gate = NewGate();

        gate.ReleaseSuspension();
        gate.SyncSuspension(wanted: false);

        Services.Lines.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void Fechar_solta_os_combos_suspensos()
    {
        var gate = NewGate();
        gate.SyncSuspension(wanted: true);

        gate.ReleaseSuspension();

        Services.SuspendedNow.ShouldBe(0);
    }

    [Fact]
    public void Sem_gravacao_a_tela_nao_precisa_ser_desenhada_de_novo()
    {
        var gate = NewGate();

        gate.RecordingChanged(null).ShouldBeFalse();
    }


    [Fact]
    public void O_controle_e_lido_numa_thread_e_para_no_Stop()
    {
        var gate = NewThreadedGate();
        Services.Gamepad.Held = GamepadButtons.A;
        gate.Start();

        gate.Threaded.ShouldBeTrue();
        gate.Started.ShouldBeTrue();
        gate.AnyConnected.ShouldBeTrue();

        gate.Stop();

        gate.Threaded.ShouldBeFalse();
        gate.Started.ShouldBeFalse();
    }

    [Fact]
    public void Na_thread_o_botao_segurado_ao_abrir_nao_conta_e_o_seguinte_conta_uma_vez()
    {
        var gate = NewThreadedGate();
        Services.Gamepad.Held = GamepadButtons.A;
        gate.Start();
        try
        {
            PressesNow(gate).ShouldBeEmpty();

            Services.Gamepad.Held = GamepadButtons.B;
            var presses = new List<NavInput>();
            WaitUntil(() =>
            {
                presses.AddRange(PressesNow(gate));
                return presses.Count > 0;
            });

            presses.ShouldBe([NavInput.Back]);
        }
        finally
        {
            gate.Stop();
        }
    }

    [Fact]
    public async Task Na_thread_o_fechamento_espera_o_botao_ser_solto()
    {
        var gate = NewThreadedGate();
        Services.Gamepad.Held = GamepadButtons.B;
        gate.Start();
        try
        {
            var waiting = gate.WaitForReleaseAsync();
            waiting.IsCompleted.ShouldBeFalse();

            Services.Gamepad.Held = GamepadButtons.None;
            WaitUntil(() =>
            {
                Wait(ButtonRelease.PollInterval);
                return waiting.IsCompleted;
            });
            await waiting;
        }
        finally
        {
            gate.Stop();
        }
    }
}
