using Shouldly;
using SunshineHelper.Infrastructure.Fps;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Fps;

/// <summary>Only a task that runs the installed RTSS is ever started (E27b).</summary>
public sealed class RtssStartTaskTests
{
    [Theory]
    [InlineData(@"C:\Apps\RTSS\RTSS.exe", @"C:\Apps\RTSS", true)]
    [InlineData("\"C:\\apps\\rtss\\rtss.exe\"", @"C:\Apps\RTSS\", true)]
    [InlineData(@"C:\Apps\Other\RTSS.exe", @"C:\Apps\RTSS", false)]
    [InlineData(@"C:\Apps\RTSS\other.exe", @"C:\Apps\RTSS", false)]
    [InlineData(null, @"C:\Apps\RTSS", false)]
    [InlineData(@"C:\Apps\RTSS\RTSS.exe", null, false)]
    public void The_program_must_be_the_installed_RTSS(string? action, string? directory, bool expected) =>
        RtssStartTask.IsRtss(action, directory).ShouldBe(expected);
}
