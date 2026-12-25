using Shouldly;
using SunshineHelper.Application.Launcher;
using Xunit;

namespace SunshineHelper.Application.Tests.Launcher;

public sealed class StreamGroupFileTests
{
    [Fact]
    public void What_the_gate_writes_the_app_reads() => StreamGroupFile.Parse(StreamGroupFile.Format([5604, 27856])).ShouldBe([5604, 27856]);

    [Theory]
    [InlineData("")]
    [InlineData("abc\n-4\n0\n1.5\n99999999999")]
    public void A_line_that_is_not_an_id_is_skipped(string text) => StreamGroupFile.Parse(text).ShouldBeEmpty();
}
