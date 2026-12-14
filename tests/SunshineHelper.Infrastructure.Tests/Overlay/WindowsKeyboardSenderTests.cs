using Shouldly;
using SunshineHelper.Infrastructure.Overlay;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Overlay;

// D-ATALHO-RTSS: o RTSS lê o teclado pelo DirectInput, que só enxerga o código físico da tecla
// (scan code). Tecla enviada sem ele chega com código 0 e o atalho do RTSS não dispara.
public class WindowsKeyboardSenderTests
{
    [Theory]
    [InlineData(0x11, 0x1D)] // Ctrl
    [InlineData(0x12, 0x38)] // Alt
    [InlineData(0x10, 0x2A)] // Shift
    [InlineData(0x23, 0x4F)] // End
    [InlineData(0x24, 0x47)] // Home
    [InlineData(0x70, 0x3B)] // F1
    public void Toda_tecla_do_atalho_leva_o_codigo_fisico(int virtualKey, int scanCode)
    {
        WindowsKeyboardSender.ScanCode(virtualKey).ShouldBe((ushort)scanCode);
    }
}
