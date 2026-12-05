using Shouldly;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public class CrashTestModeTests
{
    [Theory]
    [InlineData(new string[0], CrashTestMode.None)]
    [InlineData(new[] { "--minimized" }, CrashTestMode.None)]
    [InlineData(new[] { "--crash-test", "ui" }, CrashTestMode.Ui)]
    [InlineData(new[] { "--minimized", "--CRASH-TEST", "Fatal" }, CrashTestMode.Fatal)]
    [InlineData(new[] { "--crash-test" }, CrashTestMode.None)]
    [InlineData(new[] { "--crash-test", "tudo" }, CrashTestMode.None)]
    public void Parse_le_o_modo_de_teste(string[] args, CrashTestMode expected)
    {
        CrashTestModes.Parse(args).ShouldBe(expected);
    }
}
