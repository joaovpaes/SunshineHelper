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

    [Theory]
    [InlineData(@"C:\Windows\System32\cmd.exe", true)]
    [InlineData(@"c:\WINDOWS\explorer.exe", true)]
    [InlineData(@"C:\WindowsApps\tool.exe", false)]
    [InlineData(@"C:\Program Files\Tool\tool.exe", false)]
    [InlineData(@"D:\Windows\tool.exe", false)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Diz_se_o_arquivo_do_programa_esta_na_pasta_do_Windows(string? path, bool? expected)
    {
        WindowsDesktopWindowList.IsInFolder(path, @"C:\Windows").ShouldBe(expected);
        WindowsDesktopWindowList.IsInFolder(path, @"C:\Windows\").ShouldBe(expected);
    }

    [Fact]
    public void Pasta_do_Windows_desconhecida_nao_vira_resposta()
    {
        WindowsDesktopWindowList.IsInFolder(@"C:\Tool\tool.exe", "").ShouldBeNull();
    }

    [Theory]
    [InlineData("Ghost", "dwm", true)]
    [InlineData("Ghost", "DWM", true)]
    [InlineData("Ghost", "game", false)] // A program may name its own window that way.
    [InlineData("Ghost", null, false)]
    [InlineData("Chrome_WidgetWin_1", "dwm", false)]
    [InlineData("", "dwm", false)]
    public void Reconhece_a_copia_que_o_Windows_poe_no_lugar_da_janela_travada(string windowClass, string? program, bool expected)
    {
        WindowsDesktopWindowList.IsFrozenCopy(windowClass, program).ShouldBe(expected);
    }

    [Fact]
    public void Restaurar_uma_janela_que_nao_existe_nao_faz_nada()
    {
        WindowsDesktopWindowList.Restore(nint.Zero).ShouldBeFalse();
        WindowsDesktopWindowList.Restore(0x7FFF_FFF0).ShouldBeFalse();
    }
}
