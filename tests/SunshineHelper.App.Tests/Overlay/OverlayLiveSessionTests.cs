using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>REF9d (ADR 0069): the overlay tells the owner of the session's state that it is open, from the moment it is asked
/// for until the game has the controller back. The answer is always the one of <c>IsOpen</c>.</summary>
public sealed class OverlayLiveSessionTests : OverlayHostTest
{
    private bool Known
    {
        get
        {
            bool known = Services.Live.Current.Screens.HasFlag(LiveScreens.Overlay);
            known.ShouldBe(Host.IsOpen);
            return known;
        }
    }

    [Fact]
    public void It_is_open_until_the_button_that_closed_it_is_up()
    {
        Start();
        Known.ShouldBeFalse();
        Host.Open();
        Step();
        Known.ShouldBeTrue();

        Services.Gamepad.Held = GamepadButtons.B;
        Step();
        Journal.ShouldContain("surface:close");
        Known.ShouldBeTrue();

        Services.Gamepad.Held = GamepadButtons.None;
        Clock.Advance(TimeSpan.FromMilliseconds(16));
        Known.ShouldBeFalse();
    }

    [Fact]
    public async Task It_is_open_before_the_window_shows_and_not_after_the_opening_was_cancelled()
    {
        Start();
        var hold = Services.PausedStore.Hold = new TaskCompletionSource();
        Host.Open();
        Journal.ShouldNotContain("surface:open:focus");
        Known.ShouldBeTrue();

        await Host.CloseAsync();
        hold.SetResult();
        await Services.Lines.WaitForAsync(DiagnosticLevel.Info, "closed before it was shown")
            .WaitAsync(TimeSpan.FromSeconds(60), TestContext.Current.CancellationToken);
        Known.ShouldBeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void It_is_open_also_when_no_pause_comes_before_the_window(bool administrator)
    {
        Start(exceptGame: !administrator);
        if (administrator)
        {
            Env.FocusElevated(Game);
            Services.AdminTask.Hold = new TaskCompletionSource();
        }

        Host.Open();

        Journal.ShouldContain(administrator ? "surface:open:hidden" : "surface:open:focus");
        Known.ShouldBeTrue();
    }

    [Fact]
    public void A_window_that_could_not_be_made_leaves_it_closed()
    {
        Start();
        Desktop.SurfaceError = new InvalidOperationException("test");

        Host.Open();

        Warned("could not open after the pause").ShouldBeTrue();
        Known.ShouldBeFalse();
    }
}
