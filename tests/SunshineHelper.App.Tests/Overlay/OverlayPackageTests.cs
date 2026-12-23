using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Diagnostics;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The diagnostic package made from the overlay. A failure is told in plain words; the text of the exception goes to the log only
/// (docs/regras/mensagens-ao-usuario.md).</summary>
public sealed class OverlayPackageTests : OverlayHostTest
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

    [Fact]
    public void A_package_that_works_tells_the_app_and_the_menu_answers_meanwhile()
    {
        var made = new TaskCompletionSource<CreatedPackage>();
        int asked = 0;
        Desktop.Package = () =>
        {
            asked++;
            return made.Task;
        };
        OpenReady();
        CreatedPackage? told = null;
        Host.PackageCreated += package => told = package;

        Choose(OverlayItem.Package);
        Surface.View!.Note.ShouldBe("Overlay.Package.Working");
        Surface.View.Busy.ShouldBeFalse();

        // A second A while the first package is being made does not make another.
        Press(GamepadButtons.A);
        Press(GamepadButtons.B);
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Home);

        var package = new CreatedPackage("diagnostico.zip", new HiddenCounts(1, 2, 0, 0, 0, 0, 0));
        made.SetResult(package);

        asked.ShouldBe(1);
        told.ShouldBe(package);
        Surface.View!.Note.ShouldBe("Overlay.Package.Saved");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Ok);
        Logged("package made from the overlay; 3 items hidden").ShouldBeTrue();
    }
}
