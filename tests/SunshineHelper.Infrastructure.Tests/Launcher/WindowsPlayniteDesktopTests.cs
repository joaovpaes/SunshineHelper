using Shouldly;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Infrastructure.Launcher;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Launcher;

public sealed class WindowsPlayniteDesktopTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("sh-playnitedesktop-").FullName;

    private string MarkPath => Path.Combine(_folder, "state", "mark.txt");

    [Fact]
    public void ReadsTheMarkTheGateWroteAndForgetsIt()
    {
        var gate = new WindowsPlayniteRestartProbe(
            Path.Combine(_folder, "Playnite.FullscreenApp.exe"), "settings.json", "game.json", MarkPath);

        gate.MarkDesktopClosed().ShouldBeNull();
        var desktop = new WindowsPlayniteDesktop(MarkPath);

        desktop.ReadMark().ShouldBe(new PlayniteDesktopMark(Path.Combine(_folder, "Playnite.DesktopApp.exe"), FromThisBoot: true));
        desktop.DeleteMark();
        desktop.ReadMark().ShouldBeNull();
    }

    [Fact]
    public void AMarkOlderThanTheLastStartOfThePcIsNotFromThisBoot()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(MarkPath)!);
        File.WriteAllText(MarkPath, "x");
        File.SetLastWriteTimeUtc(MarkPath, new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        new WindowsPlayniteDesktop(MarkPath).ReadMark()!.FromThisBoot.ShouldBeFalse();
    }

    [Theory]
    [InlineData("other.exe")]
    [InlineData("Playnite.DesktopApp.exe")]
    public void StartsNothingButAnExistingDesktopPlaynite(string file)
    {
        if (file == "other.exe")
        {
            File.WriteAllText(Path.Combine(_folder, file), "x");
        }

        new WindowsPlayniteDesktop(MarkPath).Start(Path.Combine(_folder, file)).ShouldBe(nameof(FileNotFoundException));
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);
}
