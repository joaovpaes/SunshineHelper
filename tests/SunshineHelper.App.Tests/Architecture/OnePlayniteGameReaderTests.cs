using System.Text.RegularExpressions;
using Shouldly;
using SunshineHelper.Infrastructure.Launcher;
using SunshineHelper.Infrastructure.Playnite;
using Xunit;

namespace SunshineHelper.App.Tests.Architecture;

/// <summary><c>playnite-game.json</c> is read in one place of the app, by one reader that everyone shares
/// (docs/adr/0069-um-so-dono-do-estado-da-sessao.md, rule 5). There were eight, of two kinds, and the two disagreed about a file
/// left behind.</summary>
public sealed partial class OnePlayniteGameReaderTests
{
    [Fact]
    public void The_app_makes_a_single_reader_and_hands_it_to_everyone() =>
        SourceCode.FilesThatMake<FilePlayniteGameReader>().ShouldBe(["AppHost.cs"]);

    [Fact]
    public void Nobody_else_opens_the_file_or_makes_sense_of_its_text()
    {
        SourceCode.FilesWith(Reading()).Distinct().ShouldBe(
        [
            "FilePlayniteGameReader.cs",
            "PlayniteGameRecord.cs", // Only says how the file is called.
            "WindowsPlayniteRestartProbe.cs", // The launch-wait gate: another program, which runs without the app.
        ]);

        SourceCode.FilesThatMake<WindowsPlayniteRestartProbe>().ShouldBe(["Program.cs"]);
    }

    [GeneratedRegex(@"PlayniteGameRecord\.(TryParse\(|FileName\b)|""playnite-game\.json""")]
    private static partial Regex Reading();
}
