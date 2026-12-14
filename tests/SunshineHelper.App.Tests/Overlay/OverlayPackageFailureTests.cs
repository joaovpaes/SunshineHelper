using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>A failure is told in plain words; the text of the exception goes to the log only
/// (docs/regras/mensagens-ao-usuario.md).</summary>
public sealed class OverlayPackageFailureTests : OverlayHostTest
{
    [Fact]
    public void A_package_that_fails_tells_the_cause_and_not_the_exception()
    {
        Desktop.Texts["Overlay.Package.Failed"] = "failed: {0}";
        OpenReady();

        Choose(OverlayItem.Package);

        SpinWait.SpinUntil(() => Logged("package from the overlay failed"), TimeSpan.FromSeconds(5)).ShouldBeTrue();
        Step();
        Host.Probe.Note.ShouldBe("failed: " + FailureCause.Unknown);
    }
}
