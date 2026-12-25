using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>CE2: the way out written on the curtain, on B: when the controller is read, what B does in each curtain, and what stays as
/// it was with the switch off (addendum of docs/adr/0034-transicoes-sem-windows.md).</summary>
public sealed class CurtainExitTests : CurtainServiceTest
{
    public CurtainExitTests() => Switch(on: true);

    private void Switch(bool on) => _settings.Current = Settings() with { Features = new FeatureSettings().With(FeatureCatalog.CurtainExitKey, on) };

    private void Wait(double seconds)
    {
        _time.Now += TimeSpan.FromSeconds(seconds);
        _service.Tick();
    }

    /// <summary>The button, after the bar was on screen long enough for one to count.</summary>
    private void Press(GamepadButtons button, double after = 1.5)
    {
        _service.Buttons(GamepadButtons.None);
        _time.Now += TimeSpan.FromSeconds(after);
        _service.Buttons(button);
    }

    private void StartingForLong()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_playnite);
        _covers = false; // Its "game running" screen: nothing the curtain waits for.
        Wait(15);
    }

    [Fact]
    public void A_start_that_takes_long_shows_the_way_out_and_reads_the_controller()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        Wait(14.5);
        _service.NeedsController.ShouldBeFalse();

        Wait(0.5);
        Wait(0.25);

        _screen.ShouldBe(["show", "update"]);
        _view!.Exit.ShouldBe(CurtainExit.BackToPlaynite);
        _view.Attention.ShouldBeNull();
        _service.NeedsController.ShouldBeTrue();
        _log.Lines(DiagnosticEvents.CurtainExit).ShouldBe(["shows the way out (Launch)"]);
    }

    [Fact]
    public void With_the_switch_off_nothing_shows_up_and_the_controller_is_not_read()
    {
        Switch(on: false);

        StartingForLong();
        Wait(30);

        _screen.ShouldBe(["show"]);
        _view!.Exit.ShouldBeNull();
        _service.NeedsController.ShouldBeFalse();
        _log.Lines(DiagnosticEvents.CurtainExit).ShouldBeEmpty();
    }

    [Fact]
    public void B_takes_the_person_back_to_Playnite_as_a_cancelled_start()
    {
        StartingForLong();
        _env.Calls.Clear();

        Press(GamepadButtons.B);

        _view!.Kind.ShouldBe(CurtainKind.BackToPlaynite);
        _view.Exit.ShouldBeNull();
        _env.Calls.ShouldContain("front:Playnite.FullscreenApp");
        _live.Current.Game.FollowedByPlaynite.ShouldBe(false);
        _service.NeedsController.ShouldBeFalse();
        LauncherLines().Count.ShouldBe(1);
        _log.Lines(DiagnosticEvents.CurtainExit)[^1].ShouldBe("the person goes back to Playnite (B)");

        _covers = true;
        TickTwice();
        _screen[^1].ShouldBe("hide");
        _screen.ShouldNotContain("timeout");
    }

    [Fact]
    public void Nothing_is_closed_or_minimized_by_the_way_out()
    {
        StartingForLong();
        _env.Calls.Clear();

        Press(GamepadButtons.B);

        _env.Calls.ShouldAllBe(call => call.StartsWith("front:", StringComparison.Ordinal));
        _minimized.ShouldBe(0);
    }

    // The game reads the controller behind the curtain: a press meant for it must not cancel its start.
    [Fact]
    public void A_button_pressed_as_the_way_out_shows_up_does_not_answer()
    {
        StartingForLong();

        Press(GamepadButtons.B, after: 0.9);

        _view!.Kind.ShouldBe(CurtainKind.Launch);
        Press(GamepadButtons.B);
        _view!.Kind.ShouldBe(CurtainKind.BackToPlaynite);
    }

    [Theory]
    [InlineData(GamepadButtons.A)]
    [InlineData(GamepadButtons.X)]
    [InlineData(GamepadButtons.Start)]
    public void Only_B_is_the_way_out(GamepadButtons button)
    {
        StartingForLong();

        Press(button);

        _view!.Kind.ShouldBe(CurtainKind.Launch);
        _service.NeedsController.ShouldBeTrue();
        _screen.ShouldBe(["show", "update"]);
    }

    [Fact]
    public void With_the_overlay_open_the_way_out_does_not_hear_the_controller()
    {
        StartingForLong();
        _live.ScreenChanged(LiveScreens.Overlay, shown: true);

        Press(GamepadButtons.B);

        _service.NeedsController.ShouldBeFalse();
        _view!.Kind.ShouldBe(CurtainKind.Launch);
    }

    // Something the app does not know as a question may be waiting for the person (the hidden pointer would leave them stuck).
    [Fact]
    public void B_while_connecting_shows_the_screen_with_the_mouse()
    {
        Connect();
        _env.Focus(_env.Start(301, "setup", _start));
        Wait(15);
        _view!.Exit.ShouldBe(CurtainExit.SeeScreen);
        _env.Calls.Clear();

        Press(GamepadButtons.B);

        _screen[^1].ShouldBe("hide");
        _service.IsActive.ShouldBeFalse();
        _env.Calls.ShouldBeEmpty();
        _cursor.State.ShouldBe(false);
        _log.Lines(DiagnosticEvents.CurtainExit)[^1].ShouldBe("the person asked to see the screen (B)");
        _log.Lines(DiagnosticEvents.CurtainLeft)[^1].ShouldBe("left: the person asked to see the screen");
    }

    [Fact]
    public void The_profile_applied_after_that_does_not_bring_the_curtain_back()
    {
        Connect();
        Wait(15);
        Press(GamepadButtons.B);
        _screen.Clear();

        _service.StreamApplied(true);

        _screen.ShouldBeEmpty();
        _live.Current.Stream!.Applied.ShouldBeTrue();
    }

    [Fact]
    public void B_while_a_game_closes_leaves_it_closing_behind_Playnite()
    {
        List<string> answers = [];
        _service.GameAnswered += (process, answer) => answers.Add(process.Name + ":" + answer);
        StreamingWithoutCurtain();
        _env.Focus(_game);
        _service.CloseStarted("Delta");
        _live.CloseRequested(_game, _time.Now);
        _service.CloseSettled(false, stillClosing: true);
        Wait(18);
        _view!.Exit.ShouldBe(CurtainExit.BackToPlaynite);
        LiveCloseRequest? request = _live.Current.Game.CloseRequest;

        Press(GamepadButtons.B);

        _view.Kind.ShouldBe(CurtainKind.BackToPlaynite);
        answers.ShouldBeEmpty();
        _live.Current.Game.CloseRequest.ShouldBe(request, "whoever closes the game still follows it");
        _log.Lines(DiagnosticEvents.CurtainExit)[^1].ShouldBe("the person goes back to Playnite (B)");

        // Playnite still says the game is running: that is no reason to keep the person covered any more.
        _env.Focus(_playnite);
        TickTwice();
        _service.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void The_question_about_a_store_has_the_way_out_on_B()
    {
        AskAboutSteam();

        _view!.Attention.ShouldBe(CurtainLauncher.Steam);
        _view.Exit.ShouldBe(CurtainExit.BackToPlaynite);
        Press(GamepadButtons.B);

        _view!.Kind.ShouldBe(CurtainKind.BackToPlaynite);
        _view.Attention.ShouldBeNull();
        _log.Lines(DiagnosticEvents.CurtainLauncher).ShouldNotContain("keeps waiting (B)");
    }

    [Fact]
    public void A_on_the_question_about_a_store_still_shows_it()
    {
        AskAboutSteam();

        Press(GamepadButtons.A);

        _screen[^2..].ShouldBe(["hide", "retracted"]);
    }

    [Fact]
    public void A_press_as_the_question_about_a_store_shows_up_does_not_answer_it()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steam", _start));
        _service.Tick();
        for (int second = 1; second <= 8; second++)
        {
            Wait(1);
        }

        _view!.Attention.ShouldBe(CurtainLauncher.Steam);
        Press(GamepadButtons.B, after: 0.9);

        _view.Attention.ShouldBe(CurtainLauncher.Steam);
        _view.Kind.ShouldBe(CurtainKind.Launch);
    }

    [Fact]
    public void A_hidden_store_is_asked_about_at_the_same_time_as_the_way_out()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steam", _start));
        _service.Tick();
        _env.Focus(_playnite);
        _covers = false;

        Wait(15);

        _view!.Attention.ShouldBe(CurtainLauncher.Steam);
        _screen.ShouldBe(["show", "update"], "one bar, drawn once");
    }

    // D-LOJA-FECHADA-CORTINA, as on 2026-12-23: the person opened the store and closed it without starting the game.
    [Fact]
    public void Closing_the_store_brings_the_curtain_back_with_the_way_out_and_B_goes_to_Playnite()
    {
        AskAboutSteam();
        Press(GamepadButtons.A);
        _service.Tick();
        _service.NeedsController.ShouldBeFalse("the person uses the store");
        _screen.Clear();
        _env.Focus(_playnite);
        _covers = false;

        Wait(3);

        _screen.ShouldBe(["show", "no-retracted"]);
        _view!.Attention.ShouldBeNull();
        _view.Exit.ShouldBe(CurtainExit.BackToPlaynite);
        _service.NeedsController.ShouldBeTrue();
        _cursor.State.ShouldBe(true);

        Press(GamepadButtons.B);

        _view!.Kind.ShouldBe(CurtainKind.BackToPlaynite);
        _live.Current.Game.FollowedByPlaynite.ShouldBe(false);
    }

    [Fact]
    public void With_no_game_30_seconds_after_the_store_the_curtain_goes_to_Playnite_by_itself()
    {
        AskAboutSteam();
        Press(GamepadButtons.A);
        _env.Focus(_playnite);
        _covers = false;
        Wait(3);

        Wait(29.75);
        _view!.Kind.ShouldBe(CurtainKind.Launch);
        Wait(0.25);

        _view.Kind.ShouldBe(CurtainKind.BackToPlaynite);
        _screen.ShouldContain("timeout");
    }

    // What is written on the screen is what the button does, whatever the switch says by then.
    [Fact]
    public void Turning_the_switch_off_with_the_way_out_on_screen_keeps_its_button()
    {
        StartingForLong();
        Switch(on: false);
        _service.Tick();

        Press(GamepadButtons.B);

        _view!.Kind.ShouldBe(CurtainKind.BackToPlaynite);
    }
}
