using System.Text.Json;
using Shouldly;
using Xunit;

namespace SunshineHelper.App.Tests.Architecture;

/// <summary>The .NET options the app starts with (PF0, addendum 2 of docs/adr/0043-performance-como-requisito.md).</summary>
public class RuntimeOptionsTests
{
    [Fact]
    public void The_app_starts_without_tiered_pgo_to_save_memory()
    {
        // Written by the build of the app and copied beside the tests.
        string path = Path.Combine(AppContext.BaseDirectory, "SunshineHelper.runtimeconfig.json");
        using JsonDocument config = JsonDocument.Parse(File.ReadAllText(path));

        config.RootElement.GetProperty("runtimeOptions").GetProperty("configProperties")
            .TryGetProperty("System.Runtime.TieredPGO", out JsonElement value).ShouldBeTrue();
        value.GetBoolean().ShouldBeFalse();
    }
}
