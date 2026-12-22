using Shouldly;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Infrastructure.Launcher;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Launcher;

public sealed class WindowsPlayniteSafeStartTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("sh-safestart-").FullName;

    private string AppData => Directory.CreateDirectory(Path.Combine(_folder, "appdata")).FullName;

    private string ProgramFolder => Directory.CreateDirectory(Path.Combine(_folder, "program")).FullName;

    [Theory]
    [InlineData("{\"features\":{\"flags\":{\"launcher.clearPlayniteSafeStart\":true}}}", true)]
    [InlineData("{\"features\":{\"flags\":{\"launcher.clearPlayniteSafeStart\":false}}}", false)]
    [InlineData("{\"features\":{\"flags\":{\"launcher.restartOpenPlaynite\":false}}}", true)] // Not mentioned: catalog default (on since PV0).
    [InlineData("not json", false)]
    public void ReadsItsOwnSwitchAndTreatsAnUnreadableFileAsOff(string settings, bool expected)
    {
        File.WriteAllText(Path.Combine(_folder, "settings.json"), settings);

        Marker().SwitchOn().ShouldBe(expected);
    }

    [Fact]
    public void RemovesTheMarkerFromBothPlacesPlayniteKeepsIt()
    {
        string installed = Path.Combine(AppData, WindowsPlayniteSafeStart.MarkerFileName);
        string portable = Path.Combine(ProgramFolder, WindowsPlayniteSafeStart.MarkerFileName);
        File.WriteAllText(installed, "");
        File.WriteAllText(portable, "");

        Marker().Clear().ShouldBe(new SafeStartClearResult(2, null));

        File.Exists(installed).ShouldBeFalse();
        File.Exists(portable).ShouldBeFalse();
    }

    [Fact]
    public void TouchesNothingElseOfPlaynite()
    {
        string config = Path.Combine(AppData, "config.json");
        File.WriteAllText(config, "{}");

        Marker().Clear().ShouldBe(new SafeStartClearResult(0, null));

        File.Exists(config).ShouldBeTrue();
    }

    [Fact]
    public void ReportsOnlyTheKindOfErrorWhenTheMarkerIsInUse()
    {
        string installed = Path.Combine(AppData, WindowsPlayniteSafeStart.MarkerFileName);
        File.WriteAllText(installed, "");
        using (new FileStream(installed, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Marker().Clear().ShouldBe(new SafeStartClearResult(0, nameof(IOException)));
        }
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private WindowsPlayniteSafeStart Marker() =>
        new(Path.Combine(ProgramFolder, "Playnite.FullscreenApp.exe"), Path.Combine(_folder, "settings.json"), AppData);
}
