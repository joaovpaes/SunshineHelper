using System.Text.Json.Nodes;
using Shouldly;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Domain.Tests.Settings;

public class SettingsJsonMergeTests
{
    [Fact]
    public void Campo_desconhecido_na_raiz_e_mantido()
    {
        var existing = JsonNode.Parse("""{ "a": 1, "futuro": { "x": true } }""")!.AsObject();
        var updated = JsonNode.Parse("""{ "a": 2 }""")!.AsObject();

        var result = SettingsJsonMerge.PreserveUnknown(existing, updated);

        result["a"]!.GetValue<int>().ShouldBe(2);
        result["futuro"]!["x"]!.GetValue<bool>().ShouldBeTrue();
    }

    [Fact]
    public void Campo_desconhecido_aninhado_e_mantido_e_o_valor_novo_vence()
    {
        var existing = JsonNode.Parse("""{ "controller": { "overlay": { "k": 1, "extra": "z" } } }""")!.AsObject();
        var updated = JsonNode.Parse("""{ "controller": { "overlay": { "k": 5 } } }""")!.AsObject();

        var result = SettingsJsonMerge.PreserveUnknown(existing, updated);

        result["controller"]!["overlay"]!["k"]!.GetValue<int>().ShouldBe(5);
        result["controller"]!["overlay"]!["extra"]!.GetValue<string>().ShouldBe("z");
    }

    [Fact]
    public void Listas_vem_so_do_documento_novo()
    {
        var existing = JsonNode.Parse("""{ "profiles": [ { "id": "a", "extra": 1 } ] }""")!.AsObject();
        var updated = JsonNode.Parse("""{ "profiles": [] }""")!.AsObject();

        var result = SettingsJsonMerge.PreserveUnknown(existing, updated);

        result["profiles"]!.AsArray().Count.ShouldBe(0);
    }

    [Fact]
    public void Nao_altera_os_documentos_de_entrada()
    {
        var existing = JsonNode.Parse("""{ "futuro": 1 }""")!.AsObject();
        var updated = JsonNode.Parse("""{ "a": 2 }""")!.AsObject();

        _ = SettingsJsonMerge.PreserveUnknown(existing, updated);

        updated.ContainsKey("futuro").ShouldBeFalse();
        existing.ContainsKey("a").ShouldBeFalse();
    }
}
