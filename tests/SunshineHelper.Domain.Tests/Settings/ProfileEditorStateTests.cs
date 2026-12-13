using Shouldly;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Domain.Tests.Settings;

/// <summary>E18s2: when the editor can save, what it says is wrong and where the devices go
/// when a profile is deleted.</summary>
public sealed class ProfileEditorStateTests
{
    private static readonly ProfileFormInput _saved = new() { Name = "Sala" };

    [Fact]
    public void An_untouched_profile_has_nothing_to_save()
    {
        var state = ProfileEditorState.Evaluate(_saved, makeDefault: false, _saved, wasDefault: false, unsavedCopy: false);

        state.IsDirty.ShouldBeFalse();
        state.CanSave.ShouldBeFalse();
        state.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void A_valid_change_can_be_saved()
    {
        var state = ProfileEditorState.Evaluate(_saved with { Name = "Sala 4K" }, makeDefault: false, _saved, wasDefault: false, unsavedCopy: false);

        state.IsDirty.ShouldBeTrue();
        state.CanSave.ShouldBeTrue();
    }

    [Fact]
    public void Changing_only_the_default_switch_is_a_change()
    {
        var state = ProfileEditorState.Evaluate(_saved, makeDefault: true, _saved, wasDefault: false, unsavedCopy: false);

        state.CanSave.ShouldBeTrue();
    }

    [Fact]
    public void An_invalid_change_is_listed_and_cannot_be_saved()
    {
        var input = _saved with { FpsMode = ProfileValueMode.Fixed, FpsText = "2000" };

        var state = ProfileEditorState.Evaluate(input, makeDefault: false, _saved, wasDefault: false, unsavedCopy: false);

        state.IsDirty.ShouldBeTrue();
        state.CanSave.ShouldBeFalse();
        state.Errors.ShouldBe([ProfileFormError.FpsInvalid]);
    }

    [Fact]
    public void A_blank_new_profile_shows_no_error_before_being_touched()
    {
        var blank = new ProfileFormInput();

        var state = ProfileEditorState.Evaluate(blank, makeDefault: false, blank, wasDefault: false, unsavedCopy: false);

        state.Errors.ShouldBeEmpty();
        state.CanSave.ShouldBeFalse();
    }

    [Fact]
    public void A_copy_or_a_device_draft_can_be_saved_as_it_opens()
    {
        var state = ProfileEditorState.Evaluate(_saved, makeDefault: false, _saved, wasDefault: false, unsavedCopy: true);

        state.IsDirty.ShouldBeTrue();
        state.CanSave.ShouldBeTrue();
    }

    private static ClientProfile Profile(string id, params string[] devices) =>
        new()
        {
            Id = id,
            Name = id.ToUpperInvariant(),
            Match = new ClientMatchRule { ClientNames = devices },
            Display = new DisplayProfileSettings
            {
                Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.Leave },
                Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.Leave },
                FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.Leave },
            },
        };

    private static AppSettings With(string? defaultId, params ClientProfile[] profiles) =>
        AppSettings.CreateDefault() with { Profiles = profiles, DefaultProfileId = defaultId };

    [Fact]
    public void Deleting_moves_the_devices_to_the_default_profile()
    {
        var plan = ProfileRemoval.Plan(With("sala", Profile("sala"), Profile("deck", "Steam Deck")), "deck");

        plan.Allowed.ShouldBeTrue();
        plan.Devices.ShouldBe(["Steam Deck"]);
        plan.MovesTo.ShouldBe("SALA");
    }

    [Theory]
    [InlineData("deck")]
    [InlineData(null)]
    public void Deleting_the_default_or_with_no_default_leaves_the_devices_without_profile(string? defaultId)
    {
        var plan = ProfileRemoval.Plan(With(defaultId, Profile("sala"), Profile("deck", "Steam Deck")), "deck");

        plan.MovesTo.ShouldBeNull();
    }

    [Fact]
    public void The_last_profile_is_not_deleted()
    {
        ProfileRemoval.Plan(With(null, Profile("sala")), "sala").Allowed.ShouldBeFalse();
    }

    [Fact]
    public void An_unknown_profile_is_not_deleted()
    {
        ProfileRemoval.Plan(With(null, Profile("sala"), Profile("deck")), "outro").Allowed.ShouldBeFalse();
    }
}
