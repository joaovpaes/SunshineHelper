using Shouldly;
using SunshineHelper.Infrastructure.Playnite;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Playnite;

/// <summary>E12c: the request file the Playnite extension watches; its name is the extension's
/// (<c>BridgeFiles.SessionFileName</c>).</summary>
public sealed class FilePlayniteSessionRequestTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-session-req-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private string RequestPath => Path.Combine(_folder, FilePlayniteSessionRequest.FileName);

    [Fact]
    public void Escreve_e_apaga_o_pedido()
    {
        var request = new FilePlayniteSessionRequest(RequestPath);

        request.Write().ShouldBeTrue();
        File.Exists(RequestPath).ShouldBeTrue();
        File.ReadAllText(RequestPath).ShouldStartWith("{\"schemaVersion\":1,");
        File.Exists(RequestPath + ".tmp").ShouldBeFalse();

        request.Delete().ShouldBeTrue();
        File.Exists(RequestPath).ShouldBeFalse();
    }

    [Fact]
    public void Apagar_sem_pedido_e_sem_pasta_da_certo() =>
        new FilePlayniteSessionRequest(RequestPath).Delete().ShouldBeTrue();

    [Fact]
    public void Nome_e_o_que_a_extensao_vigia() => FilePlayniteSessionRequest.FileName.ShouldBe("playnite-session.json");
}
