using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>A shortcut chosen on the Shortcuts tab of the open overlay (REF1): the keys go out only after the overlay
/// closed, and "close window" over an administrator game takes the way of the close-game combo.</summary>
public sealed class OverlayShortcutTests : OverlayHostTest
{
    /// <summary>Opens the overlay with one shortcut only and sends it.</summary>
    /// <param name="beforeTheKeys">Runs with the overlay already closed, before the 250 ms are over.</param>
    private void Send(KeyShortcut shortcut, bool closeGameOn = true, Action? beforeTheKeys = null)
    {
        AppSettings settings = Services.Settings.Current;
        Services.Settings.Publish(settings with
        {
            Shortcuts = new ShortcutsSettings { Items = [shortcut] },
            Controller = settings.Controller with { CloseGame = settings.Controller.CloseGame with { Enabled = closeGameOn } },
        });
        Host.Open();
        Step();
        GoTo(OverlayScreen.Shortcuts);
        Journal.Clear();
        Press(GamepadButtons.A);
        beforeTheKeys?.Invoke();
        Clock.Advance(TimeSpan.FromMilliseconds(250));
    }

    private static KeyShortcut CloseWindow => new() { Id = "closeWindow", Name = "Close", Keys = ["Alt", "F4"] };

    [Fact]
    public void Close_window_over_a_common_game_sends_the_keys()
    {
        Start();

        Send(CloseWindow);

        Host.IsOpen.ShouldBeFalse();
        Journal[^1].ShouldBe("keys");
        Logged("sent 'Close' (Alt + F4)").ShouldBeTrue();
    }

    [Fact]
    public void Close_window_over_an_administrator_game_asks_the_task_and_sends_no_keys()
    {
        // Windows drops the keys of this app on the way to a window that runs as administrator.
        Start();
        Env.DeniesClose.Add(Game.Id);

        Send(CloseWindow);

        Journal.ShouldNotContain("keys");
        Journal.ShouldContain("task:Close:200");
    }

    [Fact]
    public void Close_window_over_an_administrator_game_with_the_close_game_combo_off_does_nothing_and_says_why()
    {
        Start();
        Env.DeniesClose.Add(Game.Id);

        Send(CloseWindow, closeGameOn: false);

        Journal.ShouldNotContain("keys");
        Journal.ShouldNotContain("task:Close:200");
        Warned("the shortcut keys cannot reach it").ShouldBeTrue();
    }

    [Fact]
    public void Another_shortcut_never_takes_the_way_of_the_close_game_combo()
    {
        Start();
        Env.DeniesClose.Add(Game.Id);

        Send(new KeyShortcut { Id = "escape", Name = "Esc", Keys = ["Esc"] });

        Journal[^1].ShouldBe("keys");
        Journal.ShouldNotContain("task:Close:200");
    }

    [Fact]
    public void An_error_nobody_expected_in_close_window_sends_no_keys()
    {
        Start();
        Env.DeniesClose.Add(Game.Id);

        Send(CloseWindow, beforeTheKeys: () => SessionStore.ThrowOnRead = new InvalidOperationException("no session"));

        Journal.ShouldNotContain("keys");
        Warned("'Close' failed: no session").ShouldBeTrue();
    }

    [Fact]
    public void A_shortcut_with_a_key_that_is_not_known_sends_nothing()
    {
        Start();

        Send(new KeyShortcut { Id = "meu", Name = "Mine", Keys = ["Alt", "Nope"] });

        Journal.ShouldNotContain("keys");
        Warned("'Mine' not sent: it has a key that is not known").ShouldBeTrue();
    }

    [Fact]
    public void Keys_Windows_did_not_take_are_a_warning_in_the_log()
    {
        Start();
        Services.Keyboard.Accepted = 1;

        Send(new KeyShortcut { Id = "escape", Name = "Esc", Keys = ["Esc"] });

        Warned("Windows accepted 1 of 2 key events").ShouldBeTrue();
    }
}
