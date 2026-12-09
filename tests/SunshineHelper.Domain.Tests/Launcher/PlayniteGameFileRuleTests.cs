using Shouldly;
using SunshineHelper.Domain.Launcher;
using Xunit;

namespace SunshineHelper.Domain.Tests.Launcher;

public sealed class PlayniteGameFileRuleTests
{
    private static readonly DateTimeOffset _written = new(2026, 12, 8, 22, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TheFileCountsWhenThePlayniteThatWroteItStillRuns()
    {
        PlayniteGameFileRule.Decide(fileExists: true, _written, [_written.AddMinutes(-10)])
            .ShouldBe(PlayniteGameFileState.GameOpen);
    }

    [Fact]
    public void AFileOlderThanEveryRunningPlayniteIsLeftOver()
    {
        // D-MUDO-ARQUIVO-VELHO (F-9): Playnite closed before the game, then opened again for the next stream.
        PlayniteGameFileRule.Decide(fileExists: true, _written, [_written.AddMinutes(5)])
            .ShouldBe(PlayniteGameFileState.LeftOver);
    }

    [Fact]
    public void AFileWithNoPlayniteRunningIsLeftOver()
    {
        PlayniteGameFileRule.Decide(fileExists: true, _written, [])
            .ShouldBe(PlayniteGameFileState.LeftOver);
    }

    [Fact]
    public void OnePlayniteOpenSinceBeforeTheFileIsEnough()
    {
        PlayniteGameFileRule.Decide(fileExists: true, _written, [_written.AddMinutes(5), _written.AddHours(-1)])
            .ShouldBe(PlayniteGameFileState.GameOpen);
    }

    [Fact]
    public void NoFileMeansNoGame()
    {
        PlayniteGameFileRule.Decide(fileExists: false, _written, [_written.AddMinutes(-10)])
            .ShouldBe(PlayniteGameFileState.NoGame);
    }
}
