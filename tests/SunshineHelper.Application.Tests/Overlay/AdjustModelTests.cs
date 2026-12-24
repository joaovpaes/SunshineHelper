using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

public class AdjustModelTests
{
    private static readonly ClientRequest _client = new() { Name = "Phone", Width = 2400, Height = 1080, Fps = 90, Hdr = true };

    private static readonly Resolution[] _screen =
    [
        new Resolution(1920, 1080),
        new Resolution(2560, 1440),
        new Resolution(1280, 720),
        new Resolution(1920, 1080),
    ];

    private static readonly Resolution[] _expectedResolutions =
    [
        new Resolution(3840, 2160),
        new Resolution(2560, 1440),
        new Resolution(2400, 1080),
        new Resolution(1920, 1080),
        new Resolution(1280, 720),
    ];

    private static readonly bool?[] _expectedHdr = [null, true, false];

    private static readonly int?[] _expectedFps = [null, 0, 30, 40, 45, 60, 90, 120, 144];

    private static readonly int?[] _expectedOddFps = [null, 0, 30, 40, 45, 60, 75, 90, 120, 144];

    private static ClientProfile Profile(string id, ProfileValue<Resolution> resolution, ProfileValue<bool> hdr, ProfileValue<int> fps) => new()
    {
        Id = id,
        Name = id,
        Display = new DisplayProfileSettings { Resolution = resolution, Hdr = hdr, FpsLimit = fps },
    };

    private static readonly ClientProfile _tv = Profile(
        "tv",
        new ProfileValue<Resolution> { Mode = ProfileValueMode.Fixed, FixedValue = new Resolution(3840, 2160) },
        new ProfileValue<bool> { Mode = ProfileValueMode.Fixed, FixedValue = true },
        new ProfileValue<int> { Mode = ProfileValueMode.Fixed, FixedValue = 60 });

    private static readonly ClientProfile _phone = Profile(
        "phone",
        new ProfileValue<Resolution> { Mode = ProfileValueMode.FollowClient },
        new ProfileValue<bool> { Mode = ProfileValueMode.Leave },
        new ProfileValue<int> { Mode = ProfileValueMode.FollowClient });

    private static AdjustModel Create(string profileId = "phone")
    {
        var profile = profileId == "tv" ? _tv : _phone;
        return new AdjustModel(ActiveEnvironment.FromProfile(profile, _client), [_tv, _phone], _client, _screen);
    }

    [Fact]
    public void Resolutions_start_with_original_then_go_from_the_biggest_with_no_repeat()
    {
        var options = Create().ResolutionOptions;

        options[0].ShouldBeNull();
        options.Skip(1).ShouldBe(_expectedResolutions);
    }

    [Fact]
    public void Hdr_choices_are_original_on_and_off()
    {
        Create().HdrOptions.ShouldBe(_expectedHdr);
    }

    [Fact]
    public void Fps_choices_are_original_no_limit_then_the_caps_with_the_ones_in_use_included()
    {
        Create().FpsOptions.ShouldBe(_expectedFps);
    }

    [Fact]
    public void An_odd_cap_from_the_device_or_a_profile_is_a_choice_too()
    {
        var odd = new ClientRequest { Name = "Phone", Fps = 75 };
        var model = new AdjustModel(ActiveEnvironment.FromProfile(_phone, odd), [_phone], odd, []);

        model.FpsOptions.ShouldBe(_expectedOddFps);
    }

    [Fact]
    public void It_starts_on_what_is_in_effect_with_nothing_pending()
    {
        var model = Create();

        model.PendingResolution.ShouldBe(new Resolution(2400, 1080));
        model.PendingHdr.ShouldBeNull();
        model.PendingFpsLimit.ShouldBe(90);
        model.HasPending.ShouldBeFalse();
        model.Selected.ShouldBe(AdjustField.Resolution);
    }

    [Fact]
    public void Up_and_down_move_between_the_three_rows_and_stop_at_the_ends()
    {
        var model = Create();

        model.Handle(NavInput.Up);
        model.Selected.ShouldBe(AdjustField.Resolution);

        model.Handle(NavInput.Down);
        model.Selected.ShouldBe(AdjustField.Hdr);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Down);
        model.Selected.ShouldBe(AdjustField.FpsLimit);
    }

    [Fact]
    public void Right_and_left_change_the_value_of_the_selected_row_and_mark_it_pending()
    {
        var model = Create();
        model.Handle(NavInput.Down);

        model.Handle(NavInput.Right).ShouldBe(AdjustRequest.None);

        model.PendingHdr.ShouldBe(true);
        model.IsPending(AdjustField.Hdr).ShouldBeTrue();
        model.IsPending(AdjustField.Resolution).ShouldBeFalse();
        model.HasPending.ShouldBeTrue();

        model.Handle(NavInput.Left);

        model.PendingHdr.ShouldBeNull();
        model.HasPending.ShouldBeFalse();
    }

    [Fact]
    public void Values_stop_at_both_ends_of_a_row()
    {
        var model = Create();
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Down);

        for (int i = 0; i < 20; i++)
        {
            model.Handle(NavInput.Right);
        }

        model.PendingFpsLimit.ShouldBe(144);

        for (int i = 0; i < 20; i++)
        {
            model.Handle(NavInput.Left);
        }

        model.PendingFpsLimit.ShouldBeNull();
    }

    [Fact]
    public void A_with_nothing_pending_does_nothing()
    {
        var model = Create();

        model.Handle(NavInput.Confirm).ShouldBe(AdjustRequest.None);

        model.Change.ShouldBeNull();
    }

    [Fact]
    public void A_applies_every_pending_row_at_once_and_marks_the_values_as_adjusted()
    {
        var model = Create();
        model.Handle(NavInput.Right);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Right);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Left);

        model.Handle(NavInput.Confirm).ShouldBe(AdjustRequest.Apply);

        var change = model.Change!;
        change.ProfileId.ShouldBe("phone");
        change.Adjusted.ShouldBeTrue();
        change.Environment.Resolution.ShouldBe(new Resolution(1920, 1080));
        change.Environment.Hdr.ShouldBe(true);
        change.Environment.FpsLimit.ShouldBe(60);
    }

    [Fact]
    public void Choosing_no_limit_asks_for_a_cap_of_zero()
    {
        var model = Create();
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Down);
        for (int i = 0; i < 20; i++)
        {
            model.Handle(NavInput.Left);
        }

        model.Handle(NavInput.Right);
        model.Handle(NavInput.Confirm);

        model.Change!.Environment.FpsLimit.ShouldBe(0);
    }

    [Fact]
    public void Choosing_original_asks_for_nothing_so_the_module_goes_back_to_before_the_stream()
    {
        var model = Create();
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Down);
        for (int i = 0; i < 20; i++)
        {
            model.Handle(NavInput.Left);
        }

        model.Handle(NavInput.Confirm);

        model.Change!.Environment.FpsLimit.ShouldBeNull();
    }

    [Fact]
    public void The_launcher_delay_of_the_profile_is_kept()
    {
        var withDelay = _phone with { LauncherDelayMs = 1500 };
        var model = new AdjustModel(ActiveEnvironment.FromProfile(withDelay, _client), [withDelay], _client, _screen);
        model.Handle(NavInput.Right);

        model.Handle(NavInput.Confirm);

        model.Change!.Environment.LauncherDelayMs.ShouldBe(1500);
    }

    [Fact]
    public void Y_puts_the_values_of_the_profile_back_as_pending()
    {
        var model = Create();
        model.Handle(NavInput.Right);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Right);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Right);
        model.Handle(NavInput.Confirm);
        model.MarkApplied(model.Change!);
        model.Active.Adjusted.ShouldBeTrue();

        model.Handle(NavInput.Y).ShouldBe(AdjustRequest.None);

        model.PendingResolution.ShouldBe(new Resolution(2400, 1080));
        model.PendingHdr.ShouldBeNull();
        model.PendingFpsLimit.ShouldBe(90);
        model.HasPending.ShouldBeTrue();
    }

    [Fact]
    public void Applying_the_values_of_the_profile_again_is_no_longer_adjusted()
    {
        var model = Create();
        model.Handle(NavInput.Right);
        model.Handle(NavInput.Confirm);
        model.MarkApplied(model.Change!);

        model.Handle(NavInput.Y);
        model.Handle(NavInput.Confirm);

        model.Change!.Adjusted.ShouldBeFalse();
    }

    [Fact]
    public void Y_without_a_profile_puts_everything_back_to_original()
    {
        var active = new ActiveEnvironment
        {
            Environment = new DesiredEnvironment { Resolution = new Resolution(1920, 1080), Hdr = true, FpsLimit = 60 },
        };
        var model = new AdjustModel(active, [], null, _screen);

        model.Handle(NavInput.Y);

        model.PendingResolution.ShouldBeNull();
        model.PendingHdr.ShouldBeNull();
        model.PendingFpsLimit.ShouldBeNull();
        model.HasPending.ShouldBeTrue();
        model.Handle(NavInput.Confirm);
        model.Change!.Adjusted.ShouldBeTrue();
    }

    [Fact]
    public void B_goes_back_and_drops_what_was_not_applied()
    {
        var model = Create();
        model.Handle(NavInput.Right);
        model.HasPending.ShouldBeTrue();

        model.Handle(NavInput.Back).ShouldBe(AdjustRequest.Back);

        model.HasPending.ShouldBeFalse();
    }

    [Fact]
    public void Marking_a_change_as_applied_makes_it_the_value_in_effect()
    {
        var model = Create();
        model.Handle(NavInput.Right);
        model.Handle(NavInput.Confirm);

        model.MarkApplied(model.Change!);

        model.HasPending.ShouldBeFalse();
        model.Active.Adjusted.ShouldBeTrue();
        model.PendingResolution.ShouldBe(new Resolution(1920, 1080));
    }

    [Fact]
    public void After_another_profile_is_applied_the_screen_shows_its_values()
    {
        var model = Create("phone");

        model.MarkApplied(ActiveEnvironment.FromProfile(_tv, _client));

        model.PendingResolution.ShouldBe(new Resolution(3840, 2160));
        model.PendingHdr.ShouldBe(true);
        model.PendingFpsLimit.ShouldBe(60);
        model.HasPending.ShouldBeFalse();
        model.Active.ProfileId.ShouldBe("tv");
    }

    [Fact]
    public void Y_after_another_profile_was_applied_goes_to_that_profile()
    {
        var model = Create("phone");
        model.MarkApplied(ActiveEnvironment.FromProfile(_tv, _client));
        model.Handle(NavInput.Right);

        model.Handle(NavInput.Y);

        model.HasPending.ShouldBeFalse();
    }

    [Fact]
    public void X_with_the_values_of_the_profile_says_there_is_nothing_to_save()
    {
        var model = Create();

        model.Handle(NavInput.X).ShouldBe(AdjustRequest.None);

        model.SavePlan.ShouldBeNull();
        model.SaveBlock.ShouldBe(AdjustSaveBlock.NothingToSave);
        model.TakeRefusal().ShouldBe(AdjustSaveBlock.NothingToSave);
        model.TakeRefusal().ShouldBe(AdjustSaveBlock.None);
    }

    [Fact]
    public void X_with_a_change_still_pending_asks_to_apply_it_first()
    {
        var model = Create();
        model.Handle(NavInput.Right);

        model.Handle(NavInput.X).ShouldBe(AdjustRequest.None);

        model.SavePlan.ShouldBeNull();
        model.TakeRefusal().ShouldBe(AdjustSaveBlock.Pending);
    }

    [Fact]
    public void X_without_a_profile_in_use_has_nowhere_to_save()
    {
        var active = new ActiveEnvironment { Environment = new DesiredEnvironment { Resolution = new Resolution(1920, 1080) } };
        var model = new AdjustModel(active, [_tv, _phone], _client, _screen);

        model.Handle(NavInput.X);

        model.TakeRefusal().ShouldBe(AdjustSaveBlock.NoProfile);
    }

    [Fact]
    public void X_when_the_profile_is_gone_has_nowhere_to_save()
    {
        var model = new AdjustModel(ActiveEnvironment.FromProfile(_phone, _client), [_tv], _client, _screen);

        model.SaveBlock.ShouldBe(AdjustSaveBlock.NoProfile);
    }

    [Fact]
    public void X_when_only_no_limit_differs_says_a_profile_cannot_hold_it()
    {
        var model = Applied(fpsSteps: 1);

        model.Active.Environment.FpsLimit.ShouldBe(0);
        model.SaveBlock.ShouldBe(AdjustSaveBlock.NoLimitOnly);
    }

    [Fact]
    public void X_after_an_applied_change_asks_with_only_what_changed()
    {
        var model = Applied(hdrSteps: 2);

        model.Handle(NavInput.X).ShouldBe(AdjustRequest.None);

        var plan = model.SavePlan!;
        plan.Profile.Id.ShouldBe("phone");
        plan.ResolutionChange.ShouldBeNull();
        plan.FpsChange.ShouldBeNull();
        plan.HdrChange!.To.ShouldBe(new ProfileValue<bool> { Mode = ProfileValueMode.Fixed, FixedValue = false });
    }

    [Fact]
    public void A_on_the_question_asks_to_save_and_closes_it()
    {
        var model = Applied(hdrSteps: 2);
        model.Handle(NavInput.X);

        model.Handle(NavInput.Confirm).ShouldBe(AdjustRequest.Save);

        model.SavePlan.ShouldBeNull();
        model.Change.ShouldBeNull();
    }

    [Fact]
    public void B_on_the_question_cancels_and_stays_on_the_screen()
    {
        var model = Applied(hdrSteps: 2);
        model.Handle(NavInput.X);

        model.Handle(NavInput.Back).ShouldBe(AdjustRequest.None);

        model.SavePlan.ShouldBeNull();
    }

    [Fact]
    public void The_question_ignores_every_other_button()
    {
        var model = Applied(hdrSteps: 2);
        model.Handle(NavInput.X);

        model.Handle(NavInput.Down).ShouldBe(AdjustRequest.None);
        model.Handle(NavInput.Right).ShouldBe(AdjustRequest.None);
        model.Handle(NavInput.Y).ShouldBe(AdjustRequest.None);
        model.Handle(NavInput.X).ShouldBe(AdjustRequest.None);

        model.SavePlan.ShouldNotBeNull();
        model.HasPending.ShouldBeFalse();
        model.Selected.ShouldBe(AdjustField.Hdr);
    }

    [Fact]
    public void Once_saved_the_values_are_no_longer_adjusted_and_there_is_nothing_to_save()
    {
        var model = Applied(hdrSteps: 2);
        model.Handle(NavInput.X);
        var saved = model.SavePlan!.Profile;
        model.Handle(NavInput.Confirm);

        model.MarkSaved([_tv, saved]);

        model.Active.Adjusted.ShouldBeFalse();
        model.SaveBlock.ShouldBe(AdjustSaveBlock.NothingToSave);
        Should.Throw<ArgumentNullException>(() => model.MarkSaved(null!));
    }

    [Fact]
    public void The_client_of_the_session_is_known()
    {
        Create().Client.ShouldBe(_client);
    }

    /// <summary>A model on the phone profile where HDR (row 2) or the FPS cap (row 3) was moved
    /// the given steps to the right and applied.</summary>
    private static AdjustModel Applied(int hdrSteps = 0, int fpsSteps = 0)
    {
        var model = Create();
        model.Handle(NavInput.Down);
        for (int i = 0; i < hdrSteps; i++)
        {
            model.Handle(NavInput.Right);
        }

        if (fpsSteps > 0)
        {
            model.Handle(NavInput.Down);

            // From the phone's 90 FPS back to "no limit" (0).
            while (model.PendingFpsLimit != 0)
            {
                model.Handle(NavInput.Left);
            }
        }

        model.Handle(NavInput.Confirm).ShouldBe(AdjustRequest.Apply);
        model.MarkApplied(model.Change!);
        if (fpsSteps > 0)
        {
            model.Handle(NavInput.Up);
        }

        return model;
    }

    [Fact]
    public void CanStep_is_false_at_the_ends_of_a_row()
    {
        var model = Create();
        model.Handle(NavInput.Down);

        model.CanStep(AdjustField.Hdr, -1).ShouldBeFalse();
        model.CanStep(AdjustField.Hdr, 1).ShouldBeTrue();

        model.Handle(NavInput.Right);
        model.Handle(NavInput.Right);

        model.CanStep(AdjustField.Hdr, 1).ShouldBeFalse();
        model.CanStep(AdjustField.Hdr, -1).ShouldBeTrue();
    }
}
