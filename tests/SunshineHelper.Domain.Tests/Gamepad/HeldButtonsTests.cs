using Shouldly;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.Domain.Tests.Gamepad;

public class HeldButtonsTests
{
    [Fact]
    public void Nada_apertado_e_tudo_solto()
    {
        HeldButtons.AllReleased(GamepadButtons.None).ShouldBeTrue();
    }

    [Theory]
    [InlineData(GamepadButtons.B)]
    [InlineData(GamepadButtons.RightTrigger)]
    [InlineData(GamepadButtons.Back | GamepadButtons.Start)]
    public void Qualquer_botao_conhecido_apertado_nao_e_solto(GamepadButtons held)
    {
        HeldButtons.AllReleased(held).ShouldBeFalse();
    }

    [Fact]
    public void Bit_fora_dos_botoes_conhecidos_nao_conta()
    {
        // 0x0400 is the Guide button, which the app never reads.
        HeldButtons.AllReleased((GamepadButtons)0x0400).ShouldBeTrue();
        HeldButtons.Digital((GamepadButtons)0x0400 | GamepadButtons.A).ShouldBe(GamepadButtons.A);
    }

    [Fact]
    public void Combo_solto_quando_nenhum_botao_dele_esta_apertado()
    {
        var combo = GamepadButtons.Back | GamepadButtons.Start;

        HeldButtons.AllReleased(GamepadButtons.A, combo).ShouldBeTrue();
        HeldButtons.AllReleased(GamepadButtons.Start, combo).ShouldBeFalse();
        HeldButtons.AllReleased(GamepadButtons.Start | GamepadButtons.A, combo).ShouldBeFalse();
    }

    [Fact]
    public void Trava_nao_conta_o_que_ja_estava_apertado()
    {
        var latch = new PressLatch();
        latch.Reset(GamepadButtons.B);

        latch.Feed(GamepadButtons.B).ShouldBe(GamepadButtons.None);
        latch.Feed(GamepadButtons.B | GamepadButtons.A).ShouldBe(GamepadButtons.A);
    }

    [Fact]
    public void Trava_conta_de_novo_depois_de_soltar()
    {
        var latch = new PressLatch();
        latch.Reset(GamepadButtons.A);

        latch.Feed(GamepadButtons.None).ShouldBe(GamepadButtons.None);
        latch.Feed(GamepadButtons.A).ShouldBe(GamepadButtons.A);
        latch.Feed(GamepadButtons.A).ShouldBe(GamepadButtons.None);
    }

    [Fact]
    public void Trava_ignora_bit_fora_dos_botoes_conhecidos()
    {
        var latch = new PressLatch();

        latch.Feed((GamepadButtons)0x0400).ShouldBe(GamepadButtons.None);
        latch.Held.ShouldBe(GamepadButtons.None);
    }
}
