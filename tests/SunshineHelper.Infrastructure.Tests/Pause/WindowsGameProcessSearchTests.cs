using System.Diagnostics;
using System.Runtime.InteropServices;
using Shouldly;
using SunshineHelper.Infrastructure.Pause;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Pause;

/// <summary>Light integration: the search only reads, so it looks at the test's own process.</summary>
// Not at the same time as the other class that shows windows: one test needs this process to have none.
[Collection("Visible windows of the test process")]
public sealed class WindowsGameProcessSearchTests
{
    private const int MissingProcessId = 0x7FFF_FFFC;

    private readonly WindowsGameProcessSearch _search = new();

    [Fact]
    public void Acha_o_proprio_processo_pelo_id()
    {
        var found = _search.Find(Environment.ProcessId);

        found.ShouldNotBeNull();
        found.Process.Id.ShouldBe(Environment.ProcessId);
        found.Elevated.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(MissingProcessId)]
    public void Id_que_nao_existe_nao_acha_nada(int id) => _search.Find(id).ShouldBeNull();

    [Fact]
    public void Acha_o_proprio_processo_pelo_nome()
    {
        string name = Process.GetCurrentProcess().ProcessName;

        _search.ByName([name]).ShouldContain(found => found.Process.Id == Environment.ProcessId);
    }

    [Fact]
    public void Nome_que_nao_roda_nao_acha_nada() => _search.ByName(["SunshineHelperNaoExiste"]).ShouldBeEmpty();

    [Fact]
    public void Pasta_sem_programa_nao_devolve_nada() =>
        _search.WindowedInFolder(@"Z:\nao\existe\nesta\maquina").ShouldBeEmpty();

    [Fact]
    public void Id_invalido_nao_tem_descendentes()
    {
        _search.WindowedDescendantsOf(0).ShouldBeEmpty();
        _search.WindowedDescendantsOf(MissingProcessId).ShouldBeEmpty();
    }

    [Fact]
    public void Um_filho_sem_janela_nao_entra_nos_descendentes()
    {
        using var child = Process.Start(new ProcessStartInfo("ping", "-n 20 127.0.0.1") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true })!;
        try
        {
            _search.WindowedDescendantsOf(Environment.ProcessId).ShouldNotContain(found => found.Process.Id == child.Id);
        }
        finally
        {
            child.Kill();
            child.WaitForExit();
        }
    }

    [Fact]
    public void Um_programa_com_janela_visivel_e_achado_pela_pasta_com_a_mesma_janela_que_o_NET_aponta()
    {
        nint window = CreateTestWindow(visible: true);
        try
        {
            nint expected = Process.GetCurrentProcess().MainWindowHandle;
            expected.ShouldNotBe(0);

            var found = _search.WindowedInFolder(OwnFolder()).Where(item => item.Process.Id == Environment.ProcessId).ToList();

            found.ShouldHaveSingleItem().Window.ShouldBe(expected);
            found[0].Elevated.ShouldBeFalse();
        }
        finally
        {
            DestroyWindow(window);
        }
    }

    [Fact]
    public void Um_programa_so_com_janela_escondida_nao_e_achado_pela_pasta()
    {
        nint window = CreateTestWindow(visible: false);
        try
        {
            Process.GetCurrentProcess().MainWindowHandle.ShouldBe(0);
            _search.WindowedInFolder(OwnFolder()).ShouldNotContain(item => item.Process.Id == Environment.ProcessId);
        }
        finally
        {
            DestroyWindow(window);
        }
    }

    [Fact]
    public void Um_programa_com_janela_e_achado_entre_os_descendentes_de_quem_o_abriu()
    {
        int parent = ParentOf(Environment.ProcessId);
        nint window = CreateTestWindow(visible: true);
        try
        {
            _search.WindowedDescendantsOf(parent).ShouldContain(item => item.Process.Id == Environment.ProcessId && item.Window != 0);
        }
        finally
        {
            DestroyWindow(window);
        }
    }

    private static string OwnFolder() => Path.GetDirectoryName(Environment.ProcessPath)!;

    /// <summary>A window far outside the monitors that takes no focus.</summary>
    private static nint CreateTestWindow(bool visible)
    {
        const uint noActivateToolWindow = 0x08000080;
        const uint popup = 0x80000000;
        const uint visibleStyle = 0x10000000;
        nint window = CreateWindowEx(noActivateToolWindow, "STATIC", null, popup | (visible ? visibleStyle : 0), -32000, -32000, 10, 10, 0, 0, 0, 0);
        window.ShouldNotBe(0);
        return window;
    }

    private static int ParentOf(int processId)
    {
        using var process = Process.GetProcessById(processId);
        NtQueryInformationProcess(process.Handle, 0, out BasicInformation information, Marshal.SizeOf<BasicInformation>(), out _).ShouldBe(0);
        return (int)information.ParentId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicInformation
    {
        public nint ExitStatus;
        public nint Peb;
        public nint Affinity;
        public nint Priority;
        public nint Id;
        public nint ParentId;
    }

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(nint process, int kind, out BasicInformation information, int length, out int returned);

    [DllImport("user32.dll", EntryPoint = "CreateWindowExW", CharSet = CharSet.Unicode)]
    private static extern nint CreateWindowEx(
        uint exStyle, string className, string? title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyWindow(nint window);
}
