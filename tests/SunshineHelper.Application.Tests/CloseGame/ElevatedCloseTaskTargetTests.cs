using Shouldly;
using SunshineHelper.Application.CloseGame;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

public sealed class ElevatedCloseTaskTargetTests
{
    private const string Installed = @"C:\Program Files\SunshineHelper\SunshineHelper.Elevated.exe";
    private const string Legacy = @"C:\Program Files\SunshineHelper\SunshineHelper.Trigger.exe";

    [Theory]
    [InlineData(Installed)]
    [InlineData("\"" + Installed + "\"")]
    [InlineData("  \"" + Installed + "\"  ")]
    [InlineData(@"c:\PROGRAM FILES\sunshinehelper\SunshineHelper.ELEVATED.exe")]
    public void A_copia_protegida_atual(string action)
    {
        Classify(action).ShouldBe(ElevatedCloseTaskTarget.Current);
    }

    [Theory]
    [InlineData(Legacy)]
    [InlineData("\"" + Legacy + "\"")]
    public void O_Trigger_antigo_na_pasta_protegida(string action)
    {
        Classify(action).ShouldBe(ElevatedCloseTaskTarget.Legacy);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("\"\"")]
    [InlineData("SunshineHelper.Elevated.exe")]
    [InlineData(@"C:\Users\x\Downloads\SunshineHelper.Elevated.exe")]
    [InlineData(@"C:\Program Files\SunshineHelper\SunshineHelper.Elevated.exe.bak")]
    [InlineData("C:\\Program Files\\\0\\x.exe")]
    public void Qualquer_outra_coisa(string? action)
    {
        Classify(action).ShouldBe(ElevatedCloseTaskTarget.Other);
    }

    private static ElevatedCloseTaskTarget Classify(string? action) => ElevatedCloseTaskTargets.Classify(action, Installed, Legacy);
}
