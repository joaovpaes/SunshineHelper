using System.Text.RegularExpressions;
using SunshineHelper.App.Tests.Rendering;

namespace SunshineHelper.App.Tests.Architecture;

/// <summary>The code of every program of the repository as text, for the rules that the compiler does not check.</summary>
internal static class SourceCode
{
    /// <summary>The name of the file of each place that makes a <typeparamref name="T"/>, in order.</summary>
    public static string[] FilesThatMake<T>() =>
        FilesWith(new Regex($@"\bnew\s+([\w.:]+\.)?{typeof(T).Name}\(|\b{typeof(T).Name}\??\s+\w+\s*=\s*new\("));

    /// <summary>The name of the file of each match, in order.</summary>
    public static string[] FilesWith(Regex what) =>
    [
        .. Directory.EnumerateFiles(Path.Combine(ReferencePictures.RepositoryRoot, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(path => what.Matches(File.ReadAllText(path)).Select(_ => Path.GetFileName(path)))
            .Order(StringComparer.Ordinal),
    ];
}
