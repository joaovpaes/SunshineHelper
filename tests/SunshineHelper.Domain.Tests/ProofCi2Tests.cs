using Xunit;

namespace SunshineHelper.Domain.Tests;

// Temporary (CI2): a stuck test on purpose, removed before the merge.
public class ProofCi2Tests
{
    [Fact]
    public void Prova_trava_no_linux()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Linux job only");
        Thread.Sleep(Timeout.Infinite);
    }
}
