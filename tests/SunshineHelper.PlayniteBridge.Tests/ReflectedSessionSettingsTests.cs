using Shouldly;
using Xunit;

namespace SunshineHelper.PlayniteBridge.Tests;

/// <summary>E12c: the extension reaches Playnite's options by their public names (the shape of Playnite 10.67's
/// <c>PlayniteSettings</c>), and changes nothing when the shape is different.</summary>
public sealed class ReflectedSessionSettingsTests
{
    private bool _music;

    private ReflectedSessionSettings Over(object? settings) => new(() => settings, () => _music, v => _music = v);

    [Fact]
    public void Reads_and_writes_the_three_options_by_name()
    {
        PlayniteSettings settings = new();
        ReflectedSessionSettings reflected = Over(settings);

        reflected.TryRead(out SessionValues before).ShouldBeTrue();
        before.ShouldBe(new SessionValues(minimizeAfterGameStartup: true, afterGameClose: 2, shutdownClients: true));

        reflected.TryWrite(SessionValues.ForSession).ShouldBeTrue();

        settings.Fullscreen.MinimizeAfterGameStartup.ShouldBeFalse();
        settings.AfterGameClose.ShouldBe(AfterGameCloseOptions.Restore);
        settings.ClientAutoShutdown.ShutdownClients.ShouldBeFalse();
    }

    [Fact]
    public void Music_goes_through_the_official_api()
    {
        ReflectedSessionSettings reflected = Over(new PlayniteSettings());

        reflected.MusicMuted = true;

        _music.ShouldBeTrue();
        reflected.MusicMuted.ShouldBeTrue();
    }

    [Fact]
    public void Missing_settings_object_reads_nothing() => Over(null).TryRead(out _).ShouldBeFalse();

    [Fact]
    public void A_renamed_option_reads_and_writes_nothing()
    {
        Renamed settings = new();
        ReflectedSessionSettings reflected = Over(settings);

        reflected.TryRead(out _).ShouldBeFalse();
        reflected.TryWrite(SessionValues.ForSession).ShouldBeFalse();
        settings.Fullscreen.MinimizeAfterGameStartup.ShouldBeTrue();
    }

    [Fact]
    public void A_retyped_option_reads_nothing() => Over(new Retyped()).TryRead(out _).ShouldBeFalse();

    [Fact]
    public void An_unknown_after_close_value_is_never_written()
    {
        PlayniteSettings settings = new();

        Over(settings).TryWrite(new SessionValues(minimizeAfterGameStartup: false, afterGameClose: 7, shutdownClients: false)).ShouldBeFalse();

        settings.AfterGameClose.ShouldBe(AfterGameCloseOptions.RestoreOnlyFromUI);
    }

    [Fact]
    public void Not_inside_playnite_there_is_no_settings_object() =>
        ReflectedSessionSettings.FindPlayniteAppSettings().ShouldBeNull();

    // The shape of Playnite 10.67 (source/Playnite/Settings), names and types only.
    public enum AfterGameCloseOptions
    {
        None,
        Restore,
        RestoreOnlyFromUI,
        Exit,
    }

    public sealed class FullscreenSettings
    {
        public bool MinimizeAfterGameStartup { get; set; } = true;
    }

    public sealed class AutoClientShutdownSettings
    {
        public bool ShutdownClients { get; set; } = true;
    }

    public sealed class PlayniteSettings
    {
        public AfterGameCloseOptions AfterGameClose { get; set; } = AfterGameCloseOptions.RestoreOnlyFromUI;

        public FullscreenSettings Fullscreen { get; set; } = new();

        public AutoClientShutdownSettings ClientAutoShutdown { get; set; } = new();
    }

    public sealed class Renamed
    {
        public AfterGameCloseOptions AfterGameCloseOption { get; set; }

        public FullscreenSettings Fullscreen { get; set; } = new();

        public AutoClientShutdownSettings ClientAutoShutdown { get; set; } = new();
    }

    public sealed class Retyped
    {
        public int AfterGameClose { get; set; }

        public FullscreenSettings Fullscreen { get; set; } = new();

        public AutoClientShutdownSettings ClientAutoShutdown { get; set; } = new();
    }
}
