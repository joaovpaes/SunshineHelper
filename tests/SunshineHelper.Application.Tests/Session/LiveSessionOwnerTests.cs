using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Session;

/// <summary>REF9a and REF9b (ADR 0069): the only one that changes what the app knows about the stream in progress.</summary>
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

        _owner.StreamStarting("Tablet", "Sofá");
        _owner.Current.ShouldBe(known = LiveSessionRule.StreamStarting(known, "Tablet", "Sofá"));

        _owner.PlayniteAnswered(gameOpen: true);
        _owner.Current.ShouldBe(known = LiveSessionRule.PlayniteAnswered(known, gameOpen: true));

        _owner.ProfileApplied();
        _owner.Current.ShouldBe(known = LiveSessionRule.ProfileApplied(known));

        _owner.GameStarting("Delta", "Steam", @"C:\Games\Delta", "delta.png");
        _owner.Current.ShouldBe(known = LiveSessionRule.GameStarting(known, "Delta", "Steam", @"C:\Games\Delta", "delta.png"));

        _owner.StartCancelled();
        _owner.Current.ShouldBe(known = LiveSessionRule.StartCancelled(known));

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

        _owner.EndingFinished();
        _owner.Current.ShouldBe(known = LiveSessionRule.EndingFinished(known));

        _owner.StreamEnded();
        _owner.Current.ShouldBe(LiveSessionRule.StreamEnded(known));
    }

    [Fact]
    public void The_log_tells_how_a_game_leaves_and_how_far_the_end_of_the_session_is()
    {
        _owner.StreamStarting("Tablet", "Sofá");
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
        _owner.EndingReached(EndSessionStage.EndingStream);
        _owner.EndingFinished();

        const string Known = "stream=applying; game=named; folder=known; in-playnite=yes; ";
        const string Unnamed = "stream=applying; game=unknown; folder=known; in-playnite=yes; ";
        _log.Lines(DiagnosticEvents.LiveSessionChanged).ShouldBe(
        [
            "game on screen: " + Known + "window=watched; close=no; ending=no",
            "game no longer watched: " + Known + "window=unknown; close=no; ending=no",
            "game on screen: " + Known + "window=watched; close=no; ending=no",
            "game window gone: " + Known + "window=gone; close=no; ending=no",
            "Playnite left: " + Known + "window=unknown; close=no; ending=no",
            "game closing: " + Unnamed + "window=unknown; close=no; ending=no",
            "close requested: " + Unnamed + "window=unknown; close=requested; ending=no",
            "ending the session: " + Unnamed + "window=unknown; close=requested; ending=ClosingGame",
            "ending the session: " + Unnamed + "window=unknown; close=requested; ending=ClosingPlaynite",
            "ending the session: " + Unnamed + "window=unknown; close=requested; ending=EndingStream",
            "ending finished: " + Unnamed + "window=unknown; close=requested; ending=no",
        ]);
        _log.Entries.ShouldAllBe(entry => !entry.Message.Contains("Charlie", StringComparison.Ordinal)
            && !entry.Message.Contains("4321", StringComparison.Ordinal) && !entry.Message.Contains("98765", StringComparison.Ordinal));
    }

    [Fact]
    public void The_log_tells_what_was_known_after_each_event()
    {
        _owner.StreamStarting("Tablet", "Sofá");
        _owner.PlayniteAnswered(gameOpen: false);
        _owner.ProfileApplied();
        _owner.GameStarting("Delta", "Steam", @"C:\Games\Delta", "delta.png");
        _owner.StartCancelled();
        _owner.GameNamed(null);
        _owner.GameStopped(_now);
        _owner.StreamEnded();

        _log.Lines(DiagnosticEvents.LiveSessionChanged).ShouldBe(
        [
            "stream starting: stream=applying; game=unknown; folder=unknown; in-playnite=unknown; window=unknown; close=no; ending=no",
            "Playnite answered: stream=applying; game=unknown; folder=unknown; in-playnite=no; window=unknown; close=no; ending=no",
            "profile applied: stream=applied; game=unknown; folder=unknown; in-playnite=no; window=unknown; close=no; ending=no",
            "game starting: stream=applied; game=named; folder=known; in-playnite=yes; window=unknown; close=no; ending=no",
            "start cancelled: stream=applied; game=named; folder=known; in-playnite=no; window=unknown; close=no; ending=no",
            "game named: stream=applied; game=unknown; folder=known; in-playnite=no; window=unknown; close=no; ending=no",
            "game stopped: stream=applied; game=unknown; folder=known; in-playnite=no; window=unknown; close=no; ending=no",
            "stream ended: stream=off; game=unknown; folder=known; in-playnite=unknown; window=unknown; close=no; ending=no",
        ]);
        _log.Entries.ShouldAllBe(entry => entry.Area == "session" && entry.Level == DiagnosticLevel.Info);
        DiagnosticEvents.LiveSessionChanged.Id.ShouldBe(1010, "docs/adr/0069, rule 7");
    }

    [Fact]
    public void What_was_already_known_leaves_no_line()
    {
        _owner.ProfileApplied();
        _owner.StreamEnded();
        _log.Entries.ShouldBeEmpty("there was no stream");

        _owner.StreamStarting("Tablet", "Sofá");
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

            owner.StreamStarting("Tablet", "Sofá");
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
        last.ShouldAllBe(line => line.EndsWith(": stream=applied; game=unknown; folder=unknown; in-playnite=yes; window=unknown; close=no; ending=no", StringComparison.Ordinal));
    }
}
