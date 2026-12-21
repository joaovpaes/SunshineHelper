using System.Text.Json;
using Shouldly;
using SunshineHelper.App.Tests.Rendering;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>
/// UX3, L4 (ADR 0048): each task of docs/design/tarefas.yml is walked with its own button presses
/// over the overlay, must reach its end, and must not cost more actions than the file allows.
/// </summary>
public sealed class OverlayTaskTests : OverlayHostTest
{
    private static readonly string _file = Path.Combine(ReferencePictures.RepositoryRoot, "docs", "design", "tarefas.yml");

    private sealed record UxTask(string Id, int Max, string[] Steps);

    private static List<UxTask> Read()
    {
        string json = string.Join('\n', File.ReadAllLines(_file).Where(line => !line.StartsWith('#')));
        return JsonSerializer.Deserialize<List<UxTask>>(json, JsonSerializerOptions.Web)!;
    }

    [Theory]
    [InlineData("back-to-game")]
    [InlineData("switch-profile")]
    [InlineData("restore-now")]
    [InlineData("save-to-profile")]
    [InlineData("create-profile")]
    public void The_task_ends_within_its_actions(string id)
    {
        UxTask task = Read().Single(t => t.Id == id);
        task.Steps.Length.ShouldBeLessThanOrEqualTo(task.Max);

        Start(fpsLimit: id == "save-to-profile" ? 60 : null, createProfile: id == "create-profile", clientName: id == "create-profile" ? "Fire TV" : "Sala");
        Host.Open();
        Step();
        Journal.Clear();

        foreach (string step in task.Steps)
        {
            Press(Enum.Parse<GamepadButtons>(step));
        }

        switch (id)
        {
            case "back-to-game":
                Host.IsOpen.ShouldBeFalse();
                break;
            case "switch-profile":
                Journal.ShouldContain("app:change:quarto");
                break;
            case "restore-now":
                Journal.ShouldContain("app:restore");
                break;
            case "create-profile":
                Journal.ShouldContain("app:change:fire-tv");
                break;
            default:
                Services.Settings.Current.Profiles[0].Display.FpsLimit
                    .ShouldBe(new ProfileValue<int> { Mode = ProfileValueMode.Fixed, FixedValue = 60 });
                break;
        }
    }

    [Fact]
    public void Every_task_of_the_file_is_checked()
    {
        string[] checkedIds = [.. typeof(OverlayTaskTests)
            .GetMethod(nameof(The_task_ends_within_its_actions))!
            .GetCustomAttributesData()
            .Where(a => a.AttributeType == typeof(InlineDataAttribute))
            .Select(a => (string)((IReadOnlyCollection<System.Reflection.CustomAttributeTypedArgument>)a.ConstructorArguments[0].Value!).First().Value!)];

        Read().Select(t => t.Id).ShouldBe(checkedIds, ignoreOrder: true);
    }
}
