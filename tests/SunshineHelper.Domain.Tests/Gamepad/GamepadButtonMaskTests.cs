using Shouldly;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.Domain.Tests.Gamepad;

public class GamepadButtonMaskTests
{
    private static readonly GamepadButtons[] _selectAndY = [GamepadButtons.Back, GamepadButtons.Y];

    [Theory]
    [InlineData(GamepadButtons.A, true)]
    [InlineData(GamepadButtons.Back, true)]
    [InlineData(GamepadButtons.DPadUp, true)]
    [InlineData(GamepadButtons.None, false)]
    [InlineData(GamepadButtons.A | GamepadButtons.B, false)]
    [InlineData((GamepadButtons)0x0400, false)]
    [InlineData((GamepadButtons)0x0800, false)]
    [InlineData(GamepadButtons.LeftTrigger, true)]
    [InlineData(GamepadButtons.RightTrigger, true)]
    [InlineData((GamepadButtons)0x4_0000, false)]
    public void IsSingleButton_aceita_so_um_botao_conhecido(GamepadButtons button, bool expected)
    {
        GamepadButtonMask.IsSingleButton(button).ShouldBe(expected);
    }

    [Fact]
    public void Count_conta_so_botoes_conhecidos()
    {
        GamepadButtonMask.Count(GamepadButtons.Back | GamepadButtons.Y | (GamepadButtons)0x0400).ShouldBe(2);
        GamepadButtonMask.Count(GamepadButtons.None).ShouldBe(0);
    }

    [Theory]
    [InlineData(0, 0, GamepadButtons.None)]
    [InlineData(127, 127, GamepadButtons.None)]
    [InlineData(128, 0, GamepadButtons.LeftTrigger)]
    [InlineData(0, 255, GamepadButtons.RightTrigger)]
    [InlineData(200, 200, GamepadButtons.LeftTrigger | GamepadButtons.RightTrigger)]
    public void Gatilho_conta_como_botao_passando_da_metade(byte left, byte right, GamepadButtons expected)
    {
        GamepadButtonMask.FromTriggers(left, right).ShouldBe(expected);
    }

    [Fact]
    public void Gatilhos_contam_no_total_de_botoes()
    {
        GamepadButtonMask.Count(GamepadButtons.LeftTrigger | GamepadButtons.RightTrigger | GamepadButtons.Back).ShouldBe(3);
    }

    [Fact]
    public void Combine_junta_os_botoes()
    {
        GamepadButtonMask.Combine(_selectAndY).ShouldBe(GamepadButtons.Back | GamepadButtons.Y);
        GamepadButtonMask.Combine([]).ShouldBe(GamepadButtons.None);
    }

    [Fact]
    public void Combine_lista_nula_e_recusada()
    {
        Should.Throw<ArgumentNullException>(() => GamepadButtonMask.Combine(null!));
    }
}
