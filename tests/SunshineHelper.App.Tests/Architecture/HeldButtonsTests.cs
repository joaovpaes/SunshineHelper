using System.Text.RegularExpressions;
using Shouldly;
using SunshineHelper.App.Tests.Rendering;
using Xunit;

namespace SunshineHelper.App.Tests.Architecture;

/// <summary>An action that holds the overlay's buttons has to give them back even when it stops halfway: if not, not even B
/// closes the overlay (D-OVERLAY-PRESO-NO-ERRO). <c>OverlayActionWatch</c> sees to that, so each one starts through it.</summary>
public sealed partial class HeldButtonsTests
{
    private static readonly string _overlay = Path.Combine(ReferencePictures.RepositoryRoot, "src", "SunshineHelper.Application", "Overlay");

    [Fact]
    public void Every_action_that_holds_the_buttons_starts_through_the_watch()
    {
        string code = string.Join('\n', Directory.GetFiles(_overlay, "*.cs").Select(File.ReadAllText)).Replace("\r\n", "\n", StringComparison.Ordinal);

        Holding(code).ShouldContain("ApplyAsync");
        Holding(code).Where(name => !StartsThroughTheWatch(code, name)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("ExampleAsync().Observe(_log, \"overlay\", \"example\");", false)]
    [InlineData("_actions.Start(ExampleAsync, \"example\", \"Key\"); ExampleAsync().Observe(_log, \"overlay\", \"example\");", false)]
    [InlineData("_actions.Start(ExampleAsync, \"example\", \"Key\");", true)]
    [InlineData("_actions.Start(() => _tab.ExampleAsync(chosen), \"example\", \"Key\");", true)]
    public void One_that_starts_without_the_watch_is_found(string start, bool through)
    {
        string code = "    public async Task ExampleAsync()\n    {\n        _screen.Busy = true;\n    }\n\n    private void Run()\n    {\n        " + start + "\n    }\n";

        Holding(code).ShouldBe(["ExampleAsync"]);
        StartsThroughTheWatch(code, "ExampleAsync").ShouldBe(through);
    }

    private static IEnumerable<string> Holding(string code) =>
        Methods().Matches(code).Where(method => method.Value.Contains("Busy = true;", StringComparison.Ordinal)).Select(method => method.Groups["name"].Value);

    private static bool StartsThroughTheWatch(string code, string name) =>
        Regex.IsMatch(code, $@"_actions\.Start\([^;]*\b{name}\b") && !Regex.IsMatch(code, $@"\b{name}\([^;]*\)\.Observe\(");

    /// <summary>Each method that gives a task, up to the brace that closes it.</summary>
    [GeneratedRegex(@"^    \w[^\n=;]* Task (?<name>\w+)\(.*?^    \}", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex Methods();
}
