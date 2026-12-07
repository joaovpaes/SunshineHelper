using Shouldly;
using SunshineHelper.Infrastructure.Settings;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Settings;

public sealed class FileSettingsFileStoreTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("sh-settings-").FullName;

    [Fact]
    public async Task WritesANewFileWithoutBomAndLeavesNoTempFile()
    {
        var store = new FileSettingsFileStore();
        string path = Path.Combine(_folder, "sub", "settings.json");

        await store.WriteAllTextAtomicAsync(path, "{\"a\":\"ção\"}", CancellationToken.None);

        File.ReadAllText(path).ShouldBe("{\"a\":\"ção\"}");
        File.ReadAllBytes(path).Take(3).ShouldNotBe([0xEF, 0xBB, 0xBF]);
        File.Exists(path + ".tmp").ShouldBeFalse();
    }

    [Fact]
    public async Task ReplacesAnExistingFileAtomically()
    {
        var store = new FileSettingsFileStore();
        string path = Path.Combine(_folder, "settings.json");
        await store.WriteAllTextAtomicAsync(path, "old", CancellationToken.None);

        await store.WriteAllTextAtomicAsync(path, "new", CancellationToken.None);

        (await store.ReadAllTextAsync(path, CancellationToken.None)).ShouldBe("new");
        File.Exists(path + ".tmp").ShouldBeFalse();
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);
}
