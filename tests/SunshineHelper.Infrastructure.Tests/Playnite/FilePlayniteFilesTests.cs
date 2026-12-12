using Shouldly;
using SunshineHelper.Infrastructure.Playnite;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Playnite;

/// <summary>E12a: the C# extension's DLL is locked while Playnite runs; an update must then change nothing.</summary>
public sealed class FilePlayniteFilesTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("sh-playnitefiles-").FullName;
    private readonly FilePlayniteFiles _files = new();

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Source => Path.Combine(_root, "source");

    private string Target => Path.Combine(_root, "Extensions", "Bridge");

    private static void Make(string folder, string version)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "extension.yaml"), "Version: " + version);
        File.WriteAllText(Path.Combine(folder, "Bridge.dll"), version);
    }

    [Fact]
    public void Replace_installs_the_new_copy_and_leaves_nothing_aside()
    {
        Make(Source, "2");
        Make(Target, "1");

        _files.ReplaceDirectory(Source, Target);

        File.ReadAllText(Path.Combine(Target, "extension.yaml")).ShouldBe("Version: 2");
        Directory.Exists(Target + ".old").ShouldBeFalse();
    }

    [Fact]
    public void Replace_with_a_file_in_use_throws_and_keeps_the_old_copy_whole()
    {
        Make(Source, "2");
        Make(Target, "1");

        using (new FileStream(Path.Combine(Target, "Bridge.dll"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Should.Throw<IOException>(() => _files.ReplaceDirectory(Source, Target));
        }

        File.ReadAllText(Path.Combine(Target, "extension.yaml")).ShouldBe("Version: 1");
        File.ReadAllText(Path.Combine(Target, "Bridge.dll")).ShouldBe("1");
        Directory.Exists(Target + ".old").ShouldBeFalse();
    }

    [Fact]
    public void Delete_with_a_file_in_use_throws_and_keeps_the_folder_whole()
    {
        Make(Target, "1");

        using (new FileStream(Path.Combine(Target, "Bridge.dll"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Should.Throw<IOException>(() => _files.DeleteDirectory(Target));
        }

        File.Exists(Path.Combine(Target, "extension.yaml")).ShouldBeTrue();
    }

    [Fact]
    public void Delete_removes_the_folder()
    {
        Make(Target, "1");

        _files.DeleteDirectory(Target);

        Directory.Exists(Target).ShouldBeFalse();
        Directory.Exists(Target + ".old").ShouldBeFalse();
    }
}
