using System.Runtime.InteropServices;
using Shouldly;
using SunshineHelper.Infrastructure.Transitions;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Transitions;

/// <summary>Real hidden windows of the test itself: the styles and the order are read back from Windows.</summary>
public sealed class ClickThroughWindowTests : IDisposable
{
    private const int ExtendedStyleIndex = -20;
    private const int TopmostStyle = 0x00000008;
    private const int LayeredStyle = 0x00080000;
    private const int ClickThroughStyle = 0x00000020;
    private const int NoActivateStyle = 0x08000000;
    private const uint PopupStyle = 0x80000000;
    private const uint NextWindow = 2;

    private readonly List<nint> _windows = [];

    [Fact]
    public void A_cortina_deixa_o_mouse_passar_e_nao_pega_o_foco()
    {
        nint window = CreateHiddenWindow();
        ClickThroughWindow.IsApplied(window).ShouldBeFalse();

        ClickThroughWindow.Apply(window);

        ClickThroughWindow.IsApplied(window).ShouldBeTrue();
    }

    [Fact]
    public void Na_saida_a_cortina_recebe_o_mouse_e_continua_sem_pegar_o_foco()
    {
        nint window = CreateHiddenWindow();
        ClickThroughWindow.Apply(window);

        ClickThroughWindow.CatchMouse(window, on: true);

        int style = GetWindowLong(window, ExtendedStyleIndex);
        (style & ClickThroughStyle).ShouldBe(0);
        (style & NoActivateStyle).ShouldBe(NoActivateStyle);
        (style & LayeredStyle).ShouldBe(LayeredStyle);
    }

    [Fact]
    public void Depois_da_saida_o_mouse_volta_a_passar()
    {
        nint window = CreateHiddenWindow();
        ClickThroughWindow.Apply(window);
        ClickThroughWindow.CatchMouse(window, on: true);

        ClickThroughWindow.CatchMouse(window, on: false);

        ClickThroughWindow.IsApplied(window).ShouldBeTrue();
    }

    [Fact]
    public void A_cortina_volta_para_cima_de_outra_janela_sempre_visivel()
    {
        // Born on top, like the real curtain (CurtainRenderingTests). Windows sometimes ignores HWND_TOPMOST on a hidden
        // window born without the style: only a window it owns gets it, and later calls change nothing.
        nint curtain = CreateHiddenWindow(TopmostStyle);
        nint notice = CreateHiddenWindow(TopmostStyle);
        ClickThroughWindow.Raise(curtain);
        ClickThroughWindow.Raise(notice);
        IsAbove(notice, curtain).ShouldBeTrue();

        ClickThroughWindow.Raise(curtain);

        IsAbove(curtain, notice).ShouldBeTrue();
    }

    [Fact]
    public void A_previa_so_ganha_o_esmaecer()
    {
        nint window = CreateHiddenWindow();

        ClickThroughWindow.ApplyFadeOnly(window);

        int style = GetWindowLong(window, ExtendedStyleIndex);
        (style & LayeredStyle).ShouldBe(LayeredStyle);
        (style & ClickThroughStyle).ShouldBe(0);
    }

    public void Dispose()
    {
        foreach (nint window in _windows)
        {
            DestroyWindow(window);
        }
    }

    private static bool IsAbove(nint upper, nint lower)
    {
        for (nint window = GetWindow(upper, NextWindow); window != 0; window = GetWindow(window, NextWindow))
        {
            if (window == lower)
            {
                return true;
            }
        }

        return false;
    }

    private nint CreateHiddenWindow(uint extendedStyle = 0)
    {
        nint window = CreateWindowEx(extendedStyle, "STATIC", null, PopupStyle, 0, 0, 1, 1, 0, 0, 0, 0);
        window.ShouldNotBe(0);
        _windows.Add(window);
        return window;
    }

    [DllImport("user32.dll", EntryPoint = "CreateWindowExW", CharSet = CharSet.Unicode)]
    private static extern nint CreateWindowEx(
        uint extendedStyle,
        string className,
        string? windowName,
        uint style,
        int x,
        int y,
        int width,
        int height,
        nint parent,
        nint menu,
        nint instance,
        nint parameter);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint window, int index);

    [DllImport("user32.dll")]
    private static extern nint GetWindow(nint window, uint command);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyWindow(nint window);
}
