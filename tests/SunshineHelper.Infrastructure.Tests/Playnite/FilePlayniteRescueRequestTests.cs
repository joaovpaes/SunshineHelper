using Shouldly;
using SunshineHelper.Infrastructure.Playnite;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Playnite;

public sealed class FilePlayniteRescueRequestTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-rescue-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private string File_ => Path.Combine(_folder, FilePlayniteRescueRequest.FileName);

    private FilePlayniteRescueRequest New() => new(File_);

    [Fact]
    public void Sem_arquivo_nao_ha_pedido()
    {
        Directory.CreateDirectory(_folder);

        New().Take().ShouldBeNull();
    }

    [Fact]
    public void Le_o_horario_e_apaga_o_arquivo()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(File_, "{\"schemaVersion\":1,\"at\":\"2026-12-11T16:00:00.0000000Z\"}");

        New().Take().ShouldBe(new DateTimeOffset(2026, 12, 11, 16, 0, 0, TimeSpan.Zero));

        File.Exists(File_).ShouldBeFalse();
    }

    [Theory]
    [InlineData("{\"schemaVersion\":2,\"at\":\"2026-12-11T16:00:00Z\"}")]
    [InlineData("{\"schemaVersion\":1}")]
    [InlineData("{\"schemaVersion\":1,\"at\":\"ontem\"}")]
    [InlineData("não é json")]
    [InlineData("[1]")]
    public void Conteudo_que_o_app_nao_entende_nao_e_pedido_mas_o_arquivo_some(string content)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(File_, content);

        New().Take().ShouldBeNull();

        File.Exists(File_).ShouldBeFalse();
    }

    [Fact]
    public void Arquivo_grande_demais_nao_e_lido()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(File_, "{\"schemaVersion\":1,\"at\":\"2026-12-11T16:00:00Z\",\"x\":\"" + new string('a', 2000) + "\"}");

        New().Take().ShouldBeNull();

        File.Exists(File_).ShouldBeFalse();
    }

    [Fact]
    public async Task Vigia_avisa_quando_o_arquivo_aparece()
    {
        Directory.CreateDirectory(_folder);
        var signal = new TaskCompletionSource();
        using IDisposable watch = New().Watch(() => signal.TrySetResult());

        File.WriteAllText(File_, "{\"schemaVersion\":1,\"at\":\"2026-12-11T16:00:00Z\"}");

        await signal.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
    }
}
