using System.Runtime.InteropServices;
using Shouldly;
using SunshineHelper.Infrastructure.Playnite;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Playnite;

/// <summary>
/// Real hidden windows on the test thread: a message sent to a window of the calling thread reaches its procedure
/// before the send returns, so no message loop is needed.
/// </summary>
public sealed class WindowsPlayniteActivationTests
{
    private const uint ActivateAppMessage = 0x001C;
    private const int WindowProcedureIndex = -4;

    private delegate nint WindowProcedure(nint window, uint message, nint wParam, nint lParam);

    [Fact]
    public void Sem_janela_nada_e_enviado()
    {
        new WindowsPlayniteActivation().Activate(0).ShouldBeFalse();
    }

    [Fact]
    public void Todas_as_janelas_da_thread_recebem_o_aviso_de_app_ativo()
    {
        var received = new List<(nint Window, nint Active)>();
        WindowProcedure procedure = (window, message, wParam, lParam) =>
        {
            if (message == ActivateAppMessage)
            {
                received.Add((window, wParam));
            }

            return DefWindowProc(window, message, wParam, lParam);
        };
        nint onScreen = CreateHiddenWindow(procedure);
        nint helper = CreateHiddenWindow(procedure);
        try
        {
            new WindowsPlayniteActivation().Activate(onScreen).ShouldBeTrue();

            received.ShouldContain((onScreen, (nint)1));
            received.ShouldContain((helper, (nint)1));
        }
        finally
        {
            DestroyWindow(onScreen);
            DestroyWindow(helper);
            GC.KeepAlive(procedure);
        }
    }

    [Fact]
    public void Todas_as_janelas_da_thread_recebem_o_aviso_de_app_inativo()
    {
        var received = new List<(nint Window, nint Active)>();
        WindowProcedure procedure = (window, message, wParam, lParam) =>
        {
            if (message == ActivateAppMessage)
            {
                received.Add((window, wParam));
            }

            return DefWindowProc(window, message, wParam, lParam);
        };
        nint onScreen = CreateHiddenWindow(procedure);
        nint helper = CreateHiddenWindow(procedure);
        try
        {
            new WindowsPlayniteActivation().Deactivate(onScreen).ShouldBeTrue();

            received.ShouldContain((onScreen, (nint)0));
            received.ShouldContain((helper, (nint)0));
            received.ShouldNotContain(r => r.Active != 0);
        }
        finally
        {
            DestroyWindow(onScreen);
            DestroyWindow(helper);
            GC.KeepAlive(procedure);
        }
    }

    private static nint CreateHiddenWindow(WindowProcedure procedure)
    {
        nint window = CreateWindowEx(0, "STATIC", null, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        window.ShouldNotBe(0);
        SetWindowLongPtr(window, WindowProcedureIndex, Marshal.GetFunctionPointerForDelegate(procedure));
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

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern nint SetWindowLongPtr(nint window, int index, nint value);

    [DllImport("user32.dll", EntryPoint = "DefWindowProcW")]
    private static extern nint DefWindowProc(nint window, uint message, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyWindow(nint window);
}
