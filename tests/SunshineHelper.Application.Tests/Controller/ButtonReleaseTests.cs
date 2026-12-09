using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

public class ButtonReleaseTests
{
    private TimeSpan _now = TimeSpan.FromSeconds(10);
    private int _delays;

    private Task Delay(TimeSpan by)
    {
        _delays++;
        _now += by;
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Sem_botao_apertado_nao_espera()
    {
        (await ButtonRelease.WaitAsync(() => GamepadButtons.None, () => _now, Delay)).ShouldBeTrue();

        _delays.ShouldBe(0);
    }

    [Fact]
    public async Task Espera_o_b_ser_solto()
    {
        var reads = new Queue<GamepadButtons>();
        reads.Enqueue(GamepadButtons.B);
        reads.Enqueue(GamepadButtons.B);
        reads.Enqueue(GamepadButtons.B);
        reads.Enqueue(GamepadButtons.None);

        (await ButtonRelease.WaitAsync(() => reads.Dequeue(), () => _now, Delay)).ShouldBeTrue();

        _delays.ShouldBe(3);
        reads.Count.ShouldBe(0);
    }

    [Fact]
    public async Task Botao_preso_desiste_depois_do_limite()
    {
        TimeSpan start = _now;

        (await ButtonRelease.WaitAsync(() => GamepadButtons.RightTrigger, () => _now, Delay)).ShouldBeFalse();

        (_now - start).ShouldBeGreaterThanOrEqualTo(ButtonRelease.Timeout);
        (_now - start).ShouldBeLessThan(ButtonRelease.Timeout + ButtonRelease.PollInterval + ButtonRelease.PollInterval);
    }

    [Fact]
    public async Task Bit_fora_dos_botoes_conhecidos_nao_segura_o_jogo()
    {
        // Same rule as the combo detector (HeldButtons): 0x0400 (Guide) is never a held button.
        (await ButtonRelease.WaitAsync(() => (GamepadButtons)0x0400, () => _now, Delay)).ShouldBeTrue();

        _delays.ShouldBe(0);
    }

    [Fact]
    public async Task Argumentos_nulos_sao_recusados()
    {
        await Should.ThrowAsync<ArgumentNullException>(() => ButtonRelease.WaitAsync(null!, () => _now, Delay));
        await Should.ThrowAsync<ArgumentNullException>(() => ButtonRelease.WaitAsync(() => GamepadButtons.None, null!, Delay));
        await Should.ThrowAsync<ArgumentNullException>(() => ButtonRelease.WaitAsync(() => GamepadButtons.None, () => _now, null!));
    }
}
