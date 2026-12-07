using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Diagnostics;
using SunshineHelper.Infrastructure.Diagnostics;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Diagnostics;

public sealed class SettingsSourceTests : IDisposable
{
    private static readonly DiagnosticWindow _window = new(new DateTime(2026, 12, 5, 10, 0, 0), new DateTime(2026, 12, 5, 12, 0, 0));

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "sunshinehelper-tests-" + Guid.NewGuid().ToString("n"));

    public SettingsSourceTests() => Directory.CreateDirectory(_directory);

    [Fact]
    public async Task Mostra_uma_linha_por_chave_do_primeiro_nivel_inclusive_campos_desconhecidos()
    {
        string path = Write("""{"schemaVersion":2,"language":"pt-BR","timing":{"a":1,"b":2},"futureField":true}""");

        var result = await new SettingsSource(path).CollectAsync(_window, CancellationToken.None);

        result.HasLog.ShouldBeFalse();
        result.State.ShouldContain("settings.json schemaVersion: 2");
        result.State.ShouldContain("settings.json language: \"pt-BR\"");
        result.State.ShouldContain("settings.json timing: {\"a\":1,\"b\":2}");
        result.State.ShouldContain("settings.json futureField: true");
        result.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public async Task Esconde_valores_de_chaves_secretas_em_qualquer_nivel()
    {
        string path = Write("""{"apiToken":"TOPSECRET1","nested":{"Password":"TOPSECRET2","rikey":"TOPSECRET3","keep":"ok"},"list":[{"secret":"TOPSECRET4"}]}""");

        var result = await new SettingsSource(path).CollectAsync(_window, CancellationToken.None);

        string text = string.Join('\n', result.State);
        text.ShouldNotContain("TOPSECRET");
        text.ShouldContain("settings.json apiToken: \"" + LogRedactor.SecretPlaceholder + "\"");
        text.ShouldContain("\"keep\":\"ok\"");
    }

    [Fact]
    public async Task Corta_linhas_muito_longas()
    {
        string path = Write("{\"big\":\"" + new string('x', 2000) + "\"}");

        var result = await new SettingsSource(path).CollectAsync(_window, CancellationToken.None);

        result.State.ShouldHaveSingleItem().Length.ShouldBeLessThan(400);
    }

    [Fact]
    public async Task Arquivo_ausente_ou_invalido_so_avisa()
    {
        var missing = await new SettingsSource(Path.Combine(_directory, "nada.json")).CollectAsync(_window, CancellationToken.None);
        var invalid = await new SettingsSource(Write("{not json")).CollectAsync(_window, CancellationToken.None);

        missing.State.ShouldBeEmpty();
        missing.Warnings.ShouldHaveSingleItem().ShouldContain("settings.json");
        invalid.State.ShouldBeEmpty();
        invalid.Warnings.ShouldHaveSingleItem().ShouldContain("not valid JSON");
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string Write(string content)
    {
        string path = Path.Combine(_directory, "settings.json");
        File.WriteAllText(path, content);
        return path;
    }
}
