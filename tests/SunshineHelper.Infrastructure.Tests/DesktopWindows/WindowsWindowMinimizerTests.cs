using System.Runtime.InteropServices;
using Shouldly;
using SunshineHelper.Infrastructure.DesktopWindows;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.DesktopWindows;

/// <summary>CE5 (docs/adr/0070-modo-desktop-para-corrigir-erros.md): real windows of the test itself, away from the screen and
/// without taking the focus.</summary>
[Collection("Visible windows of the test process")]
public sealed class WindowsWindowMinimizerTests
{
    private const uint PopupVisible = 0x90000000;
    private const uint NoActivateToolWindow = 0x08000080;
    private const uint RemoveMessage = 1;
    private const int Hide = 0;

    [Fact]
    public async Task Minimiza_a_janela_que_responde()
    {
        using var window = new TestWindow(answers: true);

        (await new WindowsWindowMinimizer().MinimizeAsync(window.Handle, TestContext.Current.CancellationToken)).ShouldBeTrue();

        IsIconic(window.Handle).ShouldBeTrue();
    }

    // What a frozen program looks like to who asks.
    [Fact]
    public async Task Janela_que_nao_responde_nao_prende_o_app()
    {
        using var window = new TestWindow(answers: false);

        (await new WindowsWindowMinimizer(TimeSpan.FromMilliseconds(120)).MinimizeAsync(window.Handle, TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact]
    public async Task Janela_que_sumiu_ou_esta_escondida_ja_nao_cobre_nada()
    {
        using var window = new TestWindow(answers: true);
        _ = ShowWindow(window.Handle, Hide);
        var minimizer = new WindowsWindowMinimizer();

        (await minimizer.MinimizeAsync(window.Handle, TestContext.Current.CancellationToken)).ShouldBeTrue();
        (await minimizer.MinimizeAsync(0x7FFF_FFF0, TestContext.Current.CancellationToken)).ShouldBeTrue();
        IsIconic(window.Handle).ShouldBeFalse();
    }

    /// <summary>A small window on a thread of its own, which answers Windows or not.</summary>
    private sealed class TestWindow : IDisposable
    {
        private readonly ManualResetEventSlim _done = new();
        private readonly Thread _thread;

        public TestWindow(bool answers)
        {
            using var ready = new ManualResetEventSlim();
            _thread = new Thread(() =>
            {
                Handle = CreateWindowEx(NoActivateToolWindow, "Static", "minimizer test", PopupVisible, -5000, -5000, 80, 40, 0, 0, 0, 0);
                ready.Set();
                while (!_done.Wait(5))
                {
                    while (answers && PeekMessage(out Message message, 0, 0, 0, RemoveMessage))
                    {
                        _ = DispatchMessage(ref message);
                    }
                }

                _ = DestroyWindow(Handle);
            })
            { IsBackground = true };
            _thread.Start();
            ready.Wait();
            Handle.ShouldNotBe(0);
        }

        public nint Handle { get; private set; }

        public void Dispose()
        {
            _done.Set();
            _thread.Join();
            _done.Dispose();
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Message
    {
        public nint Window;
        public uint Id;
        public nuint WParam;
        public nint LParam;
        public uint Time;
        public int X;
        public int Y;
        public uint Private;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateWindowExW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint CreateWindowEx(uint exStyle, string className, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);

    [DllImport("user32.dll", EntryPoint = "PeekMessageW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PeekMessage(out Message message, nint window, uint first, uint last, uint remove);

    [DllImport("user32.dll", EntryPoint = "DispatchMessageW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint DispatchMessage(ref Message message);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyWindow(nint window);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(nint window, int command);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(nint window);
}
