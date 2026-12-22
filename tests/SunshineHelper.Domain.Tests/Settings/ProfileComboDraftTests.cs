using Shouldly;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Domain.Tests.Settings;

/// <summary>E18: the combos on the profile editor only reach the settings with "Save" (ADR 0020, addendum E18).</summary>
public sealed class ProfileComboDraftTests
{
    private const string CloseGame = ControllerSettings.CloseGameComboId;

    private static readonly ComboSettings _shouldersY = new()
    {
        Buttons = [GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder, GamepadButtons.Y],
        HoldMs = 4000,
    };

    private static readonly ProfileControllerSettings _own = new() { CloseGameCombo = _shouldersY };

    private static AppSettings Settings(params string[] names) => AppSettings.CreateDefault() with
    {
        Profiles = [.. names.Select(name => ProfileForm.BlankForDevice(name))],
    };

    [Fact]
    public void The_combos_on_the_form_are_the_ones_in_effect_and_the_saved_settings_stay()
    {
        var saved = Settings("phone", "tv");

        var draft = ProfileComboDraft.Of(saved, "phone", _own);

        draft.ProfileId.ShouldBe("phone");
        ComboEdits.InEffect(draft.Settings, CloseGame, draft.ProfileId).ShouldBe(_shouldersY);
        ComboEdits.HasOwn(draft.Settings, CloseGame, "tv").ShouldBeFalse();
        ComboEdits.HasOwn(saved, CloseGame, "phone").ShouldBeFalse();
    }

    [Fact]
    public void Combos_removed_on_the_form_hide_the_saved_ones()
    {
        var saved = ComboEdits.WithCombo(Settings("phone"), CloseGame, _shouldersY, "phone");

        var draft = ProfileComboDraft.Of(saved, "phone", combos: null);

        ComboEdits.HasOwn(draft.Settings, CloseGame, draft.ProfileId).ShouldBeFalse();
        ComboEdits.HasOwn(saved, CloseGame, "phone").ShouldBeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("deleted")]
    public void A_profile_never_saved_can_have_combos_too(string? profileId)
    {
        // "new" is taken on purpose: the stand-in may not land on a real profile.
        var saved = Settings("new");

        var draft = ProfileComboDraft.Of(saved, profileId, _own);

        draft.ProfileId.ShouldNotBe("new");
        ComboEdits.InEffect(draft.Settings, CloseGame, draft.ProfileId).ShouldBe(_shouldersY);
        ComboEdits.HasOwn(draft.Settings, CloseGame, "new").ShouldBeFalse();
        SettingsValidator.Validate(draft.Settings).IsValid.ShouldBeTrue();
        saved.Profiles.Count.ShouldBe(1);
    }

    [Fact]
    public void A_change_over_the_draft_gives_the_combos_the_form_holds_next()
    {
        var draft = ProfileComboDraft.Of(Settings("phone"), "phone", _own);

        draft.CombosIn(ComboEdits.UseGlobal(draft.Settings, CloseGame, draft.ProfileId)).ShouldBeNull();
        draft.CombosIn(draft.Settings).ShouldBe(_own);
    }
}
