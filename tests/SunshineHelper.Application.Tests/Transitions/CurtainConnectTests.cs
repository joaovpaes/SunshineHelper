using Shouldly;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>The curtain of the connection: what brings it, what it waits for and every way out.</summary>
public sealed class CurtainConnectTests : CurtainServiceTest
{
    [Fact]
    public void Connection_covers_until_Playnite_is_in_front_twice()
    {
        Connect();

        _screen.ShouldBe(["show"]);
        _view!.Kind.ShouldBe(CurtainKind.Connect);
        _view.Steps.Select(step => step.Text).ShouldBe([CurtainStepText.Resolution, CurtainStepText.HdrOn, CurtainStepText.FpsLimit, CurtainStepText.PlayniteFullScreen]);
        _view.Steps[0].Argument.ShouldBe("1920 × 1080");

        _service.StreamApplied(true);
        _view.Steps[0].State.ShouldBe(CurtainStepState.Done);

        _env.Focus(_playnite);
        _service.Tick();
        _service.IsActive.ShouldBeTrue();
        _service.Tick();

        _screen.ShouldBe(["show", "update", "hide"]);
        _service.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void Resuming_with_the_game_open_leaves_once_the_session_is_applied()
    {
        _fakes.Record(@"C:\Games\Delta");
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: true));
        Connect();
        _env.Focus(_game);

        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("the screen may still be changing");

        _service.StreamApplied(true);
        _service.Tick();
        _service.Tick();

        _screen[^1].ShouldBe("hide");
        _log.Entries.ShouldContain(entry => entry.Message == "left: the running game is in front");
    }

    [Fact]
    public void Connecting_does_not_leave_for_a_program_that_is_not_the_running_game()
    {
        _fakes.Record(@"C:\Games\Delta");
        Connect();
        _service.StreamApplied(true);
        _env.Focus(_game);

        _service.Tick();
        _service.Tick();

        _service.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void The_loading_picture_of_Playnite_does_not_count_as_ready()
    {
        Connect();
        _env.Focus(_playnite);
        _covers = false;

        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("the desktop still shows around the loading picture");

        _covers = true;
        _service.Tick();
        _service.Tick();

        _screen.ShouldBe(["show", "hide"]);
    }

    [Fact]
    public void A_question_of_Playnite_in_front_sends_the_curtain_away_at_once()
    {
        Connect();
        _env.Focus(_playnite);
        _covers = false;
        _question = true;

        _service.Tick();

        _screen.ShouldBe(["show", "hide"]);
        _service.IsActive.ShouldBeFalse();
        _log.Entries.ShouldContain(entry => entry.Message == "left: a window asks something (Playnite.FullscreenApp)");
    }

    [Fact]
    public void A_question_of_a_known_store_still_goes_the_store_way()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steam", _start));
        _question = true;

        _service.Tick();

        _minimized.ShouldBe(1);
        _service.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void Giving_up_says_what_was_in_front()
    {
        Connect();
        _env.Focus(_playnite);
        _covers = false;

        _time.Now += TimeSpan.FromSeconds(60);
        _service.Tick();

        _log.Entries.ShouldContain(entry => entry.Message == "gave up waiting (Connect); in front: Playnite.FullscreenApp");
    }

    [Fact]
    public void A_profile_without_curtain_gets_none_at_all()
    {
        Connect(new() { Show = false });
        _env.Focus(_playnite);
        Notice("starting");
        _service.CloseStarted("Charlie");
        Notice("stopped");

        _screen.ShouldBeEmpty();
        _service.IsActive.ShouldBeFalse();
        _log.Entries.ShouldContain(entry => entry.Message.Contains("not watched"));
    }

    [Fact]
    public void A_session_without_curtain_takes_away_one_left_up()
    {
        Connect();

        Connect(new() { Show = false });

        _screen.ShouldBe(["show", "hide"]);
    }

    [Fact]
    public void A_failed_apply_takes_the_curtain_away()
    {
        Connect();

        _service.StreamApplied(false);

        _screen.ShouldBe(["show", "hide"]);
    }

    [Fact]
    public void The_limit_leaves_with_a_notice()
    {
        Connect();

        _time.Now += TimeSpan.FromSeconds(61);
        _service.Tick();

        _screen.ShouldBe(["show", "timeout", "hide"]);
    }

    [Fact]
    public void An_old_curtain_switch_set_to_off_no_longer_turns_it_off()
    {
        _settings.Current = Settings(oldSwitch: false);

        Connect();

        _screen.ShouldBe(["show"]);
    }

    [Fact]
    public void The_end_of_the_stream_takes_it_away_at_once()
    {
        Connect();

        _service.StreamEnded();

        _screen.ShouldBe(["show", "hide"]);
    }
}
