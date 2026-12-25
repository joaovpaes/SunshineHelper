using System.Globalization;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.CloseGame;

/// <summary>A program opened in the stream that is still open. <paramref name="Window"/> is 0 when it has none to ask.</summary>
public sealed record StreamGroupMember(ProcessIdentity Process, nint Window, bool Elevated);

/// <summary>The programs Sunshine waits for before it ends the stream: everything that was born from the command it ran. Only a program
/// inside the group can list it, so the gate does (addendum 13 of docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md).</summary>
public interface IStreamGroup
{
    /// <summary>Asks the gate to say who is left and to stay until they are gone. False when no gate can.</summary>
    bool Ask();

    /// <summary>Who is left, without the gate; null while it has not answered.</summary>
    IReadOnlyList<StreamGroupMember>? Read();
}

/// <summary>How closing what kept the stream open went.</summary>
public enum StreamLeftoversResult
{
    /// <summary>Nobody is left, and the gate is gone: Sunshine ends the stream.</summary>
    Gone,

    /// <summary>Something stays open that only the person can decide about, and they did not answer or could not be asked.</summary>
    NeedsPerson,

    /// <summary>The person chose to see what is open instead of ending it.</summary>
    Kept,

    /// <summary>Something stays open that the app could not close.</summary>
    Held,

    /// <summary>The gate did not say who is left (an older one): nothing was done.</summary>
    NoAnswer,
}

/// <summary>
/// Closes what keeps the stream open after Playnite closed (CE3, D-ENCERRAR-NAO-TERMINA): a store Playnite opened, for example. What to do
/// is <see cref="StreamLeftoverRule"/>; nothing that was open before the stream is ever in the list. The curtain shows the name and asks
/// the question that are left in <see cref="LiveSessionOwner"/> (CE3b). Behind the switch <c>closeGame.endLeftovers</c>.
/// </summary>
/// <remarks>One at a time: only <see cref="EndSessionService"/> calls it, and it never runs twice at once.</remarks>
public sealed class StreamLeftovers(
    IStreamGroup group,
    IEndSessionPlaynite playnite,
    IGameWindowController windows,
    ICurrentSettingsProvider settings,
    LiveSessionOwner live,
    Func<string, string> displayName,
    TimeProvider time,
    Func<TimeSpan, CancellationToken, Task> delay,
    IDiagnosticLog log)
{
    private const string Area = "endSession";

    /// <summary>How long the gate has to answer.</summary>
    public static TimeSpan AnswerTimeout { get; } = TimeSpan.FromSeconds(3);

    /// <summary>How long what was ended has to be gone.</summary>
    public static TimeSpan EndTimeout { get; } = TimeSpan.FromSeconds(5);

    /// <summary>What Playnite itself leaves behind goes by then and is not worth a line.</summary>
    private static readonly TimeSpan _settles = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan _reading = TimeSpan.FromMilliseconds(250);

    /// <summary>The question on screen; null when there is none.</summary>
    private volatile Question? _question;

    public bool On => settings.Current.Features.IsEnabled(FeatureCatalog.EndLeftoversKey);

    /// <summary>One of the programs left may be a game: Playnite still says one runs, also before it has a window, or its window is being
    /// watched (Playnite can say "stopped" of a game of the Xbox store that goes on).</summary>
    public bool GameOpen => live.Current is var known && (known.Game.FollowedByPlaynite == true || known.WatchedGame() is not null);

    /// <summary>The curtain of the ending session is on screen, and it is where the person is asked.</summary>
    private bool CanAsk => live.Current is { Ending: not null } known && known.Screens.HasFlag(LiveScreens.Curtain);

    /// <summary>The person answered. With no question on screen any more it changes nothing.</summary>
    public void Answer(GameAnswer answer)
    {
        if (_question is { } question)
        {
            live.EndingAnswered();
            question.Answer = answer;
        }
    }

    /// <param name="holderChanged">Called when another program becomes the one that keeps the stream open, already noted in
    /// <see cref="LiveSessionOwner"/>.</param>
    /// <param name="cancellationToken">Leaves what is open as it is.</param>
    public async Task<StreamLeftoversResult> CloseAsync(Action holderChanged, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(holderChanged);

        long started = time.GetTimestamp();
        var round = new Round(holderChanged);
        if (playnite.GateRunning() && !group.Ask())
        {
            return StreamLeftoversResult.NoAnswer;
        }

        try
        {
            while (playnite.GateRunning())
            {
                if (await LookAsync(round, time.GetElapsedTime(started), cancellationToken).ConfigureAwait(false) is { } result)
                {
                    return result;
                }

                await delay(_reading, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            Withdraw();
        }

        live.EndingHeldBy(null);
        return StreamLeftoversResult.Gone;
    }

    /// <summary>One look at who is left, and what to do about them. Null: look again.</summary>
    private async Task<StreamLeftoversResult?> LookAsync(Round round, TimeSpan elapsed, CancellationToken cancellationToken)
    {
        if (group.Read() is not { } left)
        {
            return elapsed - round.HeardAt >= AnswerTimeout ? StreamLeftoversResult.NoAnswer : null;
        }

        round.HeardAt = elapsed;

        // Read before the answer: a curtain that left because of the answer has already given it.
        bool canAsk = CanAsk;
        if (_question is { } question)
        {
            if (question.Answer == GameAnswer.Leave)
            {
                return StreamLeftoversResult.Kept;
            }

            if (question.Answer == GameAnswer.End)
            {
                round.Chosen = question.About;
                Settle(round, elapsed);
            }
            else if (elapsed - question.AskedAt >= StreamLeftoverRule.AnswerWithin || !canAsk)
            {
                return StreamLeftoversResult.NeedsPerson;
            }
        }

        // One that hides its window under the question may still be saving: only the answer ends it.
        StreamLeftover[] seen =
        [
            .. left.Select(member => new StreamLeftover(
                KindOf(member),
                HasWindow: windows.HasShownWindow(member.Process) || _question?.About.Contains(member.Process) == true,
                Chosen: round.Chosen.Contains(member.Process))),
        ];
        IReadOnlyList<LeftoverAction> actions = StreamLeftoverRule.Decide(seen, elapsed);
        StreamGroupMember[] undecided = [.. left.Where((_, i) => actions[i] == LeftoverAction.AskPerson)];
        if (_question is { } open)
        {
            KeepAsking(round, [.. undecided.Where(member => open.About.Contains(member.Process))], elapsed);
        }

        if (left.Count > 0)
        {
            Show(round, left, seen, actions, elapsed);
        }

        if (undecided.Length > 0 && !round.Asked)
        {
            if (!canAsk)
            {
                return StreamLeftoversResult.NeedsPerson;
            }

            Ask(round, undecided, elapsed);
        }

        await ActAsync(round, left, actions, cancellationToken).ConfigureAwait(false);

        // From here on, only what the app cannot touch is left, or what it ended does not go.
        TimeSpan decided = round.SettledAt > StreamLeftoverRule.ClosesWithin ? round.SettledAt : StreamLeftoverRule.ClosesWithin;
        bool leaving = round.Ended.Count > 0 || left.Count == 0;
        return _question is null && elapsed >= decided + (leaving ? EndTimeout : TimeSpan.Zero) ? StreamLeftoversResult.Held : null;
    }

    private async Task ActAsync(
        Round round,
        IReadOnlyList<StreamGroupMember> left,
        IReadOnlyList<LeftoverAction> actions,
        CancellationToken cancellationToken)
    {
        for (int i = 0; i < left.Count; i++)
        {
            StreamGroupMember member = left[i];
            if (actions[i] == LeftoverAction.Ask && member.Window != 0 && round.Requested.Add(member.Process))
            {
                windows.RequestCloseWindow(member.Process, member.Window);
            }
            else if (actions[i] == LeftoverAction.End && round.Ended.Add(member.Process))
            {
                // Alone: what it started is in the group too and is judged by itself.
                bool gone = await windows.KillProcessAsync(member.Process, cancellationToken).ConfigureAwait(false);
                log.Write(
                    DiagnosticLevel.Warning,
                    Area,
                    DiagnosticEvents.StreamLeftoverEnded,
                    (gone ? "ended '" : "could not end '") + member.Process.Name
                        + (round.Chosen.Contains(member.Process) ? "': the person chose to end it" : "': it did not close within 15 s"));
            }
        }
    }

    /// <summary>Asks only once: what shows up later was in no question, and is left alone.</summary>
    /// <param name="round">What was done so far.</param>
    /// <param name="about">What only the person can decide about; at least one.</param>
    /// <param name="elapsed">Since the round began.</param>
    private void Ask(Round round, StreamGroupMember[] about, TimeSpan elapsed)
    {
        round.Asked = true;
        round.Holder = about[0].Process;
        _question = new Question(about.Select(member => member.Process).ToHashSet(), elapsed);
        live.EndingHeldBy(HolderOf(about[0]) with
        {
            Others = OthersIn(about),
            Question = new LiveGameQuestion(GameQuestion.HoldsStream, time.GetUtcNow() + StreamLeftoverRule.AnswerWithin),
        });
    }

    /// <summary>One that closed by itself leaves the question, which goes on about the others; with nobody left it is over.</summary>
    /// <param name="round">What was done so far.</param>
    /// <param name="still">What the question is about and still needs the person.</param>
    /// <param name="elapsed">Since the round began.</param>
    private void KeepAsking(Round round, StreamGroupMember[] still, TimeSpan elapsed)
    {
        if (still.Length == 0)
        {
            Settle(round, elapsed);
            return;
        }

        StreamGroupMember named = still.FirstOrDefault(member => member.Process == round.Holder) ?? still[0];
        LiveHolder holder = HolderOf(named) with { Others = OthersIn(still) };
        if (live.Current.Ending?.HeldBy is { } shown && shown with { Question = null } != holder)
        {
            round.Holder = named.Process;
            live.EndingAsksAbout(holder);
            round.HolderChanged();
        }
    }

    /// <summary>How many programs besides the named one, as the person counts them.</summary>
    private static int OthersIn(StreamGroupMember[] about) =>
        about.DistinctBy(member => member.Process.Name, StringComparer.OrdinalIgnoreCase).Count() - 1;

    /// <summary>The question is over, and what is left has its time to go again.</summary>
    private void Settle(Round round, TimeSpan elapsed)
    {
        Withdraw();
        round.SettledAt = elapsed;
    }

    private void Withdraw()
    {
        if (_question is not null)
        {
            _question = null;
            live.EndingAnswered();
        }
    }

    /// <summary>The name on the curtain only changes when its program goes. Under a question, <see cref="KeepAsking"/> does it.</summary>
    private void Show(
        Round round, IReadOnlyList<StreamGroupMember> left, IReadOnlyList<StreamLeftover> seen, IReadOnlyList<LeftoverAction> actions, TimeSpan elapsed)
    {
        if (!round.Named)
        {
            if (elapsed < _settles && !actions.Contains(LeftoverAction.Ask))
            {
                return;
            }

            round.Named = true;
            Name(left);
        }

        if (!left.Any(member => member.Process == round.Holder))
        {
            StreamGroupMember holder = left[StreamLeftoverRule.Named(seen, actions)];
            round.Holder = holder.Process;
            live.EndingHeldBy(HolderOf(holder));
            round.HolderChanged();
        }
    }

    private LiveHolder HolderOf(StreamGroupMember member) =>
        new(member.Process, displayName(member.Process.Name), KnownLaunchers.Of(member.Process.Name));

    private LeftoverKind KindOf(StreamGroupMember member)
    {
        if (member.Elevated)
        {
            return LeftoverKind.OutOfReach;
        }

        return CloseGameProtection.CheckName(member.Process.Name, settings.Current) switch
        {
            CloseGameProtectionReason.Fixed => LeftoverKind.OutOfReach,
            CloseGameProtectionReason.None => KnownLaunchers.Of(member.Process.Name) is null ? LeftoverKind.Other : LeftoverKind.Store,
            _ => LeftoverKind.Protected,
        };
    }

    private void Name(IReadOnlyList<StreamGroupMember> left)
    {
        IEnumerable<string> names = left
            .GroupBy(member => member.Process.Name, StringComparer.OrdinalIgnoreCase)
            .Select(same => "'" + same.Key + "'" + (same.Count() > 1 ? " x" + same.Count().ToString(CultureInfo.InvariantCulture) : string.Empty));
        log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.StreamHeld, "still open in the stream after Playnite closed: " + string.Join(", ", names));
    }

    /// <summary>What one call did so far. The times count from its beginning.</summary>
    private sealed class Round(Action holderChanged)
    {
        public Action HolderChanged { get; } = holderChanged;

        public HashSet<ProcessIdentity> Requested { get; } = [];

        public HashSet<ProcessIdentity> Ended { get; } = [];

        /// <summary>What the person chose to end.</summary>
        public IReadOnlySet<ProcessIdentity> Chosen { get; set; } = new HashSet<ProcessIdentity>();

        /// <summary>The program whose name is on the curtain.</summary>
        public ProcessIdentity? Holder { get; set; }

        public bool Named { get; set; }

        public bool Asked { get; set; }

        /// <summary>The last time the gate said who is left.</summary>
        public TimeSpan HeardAt { get; set; }

        /// <summary>When the question was over.</summary>
        public TimeSpan SettledAt { get; set; }
    }

    /// <summary>Answered on the thread of the curtain and read on this one.</summary>
    private sealed class Question(IReadOnlySet<ProcessIdentity> about, TimeSpan askedAt)
    {
        private int _answer = -1;

        public IReadOnlySet<ProcessIdentity> About { get; } = about;

        public TimeSpan AskedAt { get; } = askedAt;

        public GameAnswer? Answer
        {
            get => Volatile.Read(ref _answer) is >= 0 and int answer ? (GameAnswer)answer : null;
            set => Volatile.Write(ref _answer, value is { } answer ? (int)answer : -1);
        }
    }
}
