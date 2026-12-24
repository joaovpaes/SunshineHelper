using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

public class ProfilesModelTests
{
    private static readonly ClientRequest _client = new() { Name = "Phone", Width = 2400, Height = 1080, Fps = 90, Hdr = false };

    private static ClientProfile Profile(string id, ProfileValue<Resolution> resolution, ProfileValue<bool>? hdr = null, ProfileValue<int>? fps = null) => new()
    {
        Id = id,
        Name = id,
        Display = new DisplayProfileSettings
        {
            Resolution = resolution,
            Hdr = hdr ?? new ProfileValue<bool> { Mode = ProfileValueMode.Leave },
            FpsLimit = fps ?? new ProfileValue<int> { Mode = ProfileValueMode.Leave },
        },
    };

    private static ProfileValue<Resolution> Fixed(int width, int height) =>
        new() { Mode = ProfileValueMode.Fixed, FixedValue = new Resolution(width, height) };

    private static ProfileValue<Resolution> Follow() => new() { Mode = ProfileValueMode.FollowClient };

    private static ProfilesModel Create(string? active = "b", string? device = "a") => new(
        [Profile("a", Fixed(1920, 1080)), Profile("b", Follow()), Profile("c", Fixed(3840, 2160))],
        _client,
        active,
        device);

    [Fact]
    public void It_starts_on_the_profile_in_use()
    {
        Create(active: "c").SelectedIndex.ShouldBe(2);
    }

    [Fact]
    public void It_starts_on_the_first_profile_when_none_is_in_use()
    {
        Create(active: null).SelectedIndex.ShouldBe(0);
    }

    [Fact]
    public void Entries_mark_the_profile_in_use_and_the_one_for_this_device()
    {
        var entries = Create(active: "b", device: "a").Entries;

        entries.Count.ShouldBe(3);
        entries[0].IsActive.ShouldBeFalse();
        entries[0].IsForThisDevice.ShouldBeTrue();
        entries[1].IsActive.ShouldBeTrue();
        entries[1].IsForThisDevice.ShouldBeFalse();
    }

    [Fact]
    public void Moving_stops_at_both_ends()
    {
        var model = Create(active: "a");

        model.Handle(NavInput.Up).ShouldBe(ProfilesRequest.None);
        model.SelectedIndex.ShouldBe(0);

        model.Handle(NavInput.Down);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Down);
        model.SelectedIndex.ShouldBe(2);
    }

    [Fact]
    public void A_applies_the_selected_profile_with_no_question()
    {
        var model = Create(active: "a");
        model.Handle(NavInput.Down);

        model.Handle(NavInput.Confirm).ShouldBe(ProfilesRequest.Apply);

        model.Change.ShouldNotBeNull();
        model.Change.ProfileId.ShouldBe("b");
        model.Change.Adjusted.ShouldBeFalse();
        model.Change.Environment.Resolution.ShouldBe(new Resolution(2400, 1080));
    }

    [Fact]
    public void A_without_the_client_leaves_what_follows_the_client_alone()
    {
        var model = new ProfilesModel([Profile("b", Follow())], null, "b", "b");

        model.Handle(NavInput.Confirm).ShouldBe(ProfilesRequest.Apply);

        model.Change!.Environment.Resolution.ShouldBeNull();
    }

    [Fact]
    public void B_goes_back()
    {
        Create().Handle(NavInput.Back).ShouldBe(ProfilesRequest.Back);
    }

    [Theory]
    [InlineData(NavInput.Left)]
    [InlineData(NavInput.Right)]
    [InlineData(NavInput.X)]
    [InlineData(NavInput.Y)]
    public void Other_buttons_do_nothing(NavInput input)
    {
        var model = Create();

        model.Handle(input).ShouldBe(ProfilesRequest.None);

        model.Change.ShouldBeNull();
    }

    [Fact]
    public void Another_press_clears_the_last_change()
    {
        var model = Create();
        model.Handle(NavInput.Confirm);

        model.Handle(NavInput.Down);

        model.Change.ShouldBeNull();
    }

    [Fact]
    public void Without_profiles_A_does_nothing()
    {
        var model = new ProfilesModel([], _client, null, null);

        model.Handle(NavInput.Confirm).ShouldBe(ProfilesRequest.None);
        model.Handle(NavInput.Down).ShouldBe(ProfilesRequest.None);

        model.SelectedIndex.ShouldBe(0);
    }

    [Fact]
    public void Marking_a_change_as_applied_moves_the_mark_to_that_profile()
    {
        var model = Create(active: "a");
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Confirm);

        model.MarkApplied(model.Change!);

        model.Entries[0].IsActive.ShouldBeFalse();
        model.Entries[1].IsActive.ShouldBeTrue();
    }

    [Fact]
    public void After_a_save_the_list_is_the_new_one_and_the_selection_stays_in_range()
    {
        var model = Create(active: "c");
        var saved = Profile("a", Fixed(2560, 1440));

        model.UpdateProfiles([saved]);

        model.Entries.Count.ShouldBe(1);
        model.Entries[0].Profile.ShouldBe(saved);
        model.SelectedIndex.ShouldBe(0);
        Should.Throw<ArgumentNullException>(() => model.UpdateProfiles(null!));
    }
}
