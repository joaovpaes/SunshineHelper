using System.Diagnostics;
using Shouldly;
using SunshineHelper.Infrastructure.Launcher;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Launcher;

public sealed class WindowsPlayniteRestartProbeTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("sh-restartprobe-").FullName;

    [Theory]
    [InlineData("{\"features\":{\"flags\":{\"launcher.restartOpenPlaynite\":true}}}", true)]
    [InlineData("{\"features\":{\"flags\":{\"launcher.restartOpenPlaynite\":false}}}", false)]
    [InlineData("{\"features\":{\"flags\":{}}}", true)]
    [InlineData("{\"schemaVersion\":2}", true)]
    [InlineData("[]", false)]
    [InlineData("not json", false)]
    public void ReadsTheSwitchAndTreatsAnythingElseAsOff(string settings, bool expected)
    {
        File.WriteAllText(Path.Combine(_folder, "settings.json"), settings);

        Probe().SwitchOn().ShouldBe(expected);
    }

    [Theory]
    [InlineData("{\"features\":{\"flags\":{}}}", true)]
    [InlineData("{\"schemaVersion\":2}", true)]
    [InlineData("{\"features\":{\"flags\":{\"launcher.restartDesktopPlaynite\":false}}}", false)]
    [InlineData("not json", false)]
    public void WindowModeSwitchTakesTheCatalogDefaultWhenTheFileDoesNotMentionIt(string settings, bool expected)
    {
        File.WriteAllText(Path.Combine(_folder, "settings.json"), settings);

        Probe().DesktopSwitchOn().ShouldBe(expected);
    }

    [Fact]
    public void ASettingsFileThatDoesNotExistIsOff()
    {
        Probe().SwitchOn().ShouldBeFalse();
    }

    [Fact]
    public void NoGameWhenTheRecordIsMissing()
    {
        Probe().GameRunning().ShouldBeFalse();
    }

    [Fact]
    public void AGameRunsWhileItsProcessExists()
    {
        using Process own = Process.GetCurrentProcess();
        WriteRecord(own.Id);

        Probe().GameRunning().ShouldBeTrue();
    }

    [Fact]
    public void NoGameWhenTheRecordedProcessIsGone()
    {
        using Process gone = Process.Start(new ProcessStartInfo("cmd.exe", "/c exit") { CreateNoWindow = true })!;
        gone.WaitForExit();
        WriteRecord(gone.Id);

        Probe().GameRunning().ShouldBeFalse();
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private WindowsPlayniteRestartProbe Probe() =>
        new("Playnite.FullscreenApp.exe", Path.Combine(_folder, "settings.json"), Path.Combine(_folder, "playnite-game.json"), Path.Combine(_folder, "mark.txt"));

    private void WriteRecord(int processId) =>
        File.WriteAllText(
            Path.Combine(_folder, "playnite-game.json"),
            $"{{\"schemaVersion\":1,\"name\":\"Game\",\"processId\":{processId},\"installDirectory\":\"C:\\\\g\",\"startedAt\":\"2026-12-06T10:00:00Z\"}}");
}
