using Xunit;

namespace SunshineHelper.UiTests;

// Temporary (CI2): failures on purpose, removed before the merge.
[Collection(AppDefinition.Name)]
public class ProofCi2Tests : PicturedTest
{
    [Fact]
    public void Prova_falha_com_foto()
    {
        Assert.SkipUnless(AppFixture.Enabled, "CI only");
        Assert.Fail("CI2: failure on purpose");
    }
}

[Collection(AppDefinition.Name)]
public class ProofCi2ZHangTests : PicturedTest
{
    [Fact]
    public void Prova_trava()
    {
        Assert.SkipUnless(AppFixture.Enabled, "CI only");
        Thread.Sleep(Timeout.Infinite);
    }
}
