using System.Diagnostics;
using Shouldly;
using SunshineHelper.Infrastructure.Pause;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Pause;

/// <summary>Light integration: the search only reads, so it looks at the test's own process.</summary>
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
}
