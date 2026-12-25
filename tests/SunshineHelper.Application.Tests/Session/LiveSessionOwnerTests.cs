using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Session;

/// <summary>REF9 (ADR 0069): the only one that changes what the app knows about the stream in progress.</summary>
public class LiveSessionOwnerTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 23, 20, 0, 0, TimeSpan.Zero);

    private static readonly ProcessIdentity _charlie = new(4321, "Charlie", _now.AddMinutes(-5));
    private readonly ListDiagnosticLog _log = new();
    private readonly LiveSessionOwner _owner;

    public LiveSessionOwnerTests() => _owner = new LiveSessionOwner(_log);

    [Fact]
    public void It_begins_knowing_nothing_and_says_nothing()
    {
        _owner.Current.ShouldBe(LiveSession.Empty);
        _log.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void What_is_noted_can_be_read_in_the_same_call()
    {
        LiveSession known = LiveSession.Empty;

        _owner.StreamStarting("Tablet", "Sofá", curtain: true);
        _owner.Current.ShouldBe(known = LiveSessionRule.StreamStarting(known, "Tablet", "Sofá", curtain: true));

        _owner.PlayniteAnswered(gameOpen: true);
        _owner.Current.ShouldBe(known = LiveSessionRule.PlayniteAnswered(known, gameOpen: true));

        _owner.GameStillOpen("Echo", "EA", @"C:\Games\Echo", "echo.png");
        _owner.Current.ShouldBe(known = LiveSessionRule.GameStillOpen(known, "Echo", "EA", @"C:\Games\Echo", "echo.png"));

        _owner.ProfileApplied();
        _owner.Current.ShouldBe(known = LiveSessionRule.ProfileApplied(known));

        _owner.GameStarting("Delta", "Steam", @"C:\Games\Delta", "delta.png");
        _owner.Current.ShouldBe(known = LiveSessionRule.GameStarting(known, "Delta", "Steam", @"C:\Games\Delta", "delta.png"));

        _owner.StartCancelled();
        _owner.Current.ShouldBe(known = LiveSessionRule.StartCancelled(known));

        _owner.DesktopOpened();
        _owner.Current.ShouldBe(known = LiveSessionRule.DesktopOpened(known));

        _owner.DesktopClosed();
        _owner.Current.ShouldBe(known = LiveSessionRule.DesktopClosed(known));

        _owner.GameNamed("Echo");
        _owner.Current.ShouldBe(known = LiveSessionRule.GameNamed(known, "Echo"));

        _owner.GameStopped(_now);
        _owner.Current.ShouldBe(known = LiveSessionRule.GameStopped(known, _now));

        _owner.GameOnScreen(_charlie, 98765);
        _owner.Current.ShouldBe(known = LiveSessionRule.GameOnScreen(known, _charlie, 98765));

        _owner.GameWindowGone(_now);
        _owner.Current.ShouldBe(known = LiveSessionRule.GameWindowGone(known, _now));

        _owner.PlayniteLeft();
        _owner.Current.ShouldBe(known = LiveSessionRule.PlayniteLeft(known));

        _owner.GameOnScreen(_charlie, 98765);
        _owner.GameUnwatched();
        _owner.Current.ShouldBe(known, "nobody knows of a window again");

        _owner.GameClosing("Fox");
        _owner.Current.ShouldBe(known = LiveSessionRule.GameClosing(known, "Fox"));

        _owner.CloseRequested(_charlie, _now);
        _owner.Current.ShouldBe(known = LiveSessionRule.CloseRequested(known, _charlie, _now));

        _owner.EndingReached(EndSessionStage.ClosingGame);
        _owner.Current.ShouldBe(known = LiveSessionRule.EndingReached(known, EndSessionStage.ClosingGame));

        var holder = new LiveHolder(_charlie, "Charlie", Question: new LiveGameQuestion(GameQuestion.HoldsStream, _now));
        _owner.EndingHeldBy(holder);
        _owner.Current.ShouldBe(known = LiveSessionRule.EndingHeldBy(known, holder));

        LiveHolder fewer = holder with { Name = "Delta" };
        _owner.EndingAsksAbout(fewer);
        _owner.Current.ShouldBe(known = LiveSessionRule.EndingAsksAbout(known, fewer));

        _owner.EndingAnswered();
        _owner.Current.ShouldBe(known = LiveSessionRule.EndingAnswered(known));

        _owner.EndingFinished(ended: false);
        _owner.Current.ShouldBe(known = LiveSessionRule.EndingFinished(known, ended: false));

        _owner.StoreInFront(CurtainLauncher.Steam, 3000);
        _owner.Current.ShouldBe(known = LiveSessionRule.StoreInFront(known, CurtainLauncher.Steam, 3000));

        _owner.StoreLeftFront();
        _owner.Current.ShouldBe(known = LiveSessionRule.StoreLeftFront(known));

        _owner.StoreHidden(CurtainLauncher.Ea, 3100);
        _owner.Current.ShouldBe(known = LiveSessionRule.StoreHidden(known, CurtainLauncher.Ea, 3100));

        _owner.ScreenChanged(LiveScreens.Overlay, shown: true);
        _owner.Current.ShouldBe(known = LiveSessionRule.ScreenChanged(known, LiveScreens.Overlay, shown: true));

        _owner.ScreenChanged(LiveScreens.Overlay, shown: false);
        _owner.Current.ShouldBe(known = LiveSessionRule.ScreenChanged(known, LiveScreens.Overlay, shown: false));

        _owner.StreamEnded();
        _owner.Current.ShouldBe(LiveSessionRule.StreamEnded(known));
    }

    [Fact]
    public void The_log_tells_how_a_game_leaves_and_how_far_the_end_of_the_session_is()
    {
        _owner.StreamStarting("Tablet", "Sofá", curtain: true);
        _owner.GameStarting("Delta", "Steam", @"C:\Games\Delta", "delta.png");
        _log.Entries.Clear();
        _log.Coded.Clear();

        _owner.GameOnScreen(_charlie, 98765);
        _owner.GameUnwatched();
        _owner.GameOnScreen(_charlie, 98765);
        _owner.GameWindowGone(_now);
        _owner.PlayniteLeft();
        _owner.GameClosing(null);
        _owner.CloseRequested(_charlie, _now);
        _owner.EndingReached(EndSessionStage.ClosingGame);
        _owner.EndingReached(EndSessionStage.ClosingPlaynite);
        _owner.EndingHeldBy(new LiveHolder(_charlie, "Charlie", Question: new LiveGameQuestion(GameQuestion.HoldsStream, _now)));
        _owner.EndingAnswered();
        _owner.EndingHeldBy(null);
        _owner.EndingReached(EndSessionStage.EndingStream);
        _owner.EndingFinished(ended: true);
        _owner.EndingFinished(ended: false);

        const string Known = "stream=applying; game=named; folder=known; in-playnite=yes; ";
        const string Unnamed = "stream=applying; game=unknown; folder=known; in-playnite=yes; ";
        const string Rest = "; store=unknown; screen=None";
        _log.Lines(DiagnosticEvents.LiveSessionChanged).ShouldBe(
        [
            "game on screen: " + Known + "window=watched; close=no; ending=no" + Rest,
            "game no longer watched: " + Known + "window=unknown; close=no; ending=no" + Rest,
            "game on screen: " + Known + "window=watched; close=no; ending=no" + Rest,
            "game window gone: " + Known + "window=gone; close=no; ending=no" + Rest,
            "Playnite left: " + Known + "window=unknown; close=no; ending=no" + Rest,
            "game closing: " + Unnamed + "window=unknown; close=no; ending=no" + Rest,
            "close requested: " + Unnamed + "window=unknown; close=requested; ending=no" + Rest,
            "ending the session: " + Unnamed + "window=unknown; close=requested; ending=ClosingGame" + Rest,
            "ending the session: " + Unnamed + "window=unknown; close=requested; ending=ClosingPlaynite" + Rest,
            "stream held: " + Unnamed + "window=unknown; close=requested; ending=ClosingPlaynite(asking)" + Rest,
            "stream held, answered: " + Unnamed + "window=unknown; close=requested; ending=ClosingPlaynite(held)" + Rest,
            "stream held: " + Unnamed + "window=unknown; close=requested; ending=ClosingPlaynite" + Rest,
            "ending the session: " + Unnamed + "window=unknown; close=requested; ending=EndingStream" + Rest,
            "ending finished: " + Unnamed + "window=unknown; close=requested; ending=no" + Rest,
        ]);
        _log.Entries.ShouldAllBe(entry => !entry.Message.Contains("Charlie", StringComparison.Ordinal)
            && !entry.Message.Contains("4321", StringComparison.Ordinal) && !entry.Message.Contains("98765", StringComparison.Ordinal));
    }

    [Fact]
    public void The_log_tells_what_was_known_after_each_event()
    {
        _owner.StreamStarting("Tablet", "Sofá", curtain: true);
        _owner.PlayniteAnswered(gameOpen: false);
        _owner.ProfileApplied();
        _owner.GameStarting("Delta", "Steam", @"C:\Games\Delta", "delta.png");
        _owner.StartCancelled();
        _owner.GameNamed(null);
        _owner.GameStopped(_now);
        _owner.StreamEnded();

        _log.Lines(DiagnosticEvents.LiveSessionChanged).ShouldBe(
        [
            "stream starting: stream=applying; game=unknown; folder=unknown; in-playnite=unknown; window=unknown; close=no; ending=no; store=unknown; screen=None",
            "Playnite answered: stream=applying; game=unknown; folder=unknown; in-playnite=no; window=unknown; close=no; ending=no; store=unknown; screen=None",
            "profile applied: stream=applied; game=unknown; folder=unknown; in-playnite=no; window=unknown; close=no; ending=no; store=unknown; screen=None",
            "game starting: stream=applied; game=named; folder=known; in-playnite=yes; window=unknown; close=no; ending=no; store=unknown; screen=None",
            "start cancelled: stream=applied; game=named; folder=known; in-playnite=no; window=unknown; close=no; ending=no; store=unknown; screen=None",
            "game named: stream=applied; game=unknown; folder=known; in-playnite=no; window=unknown; close=no; ending=no; store=unknown; screen=None",
            "game stopped: stream=applied; game=unknown; folder=known; in-playnite=no; window=unknown; close=no; ending=no; store=unknown; screen=None",
            "stream ended: stream=off; game=unknown; folder=known; in-playnite=unknown; window=unknown; close=no; ending=no; store=unknown; screen=None",
        ]);
        _log.Entries.ShouldAllBe(entry => entry.Area == "session" && entry.Level == DiagnosticLevel.Info);
        DiagnosticEvents.LiveSessionChanged.Id.ShouldBe(1010, "docs/adr/0069, rule 7");
    }

    [Fact]
    public void The_log_tells_where_the_store_is_and_what_the_app_shows()
    {
        _owner.ScreenChanged(LiveScreens.Curtain, shown: true);
        _owner.StoreHidden(CurtainLauncher.Steam, 98765);
        _owner.StoreLeftFront();
        _owner.StoreInFront(CurtainLauncher.Steam, 98765);
        _owner.ScreenChanged(LiveScreens.Overlay, shown: true);
        _owner.StoreLeftFront();
        _owner.ScreenChanged(LiveScreens.Curtain, shown: false);

        const string Known = "stream=off; game=unknown; folder=unknown; in-playnite=unknown; window=unknown; close=no; ending=no; ";
        _log.Lines(DiagnosticEvents.LiveSessionChanged).ShouldBe(
        [
            "screen changed: " + Known + "store=unknown; screen=Curtain",
            "store hidden: " + Known + "store=hidden; screen=Curtain",
            "store in front: " + Known + "store=in-front; screen=Curtain",
            "screen changed: " + Known + "store=in-front; screen=Curtain, Overlay",
            "store left the front: " + Known + "store=unknown; screen=Curtain, Overlay",
            "screen changed: " + Known + "store=unknown; screen=Overlay",
        ]);
        _log.Entries.ShouldAllBe(entry => !entry.Message.Contains("Steam", StringComparison.Ordinal) && !entry.Message.Contains("98765", StringComparison.Ordinal));
    }

    [Fact]
    public void What_was_already_known_leaves_no_line()
    {
        _owner.ProfileApplied();
        _owner.StreamEnded();
        _log.Entries.ShouldBeEmpty("there was no stream");

        _owner.StreamStarting("Tablet", "Sofá", curtain: true);
        _owner.GameNamed("Delta");
        _log.Entries.Clear();

        _owner.GameNamed("Delta");

        _log.Entries.ShouldBeEmpty();
    }

    // The curtain, closing a game and the overlay live on different threads.
    [Fact]
    public void Two_events_at_the_same_moment_are_both_kept_and_told_in_order()
    {
        const int Rounds = 3000;
        LiveSessionOwner owner = _owner;
        List<string> last = [];
        using var gate = new Barrier(2, _ =>
        {
            // Between two rounds: how the last one ended, and a new stream for the next.
            if (_log.Entries.Count > 0)
            {
                last.Add(_log.Entries[^1].Message);
                _log.Entries.Clear();
            }

            owner.StreamStarting("Tablet", "Sofá", curtain: true);
        });
        void Repeat(Action note)
        {
            for (int round = 0; round <= Rounds; round++)
            {
                gate.SignalAndWait(TestContext.Current.CancellationToken);
                note();
            }
        }

        var other = new Thread(() => Repeat(() => owner.PlayniteAnswered(gameOpen: true)));
        other.Start();
        Repeat(owner.ProfileApplied);
        other.Join();

        last.Count.ShouldBe(Rounds);
        last.ShouldAllBe(line => line.EndsWith(": stream=applied; game=unknown; folder=unknown; in-playnite=yes; window=unknown; close=no; ending=no; store=unknown; screen=None", StringComparison.Ordinal));
    }
}
