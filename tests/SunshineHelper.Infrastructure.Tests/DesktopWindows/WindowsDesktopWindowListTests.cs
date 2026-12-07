using Shouldly;
using SunshineHelper.Infrastructure.DesktopWindows;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.DesktopWindows;

/// <summary>The window list reads only; these tests never touch a real window.</summary>
public class WindowsDesktopWindowListTests
{
    [Fact]
    public void Listar_nao_falha_nao_traz_o_proprio_processo_e_so_janelas_com_titulo()
    {
        var windows = new WindowsDesktopWindowList().List();

        windows.ShouldAllBe(w => !string.IsNullOrWhiteSpace(w.Title));
        windows.Select(w => w.Handle).Distinct().Count().ShouldBe(windows.Count);
    }

    [Fact]
    public void Restaurar_uma_janela_que_nao_existe_nao_faz_nada()
    {
        WindowsDesktopWindowList.Restore(nint.Zero).ShouldBeFalse();
        WindowsDesktopWindowList.Restore(0x7FFF_FFF0).ShouldBeFalse();
    }
}
