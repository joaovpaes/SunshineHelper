using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

public class OverlayModelTests
{
    /// <summary>A model on the Problem tab, where "Restore now" lives (I30).</summary>
    private static OverlayModel OnRestore()
    {
        var model = new OverlayModel();
        OverlayTabs.Go(model, OverlayScreen.Problem);
        return model;
    }

    [Fact]
    public void Without_any_data_only_restore_works_and_the_home_screen_has_nothing_to_select()
    {
        var model = new OverlayModel();

        model.Selected.ShouldBeNull();
        OverlayTabs.Go(model, OverlayScreen.Problem);
        model.Selected.ShouldBe(OverlayItem.Restore);
        OverlayModel.Items.Count.ShouldBe(8);
        model.IsAvailable(OverlayScreen.Profiles).ShouldBeFalse();
        model.IsAvailable(OverlayItem.BackToPlaynite).ShouldBeFalse();
        model.IsAvailable(OverlayItem.CloseGame).ShouldBeFalse();
        model.IsAvailable(OverlayItem.Restore).ShouldBeTrue();
    }

    [Theory]
    [InlineData(NavInput.Up)]
    [InlineData(NavInput.Down)]
    public void Moving_never_lands_on_an_entry_that_is_not_ready(NavInput input)
    {
        var model = OnRestore();

        model.Handle(input).ShouldBe(OverlayRequest.None);

        model.Selected.ShouldBe(OverlayItem.Restore);
    }

    [Fact]
    public void B_on_the_home_screen_closes_the_overlay()
    {
        new OverlayModel().Handle(NavInput.Back).ShouldBe(OverlayRequest.Close);
    }

    [Fact]
    public void A_on_restore_asks_first_and_does_not_restore_yet()
    {
        var model = OnRestore();

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.None);

        model.Confirming.ShouldBeTrue();
    }

    [Fact]
    public void A_on_the_question_restores()
    {
        var model = OnRestore();
        model.Handle(NavInput.Confirm);

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.RestoreNow);

        model.Confirming.ShouldBeFalse();
    }

    [Fact]
    public void B_on_the_question_cancels_and_does_not_close_the_overlay()
    {
        var model = OnRestore();
        model.Handle(NavInput.Confirm);

        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.None);

        model.Confirming.ShouldBeFalse();
        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.None);
        model.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Theory]
    [InlineData(NavInput.Up)]
    [InlineData(NavInput.Down)]
    [InlineData(NavInput.Left)]
    [InlineData(NavInput.X)]
    [InlineData(NavInput.Y)]
    public void Other_presses_do_nothing_while_the_question_is_open(NavInput input)
    {
        var model = OnRestore();
        model.Handle(NavInput.Confirm);

        model.Handle(input).ShouldBe(OverlayRequest.None);

        model.Confirming.ShouldBeTrue();
    }

    [Theory]
    [InlineData(NavInput.Left)]
    [InlineData(NavInput.Right)]
    [InlineData(NavInput.X)]
    [InlineData(NavInput.Y)]
    public void Presses_with_no_meaning_on_the_home_screen_do_nothing(NavInput input)
    {
        var model = new OverlayModel();

        model.Handle(input).ShouldBe(OverlayRequest.None);

        model.Confirming.ShouldBeFalse();
    }

    [Fact]
    public void After_a_restore_nothing_is_left_to_select_or_confirm()
    {
        var model = OnRestore();
        model.Handle(NavInput.Confirm);
        model.Handle(NavInput.Confirm);

        model.MarkRestored();

        model.Restored.ShouldBeTrue();
        model.Selected.ShouldBeNull();
        model.IsAvailable(OverlayItem.Restore).ShouldBeFalse();
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.None);
        model.Handle(NavInput.Down).ShouldBe(OverlayRequest.None);
        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.None);
        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.Close);
    }

    private static ClientProfile ProfileOf(string id, int width, int height) => new()
    {
        Id = id,
        Name = id,
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.Fixed, FixedValue = new Resolution(width, height) },
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.Leave },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.Leave },
        },
    };

    private static OverlayModel Configured()
    {
        ClientProfile[] profiles = [ProfileOf("a", 1920, 1080), ProfileOf("b", 2560, 1440)];
        var client = new ClientRequest { Name = "Phone" };
        var model = new OverlayModel();
        model.Configure(
            new ProfilesModel(profiles, client, "a", "a"),
            new AdjustModel(ActiveEnvironment.FromProfile(profiles[0], client), profiles, client, []));
        return model;
    }

    [Fact]
    public void Profiles_and_adjust_work_once_the_session_data_is_given()
    {
        var model = Configured();

        model.IsAvailable(OverlayScreen.Profiles).ShouldBeTrue();
        model.IsAvailable(OverlayScreen.Adjust).ShouldBeTrue();
        model.IsAvailable(OverlayScreen.Windows).ShouldBeFalse();
        model.IsAvailable(OverlayScreen.Shortcuts).ShouldBeFalse();
        model.Selected.ShouldBeNull();
    }

    [Fact]
    public void RB_visits_profiles_then_adjust_and_skips_the_tabs_that_do_not_work()
    {
        var model = Configured();

        model.Handle(NavInput.NextTab).ShouldBe(OverlayRequest.None);
        model.Screen.ShouldBe(OverlayScreen.Profiles);
        model.Handle(NavInput.NextTab);
        model.Screen.ShouldBe(OverlayScreen.Adjust);
        model.Handle(NavInput.NextTab);
        model.Screen.ShouldBe(OverlayScreen.Problem);
        model.Handle(NavInput.NextTab);
        model.Screen.ShouldBe(OverlayScreen.Problem);
    }

    [Fact]
    public void LB_walks_back_to_the_home_screen_and_from_there_jumps_to_the_problem_tab()
    {
        var model = Configured();
        OverlayTabs.Go(model, OverlayScreen.Adjust);

        model.Handle(NavInput.PrevTab);
        model.Screen.ShouldBe(OverlayScreen.Profiles);
        model.Handle(NavInput.PrevTab);
        model.Screen.ShouldBe(OverlayScreen.Home);
        model.Handle(NavInput.PrevTab);
        model.Screen.ShouldBe(OverlayScreen.Problem);
        model.Selected.ShouldBe(OverlayItem.Restore);
    }

    [Fact]
    public void B_on_a_tab_comes_back_to_the_home_screen()
    {
        var model = Configured();
        OverlayTabs.Go(model, OverlayScreen.Profiles);

        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.None);

        model.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void The_tabs_wait_while_the_restore_question_is_open()
    {
        var model = Configured();
        OverlayTabs.Go(model, OverlayScreen.Problem);
        model.Handle(NavInput.Confirm);
        model.Confirming.ShouldBeTrue();

        model.Handle(NavInput.NextTab).ShouldBe(OverlayRequest.None);

        model.Screen.ShouldBe(OverlayScreen.Problem);
        model.Confirming.ShouldBeTrue();
    }

    [Fact]
    public void The_tabs_wait_while_a_change_is_being_applied()
    {
        var model = Configured();
        OverlayTabs.Go(model, OverlayScreen.Profiles);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.ApplyChange);

        model.Handle(NavInput.NextTab).ShouldBe(OverlayRequest.None);

        model.Screen.ShouldBe(OverlayScreen.Profiles);
    }

    [Fact]
    public void Without_the_session_data_restore_still_works()
    {
        var model = OnRestore();

        model.Handle(NavInput.Confirm);

        model.Screen.ShouldBe(OverlayScreen.Problem);
        model.Confirming.ShouldBeTrue();
    }

    [Fact]
    public void Picking_a_profile_asks_for_the_change_and_ignores_presses_until_it_finishes()
    {
        var model = Configured();
        OverlayTabs.Go(model, OverlayScreen.Profiles);
        model.Handle(NavInput.Down);

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.ApplyChange);

        model.IsBusy.ShouldBeTrue();
        model.PendingChange!.ProfileId.ShouldBe("b");
        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.None);
        model.Handle(NavInput.Up).ShouldBe(OverlayRequest.None);
        model.Screen.ShouldBe(OverlayScreen.Profiles);
    }

    [Fact]
    public void A_change_that_went_through_moves_the_mark_on_both_screens()
    {
        var model = Configured();
        OverlayTabs.Go(model, OverlayScreen.Profiles);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Confirm);

        model.ChangeFinished(succeeded: true);

        model.IsBusy.ShouldBeFalse();
        model.PendingChange.ShouldBeNull();
        model.Profiles!.Entries[1].IsActive.ShouldBeTrue();
        model.Adjust!.Active.ProfileId.ShouldBe("b");
        model.Adjust.PendingResolution.ShouldBe(new Resolution(2560, 1440));
        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.None);
        model.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void A_change_that_did_not_go_through_leaves_the_marks_where_they_were()
    {
        var model = Configured();
        OverlayTabs.Go(model, OverlayScreen.Profiles);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Confirm);

        model.ChangeFinished(succeeded: false);

        model.IsBusy.ShouldBeFalse();
        model.Profiles!.Entries[0].IsActive.ShouldBeTrue();
        model.Adjust!.Active.ProfileId.ShouldBe("a");
    }

    [Fact]
    public void Adjusting_on_its_screen_asks_for_the_change_and_waits()
    {
        var model = Configured();
        OverlayTabs.Go(model, OverlayScreen.Adjust);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Right);

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.ApplyChange);

        model.IsBusy.ShouldBeTrue();
        model.PendingChange!.Adjusted.ShouldBeTrue();
    }

    [Fact]
    public void Saving_to_the_profile_asks_the_window_and_then_shows_the_saved_profiles()
    {
        var model = Configured();
        OverlayTabs.Go(model, OverlayScreen.Adjust);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Right);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.ApplyChange);
        model.ChangeFinished(succeeded: true);

        model.Handle(NavInput.X).ShouldBe(OverlayRequest.None);
        var saved = model.Adjust!.SavePlan!.Profile;
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.SaveProfile);
        model.Screen.ShouldBe(OverlayScreen.Adjust);

        model.ProfileSaved([saved, ProfileOf("b", 2560, 1440)]);

        model.Profiles!.Entries[0].Profile.ShouldBe(saved);
        model.Adjust.SaveBlock.ShouldBe(AdjustSaveBlock.NothingToSave);
        model.Adjust.Active.Adjusted.ShouldBeFalse();
    }

    [Fact]
    public void B_on_the_save_question_stays_on_the_adjust_screen()
    {
        var model = Configured();
        OverlayTabs.Go(model, OverlayScreen.Adjust);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Right);
        model.Handle(NavInput.Confirm);
        model.ChangeFinished(succeeded: true);
        model.Handle(NavInput.X);

        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.None);

        model.Screen.ShouldBe(OverlayScreen.Adjust);
        model.Adjust!.SavePlan.ShouldBeNull();
    }

    [Fact]
    public void Restoring_closes_the_screens_and_makes_them_unavailable()
    {
        var model = Configured();
        OverlayTabs.Go(model, OverlayScreen.Profiles);

        model.MarkRestored();

        model.Screen.ShouldBe(OverlayScreen.Home);
        model.IsAvailable(OverlayScreen.Profiles).ShouldBeFalse();
        model.IsAvailable(OverlayScreen.Adjust).ShouldBeFalse();
        model.Selected.ShouldBeNull();
    }
}
