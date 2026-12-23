using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>Making a profile for the device from the overlay (I42, addendum of
/// docs/adr/0023-salvar-no-perfil-pelo-overlay.md): the device streams with the default profile.</summary>
public sealed class OverlayCreateProfileTests : OverlayHostTest
{
    private const string Device = "Fire TV";

    private IReadOnlyList<ClientProfile> Saved => Services.Settings.Current.Profiles;

    private void Open(int? fpsLimit = null, string? defaultId = "tv-4k", string device = Device)
    {
        Start(fpsLimit: fpsLimit, clientName: device);
        Services.Settings.Publish(Services.Settings.Current with { DefaultProfileId = defaultId });
        Host.Open();
        Step();
        Journal.Clear();
    }

    private void GoToCreateRow()
    {
        GoTo(OverlayScreen.Profiles);
        Press(GamepadButtons.DPadDown);
        Press(GamepadButtons.DPadDown);
        Surface.Model!.Profiles!.IsCreateSelected.ShouldBeTrue();
    }

    [Fact]
    public void The_row_makes_the_profile_and_the_session_uses_it()
    {
        Open();
        var before = Saved.ToList();
        GoToCreateRow();
        Surface.Model!.Profiles!.Entries.ShouldNotContain(entry => entry.IsForThisDevice);

        Press(GamepadButtons.A);
        Surface.Model!.NewProfile!.Save.Profile.Name.ShouldBe(Device);
        Saved.Count.ShouldBe(2);

        Press(GamepadButtons.A);

        Saved.Count.ShouldBe(3);
        Saved.Take(2).ShouldBe(before);
        Saved[2].Match.ClientNames.ShouldBe([Device]);
        Services.Settings.Current.DefaultProfileId.ShouldBe("tv-4k");
        Journal.ShouldContain("app:change:fire-tv");
        var profiles = Surface.Model!.Profiles!;
        profiles.NewProfileDevice.ShouldBeNull();
        profiles.Entries[2].IsActive.ShouldBeTrue();
        profiles.Entries[2].IsForThisDevice.ShouldBeTrue();
        profiles.Entries[0].IsForThisDevice.ShouldBeFalse();
        Surface.Model!.Adjust!.Active.ProfileId.ShouldBe("fire-tv");
        Logged("profile created from 'tv-4k'").ShouldBeTrue();
    }

    [Fact]
    public void B_leaves_everything_as_it_was()
    {
        Open();
        GoToCreateRow();
        Press(GamepadButtons.A);

        Press(GamepadButtons.RightShoulder);
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Profiles);
        Press(GamepadButtons.B);

        Surface.Model!.NewProfile.ShouldBeNull();
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Profiles);
        Saved.Count.ShouldBe(2);
        Journal.ShouldNotContain(line => line.StartsWith("app:change", StringComparison.Ordinal));
    }

    [Fact]
    public void X_on_the_settings_tab_makes_the_profile_with_what_was_changed_by_hand()
    {
        Open(fpsLimit: 60);
        var before = Saved[0];
        GoTo(OverlayScreen.Adjust);

        Press(GamepadButtons.X);
        Press(GamepadButtons.A);

        Saved[0].ShouldBe(before);
        Saved[2].Display.FpsLimit.ShouldBe(new ProfileValue<int> { Mode = ProfileValueMode.Fixed, FixedValue = 60 });
        Surface.Model!.Adjust!.CreatesProfile.ShouldBeFalse();
        Surface.Model!.Adjust!.SaveBlock.ShouldBe(AdjustSaveBlock.NothingToSave);
    }

    [Fact]
    public void X_waits_for_a_pending_change()
    {
        Open();
        GoTo(OverlayScreen.Adjust);
        Press(GamepadButtons.DPadRight);

        Press(GamepadButtons.X);

        Surface.Model!.Adjust!.SaveBlock.ShouldBe(AdjustSaveBlock.Pending);
        Surface.Model!.NewProfile.ShouldBeNull();
    }

    [Fact]
    public void With_another_profile_picked_X_saves_as_before()
    {
        Open(fpsLimit: 60, defaultId: "quarto");
        GoTo(OverlayScreen.Adjust);

        Press(GamepadButtons.X);
        Surface.Model!.NewProfile.ShouldBeNull();
        Press(GamepadButtons.A);

        Saved.Count.ShouldBe(2);
        Saved[0].Display.FpsLimit.FixedValue.ShouldBe(60);
    }

    [Fact]
    public void A_device_with_its_own_profile_gets_no_row()
    {
        Start(clientName: Device);
        Services.Settings.Publish(Services.Settings.Current with { Profiles = [.. Saved, Saved[1] with { Id = "meu", Match = new ClientMatchRule { ClientNames = [Device] } }] });
        Host.Open();
        Step();

        Surface.Model!.Profiles!.NewProfileDevice.ShouldBeNull();
    }

    [Fact]
    public void A_profile_made_on_the_pc_meanwhile_is_not_repeated()
    {
        Open();
        GoToCreateRow();
        Press(GamepadButtons.A);
        Services.Settings.Publish(Services.Settings.Current with { Profiles = [.. Saved, Saved[1] with { Id = "meu", Match = new ClientMatchRule { ClientNames = [Device] } }] });

        Press(GamepadButtons.A);

        Saved.Count.ShouldBe(3);
        Surface.Model!.Profiles!.NewProfileDevice.ShouldBeNull();
        Surface.Model!.Profiles!.Entries[2].IsForThisDevice.ShouldBeTrue();
        Journal.ShouldNotContain(line => line.StartsWith("app:change", StringComparison.Ordinal));
    }

    [Fact]
    public void A_base_profile_deleted_meanwhile_creates_nothing()
    {
        Open();
        GoToCreateRow();
        Press(GamepadButtons.A);
        Services.Settings.Publish(Services.Settings.Current with { Profiles = [Saved[1]], DefaultProfileId = null });

        Press(GamepadButtons.A);

        Saved.Count.ShouldBe(1);
        Warned("profile not created").ShouldBeTrue();
    }

    [Fact]
    public void A_file_that_cannot_be_written_changes_nothing()
    {
        Open();
        GoToCreateRow();
        Press(GamepadButtons.A);
        Services.SaveError = new IOException("disk full");

        Press(GamepadButtons.A);

        Saved.Count.ShouldBe(2);
        Surface.Model!.Profiles!.NewProfileDevice.ShouldBe(Device);
        Warned("profile not created").ShouldBeTrue();
    }

    [Fact]
    public void A_session_that_refuses_the_switch_keeps_the_new_profile_for_the_next_stream()
    {
        Open();
        GoToCreateRow();
        Press(GamepadButtons.A);
        Services.ChangeStatus = SessionChangeStatus.Refused;

        Press(GamepadButtons.A);

        Saved.Count.ShouldBe(3);
        Surface.Model!.Profiles!.Entries[0].IsActive.ShouldBeTrue();
        Warned("the session keeps the profile it had").ShouldBeTrue();
    }

    [Fact]
    public void An_error_in_the_switch_keeps_the_new_profile_for_the_next_stream()
    {
        Desktop.Texts["Overlay.NewProfile.CreatedForNext"] = "next time: {0}";
        Open();
        GoToCreateRow();
        Press(GamepadButtons.A);
        Services.OnChange = () => throw new InvalidOperationException("the display is busy");

        Press(GamepadButtons.A);

        Saved.Count.ShouldBe(3);
        Surface.Model!.Profiles!.Entries[0].IsActive.ShouldBeTrue();
        Surface.View!.Note.ShouldBe("next time: " + Device);
        Surface.View.Busy.ShouldBeFalse();
        Warned("the session keeps the profile it had: the display is busy").ShouldBeTrue();
    }
}
