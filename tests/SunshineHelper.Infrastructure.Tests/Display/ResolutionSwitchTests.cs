using Shouldly;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.Display;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Display;

/// <summary>
/// TA2b: really switches the main screen to another resolution and back (pr-5a, steps 2 and 3).
/// It changes the screen, so it runs only where <c>SUNSHINEHELPER_TEST_DISPLAY_CHANGE=1</c> (the CI
/// runner); on a dev PC it is skipped. It also skips when the display has no second mode or the
/// driver refuses it, and always puts the original mode back.
/// </summary>
public class ResolutionSwitchTests
{
    private const string EnableVariable = "SUNSHINEHELPER_TEST_DISPLAY_CHANGE";

    [Fact]
    public async Task Trocar_a_resolucao_e_voltar_deixa_a_tela_como_estava_sem_mudar_a_taxa()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable(EnableVariable) == "1", "Muda a tela de verdade; só roda onde " + EnableVariable + "=1.");

        var ct = TestContext.Current.CancellationToken;
        var module = new PrimaryDisplayModule();
        var before = await module.CaptureAsync(ct);
        var current = new Resolution(before.Payload!["width"]!.GetValue<int>(), before.Payload["height"]!.GetValue<int>());
        var other = WindowsScreenResolutions.List().FirstOrDefault(r => r != current);
        Assert.SkipWhen(other is null, "A tela só tem um modo; nada para trocar.");

        try
        {
            var applied = await module.ApplyAsync(new DesiredEnvironment { Resolution = other }, ct);
            Assert.SkipWhen(applied.Status == ApplyStatus.Failed, "O driver desta máquina recusou a troca: " + applied.ErrorMessage);

            var during = await module.CaptureAsync(ct);
            during.Payload!["width"]!.GetValue<int>().ShouldBe(other!.Width);
            during.Payload["height"]!.GetValue<int>().ShouldBe(other.Height);
            during.Payload["refreshRateHz"]!.GetValue<int>().ShouldBe(before.Payload["refreshRateHz"]!.GetValue<int>());
        }
        finally
        {
            var reverted = await module.RevertAsync(before, ct);
            reverted.Reverted.ShouldBeTrue();
        }

        var after = await module.CaptureAsync(ct);
        after.Payload!.ToJsonString().ShouldBe(before.Payload!.ToJsonString());
    }
}
