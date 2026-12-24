using System.Text.RegularExpressions;
using Shouldly;
using SunshineHelper.App.Tests.Rendering;
using Xunit;

namespace SunshineHelper.App.Tests.Architecture;

/// <summary>What the app knows about the stream in progress has one owner (docs/adr/0069-um-so-dono-do-estado-da-sessao.md). A
/// second one would answer the same question differently, and nothing else would notice.</summary>
public sealed partial class OneLiveSessionTests
{
    [Fact]
    public void The_app_makes_a_single_owner_and_hands_it_to_everyone()
    {
        string source = Path.Combine(ReferencePictures.RepositoryRoot, "src");
        string[] makers =
        [
            .. Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories)
                .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                .SelectMany(path => Making().Matches(File.ReadAllText(path)).Select(_ => Path.GetFileName(path))),
        ];

        makers.ShouldBe(["AppHost.cs"]);
    }

    [GeneratedRegex(@"new LiveSessionOwner\(|\bLiveSessionOwner\??\s+\w+\s*=\s*new\(")]
    private static partial Regex Making();
}
