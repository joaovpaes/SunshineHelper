using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace SunshineHelper.App.Tests.Architecture;

/// <summary>What is on screen during a stream ticks with <c>StreamTimer</c>: a timer with no priority may stop for 1 s
/// over Playnite (D-OVERLAY-TRANCO-PLAYNITE). The ones left are of the app's own window and of the tray icon.</summary>
public sealed partial class StreamTimerPlacesTests
{
    [Fact]
    public void Only_the_app_window_and_the_tray_icon_make_a_timer_of_their_own() =>
        SourceCode.FilesWith(OwnTimer()).ShouldBe(["App.xaml.cs", "MainWindow.Controller.cs", "MainWindow.ProfileCombos.cs", "MainWindow.xaml.cs"]);

    [GeneratedRegex(@"\bnew DispatcherTimer\b|\bDispatcherTimer\??\s+\w+\s*=\s*new\(")]
    private static partial Regex OwnTimer();
}
