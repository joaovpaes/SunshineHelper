using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace SunshineHelper.App.Tests.Architecture;

/// <summary>A thread that sleeps does nothing else, and on the thread of a window nothing is drawn meanwhile (REF4). The app
/// waits with <c>Task.Delay</c>; the places left sleep on a thread of their own, or in the administrator program, which has no
/// window.</summary>
public sealed partial class SleepingThreadTests
{
    [Fact]
    public void Only_a_thread_without_a_window_sleeps() =>
        SourceCode.FilesWith(Sleep()).ShouldBe(["App.xaml.cs", "FileDiagnosticLog.cs", "WindowsElevatedProcessSystem.cs", "WindowsElevatedProcessSystem.cs"]);

    [GeneratedRegex(@"(?<!//[^\n]*)\bThread\.Sleep\(")]
    private static partial Regex Sleep();
}
