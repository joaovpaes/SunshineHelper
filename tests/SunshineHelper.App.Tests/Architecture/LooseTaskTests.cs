using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace SunshineHelper.App.Tests.Architecture;

/// <summary>Work nobody waits for starts through <c>SafeFire</c>, which writes its failure in the log (REF4). The compiler stops
/// a task that is simply forgotten and an <c>async void</c> (VSTHRD100, 101 and 110), but takes <c>_ =</c> for a choice.</summary>
public sealed partial class LooseTaskTests
{
    [Fact]
    public void No_task_is_thrown_away() => SourceCode.FilesWith(ThrownAway()).ShouldBe(["SafeFire.cs"]);

    [Theory]
    [InlineData("_ = ExampleAsync();")]
    [InlineData("_timer.Tick += () => _ = _screen.ExampleAsync(1);")]
    [InlineData("_ = Task.Run(() => Example());")]
    [InlineData("_ = Dispatcher.InvokeAsync(Refresh);")]
    [InlineData("_ = new Example(log)\n    .RunAsync<int>(token);")]
    public void A_task_thrown_away_is_found(string code) => ThrownAway().IsMatch(code).ShouldBeTrue();

    [Theory]
    [InlineData("_ = await ExampleAsync();")]
    [InlineData("ExampleAsync().Observe(_log, \"overlay\", \"example\");")]
    [InlineData("list.Select(_ => ExampleAsync());")]
    [InlineData("_ = TakeNotices(); await ExampleAsync();")]
    [InlineData("// A task started with _ = ExampleAsync() is lost.")]
    [InlineData("_ = window != 0 && PInvoke.ShowWindowAsync(window, how);")]
    public void What_is_not_a_task_thrown_away_is_left_alone(string code) => ThrownAway().IsMatch(code).ShouldBeFalse();

    /// <summary>From <c>_ =</c> to the call that gives the task, in the same statement. Windows' own functions give no task.</summary>
    [GeneratedRegex(@"(?<!//[^\n]*)(?<![\w.])_\s*=(?![=>])((?!\bawait\b)[^;])*?(?<!PInvoke\.)\b(\w+Async|Task\.Run|StartNew)\s*(<[^;()]+>)?\(")]
    private static partial Regex ThrownAway();
}
