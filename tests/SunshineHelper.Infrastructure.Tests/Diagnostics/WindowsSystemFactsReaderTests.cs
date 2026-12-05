using Shouldly;
using SunshineHelper.Infrastructure.Diagnostics;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Diagnostics;

public sealed class WindowsSystemFactsReaderTests
{
    [Fact]
    public void Processes_acha_o_proprio_processo_como_usuario_comum()
    {
        using var current = System.Diagnostics.Process.GetCurrentProcess();

        var found = new WindowsSystemFactsReader().Processes([current.ProcessName]).ShouldNotBeNull();

        found.ShouldContain(process => process.Id == current.Id && !process.Elevated);
    }

    [Fact]
    public void Versoes_de_arquivo_ausente_sao_nulas()
    {
        InstalledVersions.OfFile(null).ShouldBeNull();
        InstalledVersions.OfFile(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("n"))).ShouldBeNull();
        InstalledVersions.Read(null).Select(version => version.Program).ShouldBe([".NET", "Sunshine", "RTSS"]);
    }
}
