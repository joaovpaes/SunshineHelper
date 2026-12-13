using Shouldly;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>E18t-2b: "See the curtain" draws the connection curtain from the editor's fields, saved or not.</summary>
public sealed class CurtainPreviewTests
{
    private static readonly ProfileFormInput _fixedValues = new()
    {
        Name = "  Living room  ",
        ResolutionMode = ProfileValueMode.Fixed,
        ResolutionText = "3840x2160",
        HdrMode = ProfileValueMode.Fixed,
        HdrOn = true,
        FpsMode = ProfileValueMode.Fixed,
        FpsText = " 60 ",
    };

    [Fact]
    public void It_is_the_connection_curtain_of_the_device_with_the_profile_card()
    {
        var input = _fixedValues with { Card = new() { IconId = "laptop", ColorId = 3 } };

        CurtainView view = CurtainPreview.Connect(input, "Tablet", "card.jpg");

        view.Kind.ShouldBe(CurtainKind.Connect);
        view.Device.ShouldBe("Tablet");
        view.Profile.ShouldBe("Living room");
        view.Card.ShouldBe(new CurtainCard("laptop", 3, "card.jpg"));
        view.Attention.ShouldBeNull();
    }

    [Fact]
    public void The_fixed_values_are_done_and_Playnite_is_under_way()
    {
        CurtainView view = CurtainPreview.Connect(_fixedValues, "Tablet", null);

        view.Steps.ShouldBe(
        [
            new(CurtainStepText.Resolution, CurtainStepState.Done, "3840 × 2160"),
            new(CurtainStepText.HdrOn, CurtainStepState.Done),
            new(CurtainStepText.FpsLimit, CurtainStepState.Done, "60"),
            new(CurtainStepText.PlayniteFullScreen, CurtainStepState.Running),
        ]);
    }

    [Theory]
    [InlineData(ProfileValueMode.FollowClient)]
    [InlineData(ProfileValueMode.Leave)]
    public void A_value_the_profile_does_not_fix_has_no_line(ProfileValueMode mode)
    {
        var input = _fixedValues with { ResolutionMode = mode, HdrMode = mode, FpsMode = mode };

        CurtainView view = CurtainPreview.Connect(input, "Tablet", null);

        view.Steps.ShouldHaveSingleItem().Text.ShouldBe(CurtainStepText.PlayniteFullScreen);
    }

    [Fact]
    public void A_value_still_wrong_in_the_form_has_no_line_and_an_empty_name_uses_the_device()
    {
        var input = _fixedValues with { Name = " ", ResolutionText = "38", FpsText = "0", HdrOn = false };

        CurtainView view = CurtainPreview.Connect(input, "Tablet", null);

        view.Profile.ShouldBe("Tablet");
        view.Steps.Select(step => step.Text).ShouldBe([CurtainStepText.HdrOff, CurtainStepText.PlayniteFullScreen]);
    }
}
