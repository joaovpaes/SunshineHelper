using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The stream ends between the A that chose an action and that A being let go (REF1): the overlay closes on
/// its own, the game runs again and the action does not happen any more.</summary>
public sealed class OverlayStreamEndsDuringActionTests : OverlayHostTest
{
    private const int PlayniteWindow = 4000;

    private void OpenHome()
    {
        Start(playniteLauncher: true);
        Services.CanEnd = true;
        Services.Playnite.Record(@"D:\Games\Charlie");
        Services.Playnite.Search.InFolder.Add(new(Game, GameWindow, Elevated: false));
        Host.Open();
        Step();
    }

    /// <summary>Holds A down while the stream ends, then lets it go.</summary>
    private void PressAWhileTheStreamEnds()
    {
        Journal.Clear();
        Env.Calls.Clear();
        Services.Gamepad.Held = GamepadButtons.A;
        Step();
        Host.IsOpen.ShouldBeTrue();

        SessionStore.Content = null;
        Clock.Advance(TimeSpan.FromSeconds(1));
        Frame.Fire();
        Journal.ShouldBe(["surface:close"]);

        Services.Gamepad.Held = GamepadButtons.None;
        Clock.Advance(TimeSpan.FromMilliseconds(16));
        Host.IsOpen.ShouldBeFalse();
        Services.Pause.IsPaused.ShouldBeFalse();
    }

    [Fact]
    public void Close_the_game_does_not_close_it()
    {
        OpenHome();
        Choose(OverlayItem.CloseGame);

        PressAWhileTheStreamEnds();

        Journal.ShouldBe(["surface:close", "unfreeze:200", "focus:2000"]);
        Env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));
        Services.CloseGameAlert!.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
        Logged("close the game: ").ShouldBeFalse();
    }

    [Fact]
    public void End_session_does_not_run()
    {
        OpenHome();
        Choose(OverlayItem.EndSession);

        PressAWhileTheStreamEnds();

        Journal.ShouldNotContain("app:end-session");
        Journal.ShouldContain("unfreeze:200");
    }

    [Fact]
    public void Back_to_Playnite_does_not_bring_it_forward()
    {
        OpenHome();
        Show(Env.Start(100, "Playnite.FullscreenApp", Game.StartedAt.AddMinutes(-5)), PlayniteWindow);
        Surface.Model!.Selected.ShouldBe(OverlayItem.BackToPlaynite);

        PressAWhileTheStreamEnds();

        Journal.ShouldNotContain("focus:4000");
        Journal.ShouldContain("unfreeze:200");
    }

    [Fact]
    public void The_game_chosen_on_the_Windows_tab_only_gets_the_focus_the_closing_gives_back()
    {
        OpenHome();
        Show(Game, GameWindow);
        GoTo(OverlayScreen.Windows);

        PressAWhileTheStreamEnds();

        Journal.ShouldNotContain("restore:2000");
        Journal.Count(line => line == "focus:2000").ShouldBe(1);
    }

    [Fact]
    public void The_next_opening_answers_the_buttons_as_always()
    {
        string? session = SessionStore.Content;
        OpenHome();
        Show(Game, GameWindow);
        GoTo(OverlayScreen.Windows);
        PressAWhileTheStreamEnds();
        SessionStore.Content = session;

        Host.Open();
        Step();
        Press(GamepadButtons.RightShoulder);

        Surface.View!.Busy.ShouldBeFalse();
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Profiles);
    }
}
