using SunshineHelper.Domain.Session;

namespace SunshineHelper.Domain.Transitions;

/// <summary>Why the curtain is up (E23, docs/adr/0034-transicoes-sem-windows.md). Each kind has its own text and limit.</summary>
public enum CurtainKind
{
    /// <summary>The stream session starts: the screen changes and Playnite opens.</summary>
    Connect,

    /// <summary>Playnite said "game starting".</summary>
    Launch,

    /// <summary>The person asked to close the game (overlay or View + Y).</summary>
    Close,

    /// <summary>The game's window went, or Playnite said "game stopped", without a close request (the game closed by itself,
    /// or the person left from its own menu: D-CORTINA-SAIDA-PELO-JOGO).</summary>
    GameEnded,

    /// <summary>The start was cancelled or no game window came: the curtain takes the person back to Playnite.</summary>
    BackToPlaynite,

    /// <summary>The person ended the session from the overlay (I43b, docs/adr/0068-encerrar-sessao-pelo-overlay.md): it
    /// waits for no window and stays until the stream is over.</summary>
    EndSession,

    /// <summary>Playnite's own window went without a request from here: the person left by its menu, and the gate is about to
    /// end the stream (I43c). Looks like <see cref="EndSession"/>; a Playnite that comes back takes it away.</summary>
    PlayniteLeft,
}

/// <summary>The window the curtain waits for before it leaves.</summary>
public enum CurtainTarget
{
    Playnite,
    Game,

    /// <summary>No window ends the wait.</summary>
    None,
}

/// <summary>What is in front at one reading, as the service classifies it.</summary>
public enum CurtainFront
{
    /// <summary>No window, or one that is neither the target nor a known launcher (the desktop, the taskbar).</summary>
    Other,

    /// <summary>The target of the current kind, with the focus.</summary>
    Target,

    /// <summary>A window of a known launcher (Steam, the Xbox service…): minimized, never closed.</summary>
    KnownLauncher,

    /// <summary>A known launcher that only starts the game after someone presses Play in it (E24d): when opening a game it is
    /// asked about at once; anywhere else it is like <see cref="KnownLauncher"/>.</summary>
    WaitingLauncher,

    /// <summary>A question box of any other program (Playnite's safe-mode question, a game's error): someone must answer
    /// it, so the curtain leaves at once (addendum E23-CORTINA-DIALOGO of ADR 0034).</summary>
    Question,

    /// <summary>Playnite, but not ready (its loading picture, its "game running" screen), or a window of this app (the
    /// overlay): not the target yet, and nothing to move out of the way.</summary>
    NotInTheWay,
}

public enum CurtainPhase
{
    Hidden,

    /// <summary>On screen, waiting for the target.</summary>
    Covering,

    /// <summary>On screen with a question: "launcher needs attention" (A shows the launcher, B keeps waiting) or, with
    /// <see cref="CurtainState.AboutGame"/>, the game that did not close (A ends it, B shows it). With
    /// <see cref="CurtainState.Exit"/>, B is the way out instead of the wait.</summary>
    Attention,

    /// <summary>Pulled back so the person can deal with the launcher; comes back by itself.</summary>
    Retracted,
}

/// <summary>What the service must do after a step. Several can come together.</summary>
[Flags]
public enum CurtainActions
{
    None = 0,
    Show = 1,

    /// <summary>Fade out: the transition is over.</summary>
    Hide = 2,

    /// <summary>A toast says the curtain gave up waiting.</summary>
    NoticeTimeout = 4,

    /// <summary>Minimize the launcher window in front (never close it).</summary>
    MinimizeFront = 8,

    /// <summary>The bar at the bottom shows up or changes: a question, or only the way out.</summary>
    ShowAttention = 16,
    HideAttention = 32,

    /// <summary>Hide the curtain without ending the transition, so the launcher is visible.</summary>
    Retract = 64,

    /// <summary>Bring Playnite to the front.</summary>
    FocusPlaynite = 128,

    /// <summary>The kind changed while the curtain stays up: redraw its text.</summary>
    UpdateContent = 256,

    /// <summary>Bring back the store window the curtain had minimized.</summary>
    RestoreLauncher = 512,

    /// <summary>The person sees the game that did not close.</summary>
    ShowGame = 1024,
}

/// <summary>The limits of the curtain. <see cref="Default"/> holds the values of ADR 0034.</summary>
/// <param name="GameEnded">The game's window went and Playnite has not said it stopped yet; the process can live ~30 s more.</param>
/// <param name="CloseLinger">The most a close request stays covered when the game has not left by the end of the polite wait.</param>
/// <param name="StuckGame">How long after the moment the app ends a stuck game the curtain still waits for that (CE1).</param>
/// <param name="StoppedNotice">How long after the game left Playnite may still say it stopped (163 measured: up to 7.4 s). It
/// never does while another program of the game's folder is open, such as its error report.</param>
/// <param name="AskAgain">How often Playnite is asked to the front again while another window keeps it.</param>
/// <param name="LauncherQuiet">A game that has not shown up after this long, with a store minimized, gets the question too.</param>
/// <param name="EndSession">Longer than all the limits of ending the session together or, with <paramref name="StreamStays"/>, than
/// any of its stages.</param>
/// <param name="PlayniteLeft">Playnite takes up to ~6 s to go, and the gate up to ~18 s more (addendum 11 of ADR 0062).</param>
/// <param name="EndTail">The device still shows the screen for ~1 s after the app put the PC back (measured: up to 1.0 s).</param>
/// <param name="ConfirmReads">Readings in a row with the target in front before the curtain leaves.</param>
/// <param name="Exit">How long before the way out shows up; null while its switch is off (CE2). Of 1303 curtains measured, 60
/// lasted longer.</param>
/// <param name="AfterStore">The most a start waits for the game once the store the person went to see left the front; null for a
/// whole limit again, while that switch is off. Of 401 starts measured, 1 took longer than this from its beginning.</param>
/// <param name="StreamStays">How long the stream has to end once everything is closed, before the curtain says it did not; null while
/// its switch is off (CE3).</param>
/// <param name="LauncherAttention">How long a launcher may keep coming back to the front before the notice.</param>
/// <param name="LauncherGone">A launcher not seen for this long starts the count again.</param>
public sealed record CurtainTimings(
    TimeSpan Connect,
    TimeSpan Launch,
    TimeSpan Close,
    TimeSpan BackToPlaynite,
    TimeSpan GameEnded,
    TimeSpan CloseLinger,
    TimeSpan StuckGame,
    TimeSpan StoppedNotice,
    TimeSpan AskAgain,
    TimeSpan LauncherAttention,
    TimeSpan LauncherGone,
    TimeSpan LauncherQuiet,
    TimeSpan EndSession,
    TimeSpan PlayniteLeft,
    TimeSpan EndTail,
    int ConfirmReads,
    TimeSpan? Exit = null,
    TimeSpan? AfterStore = null,
    TimeSpan? StreamStays = null)
{
    /// <summary>The value of <see cref="StreamStays"/>. Of 12 endings measured, the 11 that went well took up to 0.2 s.</summary>
    public static TimeSpan StreamStaysFor { get; } = TimeSpan.FromSeconds(15);

    public static CurtainTimings Default { get; } = new(
        Connect: TimeSpan.FromSeconds(60),
        Launch: TimeSpan.FromSeconds(60),
        Close: TimeSpan.FromSeconds(15),
        BackToPlaynite: TimeSpan.FromSeconds(15),
        GameEnded: TimeSpan.FromSeconds(45),
        CloseLinger: TimeSpan.FromSeconds(45),
        StuckGame: TimeSpan.FromSeconds(8),
        StoppedNotice: TimeSpan.FromSeconds(8),
        AskAgain: TimeSpan.FromSeconds(1),
        LauncherAttention: TimeSpan.FromSeconds(8),
        LauncherGone: TimeSpan.FromSeconds(2),
        LauncherQuiet: TimeSpan.FromSeconds(20),
        EndSession: TimeSpan.FromSeconds(90),
        PlayniteLeft: TimeSpan.FromSeconds(30),
        EndTail: TimeSpan.FromSeconds(2),
        ConfirmReads: 2);

    /// <summary>With the way out (CE2). A hidden store is asked about at the same moment, so the bar does not change twice.</summary>
    public static CurtainTimings WithExit { get; } = Default with
    {
        Exit = TimeSpan.FromSeconds(15),
        LauncherQuiet = TimeSpan.FromSeconds(15),
        AfterStore = TimeSpan.FromSeconds(30),
    };

    public TimeSpan LimitOf(CurtainKind kind) => kind switch
    {
        CurtainKind.Connect => Connect,
        CurtainKind.Launch => Launch,
        CurtainKind.BackToPlaynite => BackToPlaynite,
        CurtainKind.GameEnded => GameEnded,
        CurtainKind.EndSession => EndSession,
        CurtainKind.PlayniteLeft => PlayniteLeft,
        _ => Close,
    };
}

/// <param name="LauncherSince">When a launcher started coming to the front; null when none is.</param>
/// <param name="AttentionAsked">The person already answered B: do not ask again in this transition.</param>
/// <param name="LauncherHidden">A store window was minimized in this transition and is out of sight.</param>
/// <param name="QuietAsk">The question on screen is about that hidden store: it stays without a store in front.</param>
/// <param name="StreamOver">The stream ended under the curtain of an ending session: the deadline is its normal way out.</param>
/// <param name="GameLeftAt">When the game of a close request left; null while it is there.</param>
/// <param name="PlayniteAskedAt">The last time Playnite was asked to the front because that game left.</param>
/// <param name="GameEndsBy">When the app ends the game of a close request, which has no window any more; null otherwise.</param>
/// <param name="AboutGame">The question on screen, when it is about the game of the close request (CE1) or what keeps the stream open
/// (CE3); null when it is about a store, or there is none.</param>
/// <param name="Exit">The way out is on screen, on B: alone, or in the question about a store (CE2).</param>
/// <param name="ExitAt">When it shows up by itself; null when this curtain has none.</param>
public sealed record CurtainState(
    CurtainPhase Phase,
    CurtainKind Kind,
    DateTimeOffset Deadline,
    int Confirmed,
    DateTimeOffset? LauncherSince,
    DateTimeOffset? LauncherLastSeen,
    bool AttentionAsked,
    bool LauncherHidden = false,
    bool QuietAsk = false,
    bool StreamOver = false,
    DateTimeOffset? GameLeftAt = null,
    DateTimeOffset? PlayniteAskedAt = null,
    DateTimeOffset? GameEndsBy = null,
    GameQuestion? AboutGame = null,
    bool Exit = false,
    DateTimeOffset? ExitAt = null)
{
    public static CurtainState Hidden { get; } = new(CurtainPhase.Hidden, CurtainKind.Connect, DateTimeOffset.MinValue, 0, null, null, false);
}

public readonly record struct CurtainStep(CurtainState State, CurtainActions Actions);

/// <summary>
/// The curtain's state machine (E23, docs/adr/0034-transicoes-sem-windows.md): enters before a window changes, leaves only with the
/// target in front and the focus confirmed, gives up at the limit with a notice, minimizes known launchers and asks the person when
/// one keeps coming back. Pure: the instant and what is in front come as parameters; the service does the actions.
/// </summary>
public static partial class CurtainRule
{
    public static CurtainTarget TargetOf(CurtainKind kind) => kind switch
    {
        CurtainKind.Launch => CurtainTarget.Game,
        CurtainKind.EndSession => CurtainTarget.None,
        _ => CurtainTarget.Playnite,
    };

    public static CurtainStep Open(CurtainState state, CurtainKind kind, DateTimeOffset now, CurtainTimings timings)
    {
        if (state.Phase == CurtainPhase.Hidden)
        {
            return new(Covering(kind, now, timings), CurtainActions.Show);
        }

        // The notice that follows a close request or a vanished window changes nothing: the curtain is already up for it.
        if (kind == CurtainKind.GameEnded && state.Kind is CurtainKind.Close or CurtainKind.GameEnded)
        {
            return new(state, CurtainActions.None);
        }

        // The game and Playnite go away one after the other: only a new stream takes the place of this curtain. A person who left by
        // Playnite gets the one of "End session" when something else has to close (CE3): it looks the same and can ask.
        bool closesWhatIsLeft = kind == CurtainKind.EndSession && state is { Kind: CurtainKind.PlayniteLeft, StreamOver: false };
        if (EndsSession(state.Kind) && kind != CurtainKind.Connect && !closesWhatIsLeft)
        {
            return new(state, CurtainActions.None);
        }

        CurtainActions actions = CurtainActions.UpdateContent;
        if (state.Phase == CurtainPhase.Attention)
        {
            actions |= CurtainActions.HideAttention;
        }
        else if (state.Phase == CurtainPhase.Retracted)
        {
            actions |= CurtainActions.Show;
        }

        return new(Covering(kind, now, timings), actions);
    }

    /// <summary>The curtains that lead out of the stream, and not back to Playnite or a game.</summary>
    public static bool EndsSession(CurtainKind kind) => kind is CurtainKind.EndSession or CurtainKind.PlayniteLeft;

    /// <summary>A game that is going away is covered at once: its window can be gone before a fade ends, and
    /// Playnite would show through it (D-CORTINA-SAIDA-APARECE-PLAYNITE).</summary>
    public static bool EntersAtOnce(CurtainKind kind) => kind is CurtainKind.Close or CurtainKind.GameEnded || EndsSession(kind);

    /// <summary>The curtain of a close request lasts <see cref="CurtainTimings.CloseLinger"/> from the request.</summary>
    public static CurtainState Linger(CurtainState state, CurtainTimings timings) =>
        state.Phase != CurtainPhase.Hidden && state.Kind == CurtainKind.Close
            ? state with { Deadline = state.Deadline - timings.Close + timings.CloseLinger }
            : state;

    /// <summary>The game of a close request has no window any more and is ended, or asked about, at <paramref name="endsBy"/> if it
    /// does not leave (CE1): the curtain stays for that. Null: it has a window again, and the limits are the usual ones.</summary>
    public static CurtainState GameEnds(CurtainState state, DateTimeOffset? endsBy) =>
        state.Phase != CurtainPhase.Hidden && state is { Kind: CurtainKind.Close or CurtainKind.GameEnded, GameLeftAt: null } ? state with { GameEndsBy = endsBy } : state;

    /// <summary>The game that was asked to close left. Only Playnite is missing now: it is asked to the front, and the wait for
    /// it has the limit of going back to Playnite instead of what is left of <see cref="Linger"/>
    /// (D-CORTINA-JANELA-NA-FRENTE).</summary>
    public static CurtainStep GameLeft(CurtainState state, DateTimeOffset now, CurtainTimings timings)
    {
        if (state.Phase == CurtainPhase.Hidden || state.Kind != CurtainKind.Close)
        {
            return new(state, CurtainActions.None);
        }

        DateTimeOffset limit = now + timings.BackToPlaynite;
        return new(
            state with { GameLeftAt = now, PlayniteAskedAt = now, GameEndsBy = null, Deadline = limit < state.Deadline ? limit : state.Deadline },
            CurtainActions.FocusPlaynite);
    }

    /// <summary>Whether Playnite may still say the game stopped, so its "game running" screen is worth waiting out.</summary>
    public static bool AwaitsStopped(CurtainState state, DateTimeOffset now, CurtainTimings timings) =>
        state.GameLeftAt is not { } left || now - left < timings.StoppedNotice;

    public static CurtainStep Cancelled(CurtainState state, DateTimeOffset now, CurtainTimings timings)
    {
        if (state.Phase == CurtainPhase.Hidden || state.Kind != CurtainKind.Launch)
        {
            return new(state, CurtainActions.None);
        }

        CurtainActions actions = CurtainActions.FocusPlaynite | CurtainActions.UpdateContent;
        if (state.Phase == CurtainPhase.Attention)
        {
            actions |= CurtainActions.HideAttention;
        }
        else if (state.Phase == CurtainPhase.Retracted)
        {
            actions |= CurtainActions.Show;
        }

        return new(Covering(CurtainKind.BackToPlaynite, now, timings), actions);
    }

    public static CurtainStep Tick(CurtainState state, CurtainFront front, DateTimeOffset now, CurtainTimings timings)
    {
        if (state.Phase == CurtainPhase.Hidden)
        {
            return new(state, CurtainActions.None);
        }

        bool waitsForPlay = front == CurtainFront.WaitingLauncher;
        if (waitsForPlay)
        {
            front = CurtainFront.KnownLauncher;
        }

        if (front == CurtainFront.Target)
        {
            int confirmed = state.Confirmed + 1;
            if (confirmed < timings.ConfirmReads)
            {
                return new(state with { Confirmed = confirmed }, CurtainActions.None);
            }

            CurtainActions done = state.Phase switch
            {
                CurtainPhase.Attention => CurtainActions.HideAttention | CurtainActions.Hide,
                CurtainPhase.Retracted => CurtainActions.None,
                _ => CurtainActions.Hide,
            };
            return new(CurtainState.Hidden, done);
        }

        // Covering a question would leave the person stuck until the limit (seen on the tablet: Playnite's safe mode).
        if (front == CurtainFront.Question)
        {
            return End(state);
        }

        state = state with { Confirmed = 0 };
        if (state.Phase == CurtainPhase.Retracted)
        {
            if (front == CurtainFront.KnownLauncher)
            {
                return new(state with { LauncherLastSeen = now }, CurtainActions.None);
            }

            // A launcher changes windows while it works: it left only when it was not seen for a while.
            return state.LauncherLastSeen is { } seen && now - seen <= timings.LauncherGone
                ? new(state, CurtainActions.None)
                : OfferExit(new(BackFromStore(state.Kind, now, timings), CurtainActions.Show), now, timings);
        }

        if (now >= state.Deadline && !(now < state.GameEndsBy + timings.StuckGame))
        {
            return TimedOut(state, now, timings);
        }

        return OfferExit(Wait(state, front, waitsForPlay, now, timings), now, timings);
    }

    /// <summary>The store counts as seen at <paramref name="now"/>: a restored window takes a moment to show up.</summary>
    public static CurtainStep PressA(CurtainState state, DateTimeOffset now) =>
        state.Phase == CurtainPhase.Attention
            ? new(
                state with { Phase = CurtainPhase.Retracted, Confirmed = 0, LauncherLastSeen = now, QuietAsk = false, Exit = false },
                CurtainActions.HideAttention | CurtainActions.Retract | (state.QuietAsk ? CurtainActions.RestoreLauncher : CurtainActions.None))
            : new(state, CurtainActions.None);

    /// <summary>Keeps waiting for the store: only while the way out has no switch on (CE2), which then takes this button
    /// (<see cref="TakeExit"/>).</summary>
    public static CurtainStep PressB(CurtainState state) =>
        state.Phase == CurtainPhase.Attention
            ? new(state with { Phase = CurtainPhase.Covering, AttentionAsked = true, LauncherSince = null, LauncherLastSeen = null, QuietAsk = false }, CurtainActions.HideAttention)
            : new(state, CurtainActions.None);

    /// <summary>The stream ended: away at once, except the curtain of an ending session, which stays for
    /// <see cref="CurtainTimings.EndTail"/> so the desktop does not show on the device's last pictures.</summary>
    public static CurtainStep StreamEnded(CurtainState state, DateTimeOffset now, CurtainTimings timings) =>
        state.Phase != CurtainPhase.Hidden && EndsSession(state.Kind)
            ? new(state with { Deadline = now + timings.EndTail, StreamOver = true }, CurtainActions.None)
            : End(state);

    /// <summary>The transition is over or the switch was turned off: away at once, without a notice.</summary>
    public static CurtainStep End(CurtainState state) => state.Phase switch
    {
        CurtainPhase.Hidden => new(state, CurtainActions.None),
        CurtainPhase.Attention => new(CurtainState.Hidden, CurtainActions.HideAttention | CurtainActions.Hide),
        CurtainPhase.Retracted => new(CurtainState.Hidden, CurtainActions.None),
        _ => new(CurtainState.Hidden, CurtainActions.Hide),
    };

    private static CurtainState Covering(CurtainKind kind, DateTimeOffset now, CurtainTimings timings) =>
        new(CurtainPhase.Covering, kind, now + timings.LimitOf(kind), 0, null, null, false, ExitAt: ExitTime(kind, now, timings));

    /// <summary>One more reading without the target and inside the limit.</summary>
    private static CurtainStep Wait(CurtainState state, CurtainFront front, bool waitsForPlay, DateTimeOffset now, CurtainTimings timings)
    {
        if (state.Phase == CurtainPhase.Attention)
        {
            return state.QuietAsk || state.AboutGame is not null || front == CurtainFront.KnownLauncher
                ? new(state, CurtainActions.None)
                : new(
                    state with { Phase = CurtainPhase.Covering, LauncherSince = null, LauncherLastSeen = null, LauncherHidden = false, Exit = false },
                    CurtainActions.HideAttention);
        }

        // The closed game left a window in front, or Windows refused Playnite the front: nobody else will ask again.
        if (front == CurtainFront.Other && state.PlayniteAskedAt is { } asked && now - asked >= timings.AskAgain)
        {
            return new(state with { PlayniteAskedAt = now }, CurtainActions.FocusPlaynite);
        }

        return front == CurtainFront.KnownLauncher ? Launcher(state, waitsForPlay, now, timings) : Quiet(state, now, timings);
    }

    private static CurtainStep TimedOut(CurtainState state, DateTimeOffset now, CurtainTimings timings)
    {
        if (state.StreamOver)
        {
            return End(state);
        }

        if (state.AboutGame is { } about)
        {
            // The stream goes on, and the curtain is where the person reads that.
            return about == GameQuestion.HoldsStream ? GoOn(state, now, timings) : LeaveGame(state);
        }

        CurtainActions attention = state.Phase == CurtainPhase.Attention ? CurtainActions.HideAttention : CurtainActions.None;
        if (state.Kind == CurtainKind.Launch)
        {
            return new(
                Covering(CurtainKind.BackToPlaynite, now, timings),
                attention | CurtainActions.FocusPlaynite | CurtainActions.NoticeTimeout | CurtainActions.UpdateContent);
        }

        return new(CurtainState.Hidden, attention | CurtainActions.Hide | CurtainActions.NoticeTimeout);
    }

    private static CurtainStep Launcher(CurtainState state, bool waitsForPlay, DateTimeOffset now, CurtainTimings timings)
    {
        DateTimeOffset since = state.LauncherSince is { } start && state.LauncherLastSeen is { } lastSeen && now - lastSeen <= timings.LauncherGone
            ? start
            : now;
        state = state with { LauncherSince = since, LauncherLastSeen = now };

        // Ending the session never asks: the store is on its way out or stays behind, and the stream ends anyway.
        bool longEnough = now - since >= timings.LauncherAttention || (waitsForPlay && state.Kind == CurtainKind.Launch);
        return !EndsSession(state.Kind) && !state.AttentionAsked && longEnough
            ? new(state with { Phase = CurtainPhase.Attention, Exit = timings.Exit is not null }, CurtainActions.ShowAttention)
            : new(state with { LauncherHidden = true }, CurtainActions.MinimizeFront);
    }

    /// <summary>A store that was minimized and stayed away may be waiting for a sign-in nobody can see.</summary>
    private static CurtainStep Quiet(CurtainState state, DateTimeOffset now, CurtainTimings timings) =>
        state.Kind == CurtainKind.Launch && state.LauncherHidden && !state.AttentionAsked
            && now >= state.Deadline - timings.Launch + timings.LauncherQuiet
            ? new(state with { Phase = CurtainPhase.Attention, QuietAsk = true, Exit = timings.Exit is not null }, CurtainActions.ShowAttention)
            : new(state, CurtainActions.None);
}
