using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>Walking the tabs with LB, RB and B in the open overlay (REF1): which ones answer, and when.</summary>
public sealed class OverlayTabsTests : OverlayHostTest
{
    private OverlayScreen Screen => Surface.Model!.Screen;

    /// <summary>A session on disk that does not say what is in effect (from before ADR 0018).</summary>
    private void OldSession(string profileId) =>
        SessionStore.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, Game.StartedAt.AddMinutes(-1), [], profileId, "Sala")
                .WithState(SessionState.Applied));

    [Fact]
    public void RB_walks_the_tabs_in_order_and_stops_at_the_last_one()
    {
        OpenReady();

        foreach (OverlayScreen expected in OverlayModel.Tabs.Skip(1))
        {
            Press(GamepadButtons.RightShoulder);
            Screen.ShouldBe(expected);
        }

        Press(GamepadButtons.RightShoulder);
        Screen.ShouldBe(OverlayModel.Tabs[^1]);
    }

    [Fact]
    public void LB_on_the_home_screen_goes_to_the_problem_tab_and_from_there_walks_back()
    {
        OpenReady();

        Press(GamepadButtons.LeftShoulder);
        Screen.ShouldBe(OverlayScreen.Problem);

        Press(GamepadButtons.LeftShoulder);
        Screen.ShouldBe(OverlayScreen.Control);
    }

    [Theory]
    [InlineData(OverlayScreen.Profiles)]
    [InlineData(OverlayScreen.Adjust)]
    [InlineData(OverlayScreen.Windows)]
    [InlineData(OverlayScreen.Shortcuts)]
    [InlineData(OverlayScreen.Control)]
    [InlineData(OverlayScreen.Problem)]
    public void B_goes_back_to_the_home_screen_and_only_there_closes(OverlayScreen tab)
    {
        OpenReady();
        GoTo(tab);

        Press(GamepadButtons.B);

        Screen.ShouldBe(OverlayScreen.Home);
        Host.IsOpen.ShouldBeTrue();

        Press(GamepadButtons.B);
        Host.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void The_tabs_wait_until_the_question_is_answered()
    {
        OpenReady();
        Choose(OverlayItem.Restore);

        Press(GamepadButtons.RightShoulder);
        Press(GamepadButtons.LeftShoulder);

        Screen.ShouldBe(OverlayScreen.Problem);
        Host.Probe.Confirming.ShouldBeTrue();

        Press(GamepadButtons.B);

        Host.Probe.Confirming.ShouldBeFalse();
        Screen.ShouldBe(OverlayScreen.Problem);
        Journal.ShouldBeEmpty();
    }

    [Fact]
    public void After_a_restore_the_tabs_of_the_session_are_skipped()
    {
        OpenReady();
        Choose(OverlayItem.Restore);
        Press(GamepadButtons.A);

        var walked = new List<OverlayScreen>();
        for (int i = 0; i < 4; i++)
        {
            Press(GamepadButtons.LeftShoulder);
            walked.Add(Screen);
        }

        walked.ShouldBe([OverlayScreen.Shortcuts, OverlayScreen.Windows, OverlayScreen.Home, OverlayScreen.Problem]);
    }

    [Fact]
    public void A_session_that_only_says_its_profile_still_gives_the_profiles_and_the_settings()
    {
        Start();
        OldSession("quarto");
        Host.Open();
        Step();

        Surface.Model!.IsAvailable(OverlayScreen.Profiles).ShouldBeTrue();
        Surface.Model.IsAvailable(OverlayScreen.Adjust).ShouldBeTrue();
        Surface.Model.Adjust!.Active.ProfileId.ShouldBe("quarto");
    }

    [Fact]
    public void A_session_whose_profile_is_gone_keeps_the_profiles_and_the_settings_off()
    {
        Start();
        OldSession("apagado");
        Host.Open();
        Step();

        Surface.Model!.IsAvailable(OverlayScreen.Profiles).ShouldBeFalse();
        Surface.Model.IsAvailable(OverlayScreen.Adjust).ShouldBeFalse();
        Logged("profiles and adjustments are off").ShouldBeTrue();

        Press(GamepadButtons.RightShoulder);
        Screen.ShouldBe(OverlayScreen.Windows);
    }
}
