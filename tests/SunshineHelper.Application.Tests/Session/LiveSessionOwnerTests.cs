using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Session;

/// <summary>REF9a (ADR 0069): the only one that changes what the app knows about the stream in progress.</summary>
public class LiveSessionOwnerTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 23, 20, 0, 0, TimeSpan.Zero);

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

        _owner.StreamEnded();
        _owner.Current.ShouldBe(LiveSessionRule.StreamEnded(known));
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
            "stream starting: stream=applying; game=unknown; folder=unknown; in-playnite=unknown",
            "Playnite answered: stream=applying; game=unknown; folder=unknown; in-playnite=no",
            "profile applied: stream=applied; game=unknown; folder=unknown; in-playnite=no",
            "game starting: stream=applied; game=named; folder=known; in-playnite=yes",
            "start cancelled: stream=applied; game=named; folder=known; in-playnite=no",
            "game named: stream=applied; game=unknown; folder=known; in-playnite=no",
            "game stopped: stream=applied; game=unknown; folder=known; in-playnite=no",
            "stream ended: stream=off; game=unknown; folder=known; in-playnite=unknown",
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
        last.ShouldAllBe(line => line.EndsWith(": stream=applied; game=unknown; folder=unknown; in-playnite=yes", StringComparison.Ordinal));
    }
}
