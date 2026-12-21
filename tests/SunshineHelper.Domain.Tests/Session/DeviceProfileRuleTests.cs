using Shouldly;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Domain.Tests.Session;

/// <summary>The profile the overlay makes for a device that has none (I42, addendum of
/// docs/adr/0023-salvar-no-perfil-pelo-overlay.md).</summary>
public class DeviceProfileRuleTests
{
    private static readonly ClientRequest _fireTv = new() { Name = "Fire TV", Width = 1920, Height = 1080, Fps = 60 };

    private static readonly ClientProfile _default = new()
    {
        Id = "padrao",
        Name = "Padrão",
        Match = new ClientMatchRule { ClientNames = ["Sala"], IpRanges = ["192.0.2.0/24"] },
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.FollowClient },
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.Leave },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.FollowClient },
        },
        RevertOnDisconnect = true,
        LauncherDelayMs = 700,
    };

    private static DesiredEnvironment InUse(int? fps = 60) => new() { Resolution = new Resolution(1920, 1080), FpsLimit = fps };

    [Theory]
    [InlineData(null, false)]
    [InlineData("  ", false)]
    [InlineData("sala", false)]
    [InlineData("Fire TV", true)]
    public void Only_a_named_device_without_a_profile_can_get_one(string? name, bool expected)
    {
        var client = new ClientRequest { Name = name };

        DeviceProfileRule.CanCreate([_default], client).ShouldBe(expected);
        (DeviceProfileRule.Build([_default], client, InUse(), "padrao") is not null).ShouldBe(expected);
    }

    [Fact]
    public void It_copies_the_profile_in_use_for_this_device_only()
    {
        var plan = DeviceProfileRule.Build([_default], _fireTv, InUse(), "padrao")!;

        plan.BaseName.ShouldBe("Padrão");
        var made = plan.Save.Profile;
        made.Id.ShouldBe("fire-tv");
        made.Name.ShouldBe("Fire TV");
        made.Match.ClientNames.ShouldBe(["Fire TV"]);
        made.Match.IpRanges.ShouldBeEmpty();
        made.Display.ShouldBe(_default.Display);
        made.RevertOnDisconnect.ShouldBeTrue();
        made.LauncherDelayMs.ShouldBe(700);
    }

    [Fact]
    public void What_was_changed_by_hand_goes_in_and_no_limit_stays_out()
    {
        var plan = DeviceProfileRule.Build([_default], _fireTv, InUse(fps: 0) with { Hdr = true }, "padrao")!;

        plan.Save.Profile.Display.Hdr.ShouldBe(new ProfileValue<bool> { Mode = ProfileValueMode.Fixed, FixedValue = true });
        plan.Save.Profile.Display.FpsLimit.ShouldBe(_default.Display.FpsLimit);
        plan.Save.FpsNoLimitSkipped.ShouldBeTrue();
    }

    [Fact]
    public void Without_a_profile_in_use_it_starts_blank()
    {
        var plan = DeviceProfileRule.Build([_default], _fireTv, InUse(fps: null), baseProfileId: null)!;

        plan.BaseName.ShouldBeNull();
        plan.Save.Profile.Match.ClientNames.ShouldBe(["Fire TV"]);
        plan.Save.Profile.Display.Resolution.Mode.ShouldBe(ProfileValueMode.FollowClient);
    }

    [Fact]
    public void An_id_already_taken_gets_a_number() =>
        DeviceProfileRule.Build([_default with { Id = "fire-tv" }], _fireTv, InUse(), "fire-tv")!.Save.Profile.Id.ShouldBe("fire-tv-2");

    [Fact]
    public void A_name_with_a_comma_is_still_one_device() =>
        DeviceProfileRule.Build([], new ClientRequest { Name = "TV, quarto" }, InUse(), null)!.Save.Profile.Match.ClientNames.ShouldBe(["TV, quarto"]);
}
