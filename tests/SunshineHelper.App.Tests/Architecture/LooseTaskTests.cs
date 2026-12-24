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

    /// <summary>An error in what a timer runs goes to nobody and ends the app.</summary>
    [Fact]
    public void No_timer_lets_an_error_out() => SourceCode.FilesWith(BareTimer()).ShouldBeEmpty();

    [Theory]
    [InlineData("_time.CreateTimer(_ => Example(), null, _delay, Timeout.InfiniteTimeSpan);", true)]
    [InlineData("_time.CreateTimer(\n    Example, null, _delay, _period);", true)]
    [InlineData("_timer = new Timer(Example, null, 0, 1);", true)]
    [InlineData("_time.CreateTimer(_ => SafeFire.Run(Example, _log, Area, \"example\"), null, _delay, _period);", false)]
    [InlineData("_timer = new DispatcherTimer();", false)]
    public void A_timer_that_lets_an_error_out_is_found(string code, bool found) => BareTimer().IsMatch(code).ShouldBe(found);

    /// <summary>A loop that lasts as long as the app is waited for only when it closes: an error that ended it is told at once
    /// by <c>SafeFire.RunLoopAsync</c>.</summary>
    [Fact]
    public void No_loop_ends_in_silence() => SourceCode.FilesWith(BareLoop()).ShouldBeEmpty();

    [Theory]
    [InlineData("_task = Task.Run(() => watcher.RunAsync(token), CancellationToken.None);", true)]
    [InlineData("_task = Task.Run(async () => await Watcher.RunAsync(token));", true)]
    [InlineData("_task = watcher.RunAsync(token);", true)]
    [InlineData("_task = SafeFire.RunLoopAsync(() => watcher.RunAsync(token), _log, \"example\", \"watch\");", false)]
    [InlineData("var outcome = await CloseGameRound.RunAsync(token);", false)]
    [InlineData("RunAsync(_running.Token).Observe(_log, \"cost\", \"cost sampling\");", false)]
    public void A_loop_that_would_end_in_silence_is_found(string code, bool found) => BareLoop().IsMatch(code).ShouldBe(found);

    [GeneratedRegex(@"(?<!//[^\n]*)(\.CreateTimer|\bnew\s+(System\.Threading\.)?Timer)\((?!\s*_ => SafeFire\.Run\()")]
    private static partial Regex BareTimer();

    /// <summary>A loop kept in a field, whether or not it goes to another thread first.</summary>
    [GeneratedRegex(@"(?<!//[^\n]*)_\w+\s*=\s*(Task\.Run\((async\s*)?\(\)\s*=>\s*(await\s+)?)?\w+\.RunAsync\(")]
    private static partial Regex BareLoop();

    /// <summary>From <c>_ =</c> to the call that gives the task, in the same statement. Windows' own functions give no task.</summary>
    [GeneratedRegex(@"(?<!//[^\n]*)(?<![\w.])_\s*=(?![=>])((?!\bawait\b)[^;])*?(?<!PInvoke\.)\b(\w+Async|Task\.Run|StartNew)\s*(<[^;()]+>)?\(")]
    private static partial Regex ThrownAway();
}
