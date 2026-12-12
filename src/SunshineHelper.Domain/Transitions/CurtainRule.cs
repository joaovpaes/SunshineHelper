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

    /// <summary>Playnite said "game stopped" without a close request (the game closed by itself).</summary>
    GameEnded,

    /// <summary>The start was cancelled or no game window came: the curtain takes the person back to Playnite.</summary>
    BackToPlaynite,
}

/// <summary>The window the curtain waits for before it leaves.</summary>
public enum CurtainTarget
{
    Playnite,
    Game,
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
}

public enum CurtainPhase
{
    Hidden,

    /// <summary>On screen, waiting for the target.</summary>
    Covering,

    /// <summary>On screen with the "launcher needs attention" notice (A shows the launcher, B keeps waiting).</summary>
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
    ShowAttention = 16,
    HideAttention = 32,

    /// <summary>Hide the curtain without ending the transition, so the launcher is visible.</summary>
    Retract = 64,

    /// <summary>Bring Playnite to the front.</summary>
    FocusPlaynite = 128,

    /// <summary>The kind changed while the curtain stays up: redraw its text.</summary>
    UpdateContent = 256,
}

/// <summary>The limits of the curtain. <see cref="Default"/> holds the values of ADR 0034.</summary>
/// <param name="ConfirmReads">Readings in a row with the target in front before the curtain leaves.</param>
/// <param name="LauncherAttention">How long a launcher may keep coming back to the front before the notice.</param>
/// <param name="LauncherGone">A launcher not seen for this long starts the count again.</param>
public sealed record CurtainTimings(
    TimeSpan Connect,
    TimeSpan Launch,
    TimeSpan Close,
    TimeSpan BackToPlaynite,
    TimeSpan LauncherAttention,
    TimeSpan LauncherGone,
    int ConfirmReads)
{
    public static CurtainTimings Default { get; } = new(
        Connect: TimeSpan.FromSeconds(60),
        Launch: TimeSpan.FromSeconds(60),
        Close: TimeSpan.FromSeconds(15),
        BackToPlaynite: TimeSpan.FromSeconds(15),
        LauncherAttention: TimeSpan.FromSeconds(8),
        LauncherGone: TimeSpan.FromSeconds(2),
        ConfirmReads: 2);

    public TimeSpan LimitOf(CurtainKind kind) => kind switch
    {
        CurtainKind.Connect => Connect,
        CurtainKind.Launch => Launch,
        CurtainKind.BackToPlaynite => BackToPlaynite,
        _ => Close,
    };
}

/// <param name="LauncherSince">When a launcher started coming to the front; null when none is.</param>
/// <param name="AttentionAsked">The person already answered B: do not ask again in this transition.</param>
public sealed record CurtainState(
    CurtainPhase Phase,
    CurtainKind Kind,
    DateTimeOffset Deadline,
    int Confirmed,
    DateTimeOffset? LauncherSince,
    DateTimeOffset? LauncherLastSeen,
    bool AttentionAsked)
{
    public static CurtainState Hidden { get; } = new(CurtainPhase.Hidden, CurtainKind.Connect, DateTimeOffset.MinValue, 0, null, null, false);
}

public readonly record struct CurtainStep(CurtainState State, CurtainActions Actions);

/// <summary>
/// The curtain's state machine (E23, docs/adr/0034-transicoes-sem-windows.md): enters before a window changes, leaves only with the
/// target in front and the focus confirmed, gives up at the limit with a notice, minimizes known launchers and asks the person when
/// one keeps coming back. Pure: the instant and what is in front come as parameters; the service does the actions.
/// </summary>
public static class CurtainRule
{
    public static CurtainTarget TargetOf(CurtainKind kind) => kind == CurtainKind.Launch ? CurtainTarget.Game : CurtainTarget.Playnite;

    public static CurtainStep Open(CurtainState state, CurtainKind kind, DateTimeOffset now, CurtainTimings timings)
    {
        if (state.Phase == CurtainPhase.Hidden)
        {
            return new(Covering(kind, now, timings), CurtainActions.Show);
        }

        if (kind == CurtainKind.GameEnded && state.Kind == CurtainKind.Close)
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
                : new(Covering(state.Kind, now, timings) with { AttentionAsked = true }, CurtainActions.Show);
        }

        if (now >= state.Deadline)
        {
            return TimedOut(state, now, timings);
        }

        if (state.Phase == CurtainPhase.Attention)
        {
            return front == CurtainFront.KnownLauncher
                ? new(state, CurtainActions.None)
                : new(state with { Phase = CurtainPhase.Covering, LauncherSince = null, LauncherLastSeen = null }, CurtainActions.HideAttention);
        }

        return front == CurtainFront.KnownLauncher ? Launcher(state, now, timings) : new(state, CurtainActions.None);
    }

    public static CurtainStep PressA(CurtainState state) =>
        state.Phase == CurtainPhase.Attention
            ? new(state with { Phase = CurtainPhase.Retracted, Confirmed = 0 }, CurtainActions.HideAttention | CurtainActions.Retract)
            : new(state, CurtainActions.None);

    public static CurtainStep PressB(CurtainState state) =>
        state.Phase == CurtainPhase.Attention
            ? new(state with { Phase = CurtainPhase.Covering, AttentionAsked = true, LauncherSince = null, LauncherLastSeen = null }, CurtainActions.HideAttention)
            : new(state, CurtainActions.None);

    /// <summary>The stream ended or the switch was turned off: away at once, without a notice.</summary>
    public static CurtainStep End(CurtainState state) => state.Phase switch
    {
        CurtainPhase.Hidden => new(state, CurtainActions.None),
        CurtainPhase.Attention => new(CurtainState.Hidden, CurtainActions.HideAttention | CurtainActions.Hide),
        CurtainPhase.Retracted => new(CurtainState.Hidden, CurtainActions.None),
        _ => new(CurtainState.Hidden, CurtainActions.Hide),
    };

    private static CurtainState Covering(CurtainKind kind, DateTimeOffset now, CurtainTimings timings) =>
        new(CurtainPhase.Covering, kind, now + timings.LimitOf(kind), 0, null, null, false);

    private static CurtainStep TimedOut(CurtainState state, DateTimeOffset now, CurtainTimings timings)
    {
        CurtainActions attention = state.Phase == CurtainPhase.Attention ? CurtainActions.HideAttention : CurtainActions.None;
        if (state.Kind == CurtainKind.Launch)
        {
            return new(
                Covering(CurtainKind.BackToPlaynite, now, timings),
                attention | CurtainActions.FocusPlaynite | CurtainActions.NoticeTimeout | CurtainActions.UpdateContent);
        }

        return new(CurtainState.Hidden, attention | CurtainActions.Hide | CurtainActions.NoticeTimeout);
    }

    private static CurtainStep Launcher(CurtainState state, DateTimeOffset now, CurtainTimings timings)
    {
        DateTimeOffset since = state.LauncherSince is { } start && state.LauncherLastSeen is { } lastSeen && now - lastSeen <= timings.LauncherGone
            ? start
            : now;
        state = state with { LauncherSince = since, LauncherLastSeen = now };

        return !state.AttentionAsked && now - since >= timings.LauncherAttention
            ? new(state with { Phase = CurtainPhase.Attention }, CurtainActions.ShowAttention)
            : new(state, CurtainActions.MinimizeFront);
    }
}
