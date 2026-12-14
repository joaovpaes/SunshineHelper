using System.Globalization;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Controller;

/// <summary>What the "waiting for the controller" notice shows now.</summary>
public enum ControllerWaitLook
{
    /// <summary>Nothing on screen.</summary>
    Hidden,

    /// <summary>The card with the text and the ring that counts the <see cref="ControllerWaitNotice.Limit"/>.</summary>
    Card,

    /// <summary>After the limit: only the blinking "controller disconnected" icon, until a controller shows up.</summary>
    Icon,
}

/// <summary>
/// The "waiting for the controller" card at the start of a stream (I33, addendum I33 of
/// docs/adr/0015-overlay-pelo-controle.md): the client's controller only reaches the PC some seconds after the stream
/// starts (Moonlight announces it after the first move), so while the PC sees none a card says it waits for the
/// controller; after <see cref="Limit"/> the card gives way to a small blinking "controller disconnected" icon.
/// </summary>
/// <remarks>
/// <para>Armed when a stream starts (also on a resume). The card shows only with
/// <see cref="FeatureCatalog.ControllerNoticeKey"/> on, but every step goes to the log (<c>controller#2108</c>) either way:
/// stream start, curtain up and gone, card shown, card turned into the icon, the controller's slot and how many ms it took
/// from the stream's start and from the card, or the stream's end with none. While the curtain is up nothing shows: the card waits for it to leave. <see cref="Limit"/> after it showed, the
/// card turns into the icon, which stays. Both go away when any controller is recognized or when the stream ends. A
/// controller already there at the start means nothing ever shows.</para>
/// <para>The caller runs <see cref="Step"/> about every <see cref="CheckInterval"/> while <see cref="IsWatching"/>, and
/// not at all otherwise, so the idle cost is nil; with no controller at all (keyboard and mouse) that is the whole
/// stream, four XInput reads a second. Not thread-safe: every call comes from one thread (the UI's).</para>
/// </remarks>
public sealed class ControllerWaitNotice
{
    /// <summary>How long the card stays with no controller before it turns into the icon (João, 2026-12-14).</summary>
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    /// <summary>How often the controllers are looked at while waiting.</summary>
    public static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(1);

    private const int Slots = 4;

    private readonly IGamepadReader _reader;
    private readonly IFeatureFlags _flags;
    private readonly TimeProvider _time;
    private readonly IDiagnosticLog _log;

    private long _armedAt;
    private long _shownAt;
    private bool _showCard;
    private bool _curtainSeen;
    private bool _curtainLeft;

    public ControllerWaitNotice(IGamepadReader reader, IFeatureFlags flags, TimeProvider? timeProvider = null, IDiagnosticLog? log = null)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(flags);

        _reader = reader;
        _flags = flags;
        _time = timeProvider ?? TimeProvider.System;
        _log = log ?? NullDiagnosticLog.Instance;
    }

    /// <summary>True from the start of a stream until a controller shows up or the stream ends.</summary>
    public bool IsWatching { get; private set; }

    /// <summary>What is on screen now.</summary>
    public ControllerWaitLook Look { get; private set; }

    /// <summary>True while the card or the icon is on screen.</summary>
    public bool IsVisible => Look != ControllerWaitLook.Hidden;

    /// <summary>A stream started (or came back from a pause): watch for a controller again. The card only shows with the
    /// switch on; the times go to the log either way, to measure how long a controller takes to reach the PC.</summary>
    public void StreamStarted()
    {
        if (IsWatching)
        {
            Write($"a new stream started {Milliseconds(_armedAt)} ms after the last one with no controller recognized");
        }

        Look = ControllerWaitLook.Hidden;
        IsWatching = true;
        _showCard = _flags.IsEnabled(FeatureCatalog.ControllerNoticeKey);
        _armedAt = _time.GetTimestamp();
        _shownAt = 0;
        _curtainSeen = false;
        _curtainLeft = false;
        Write($"stream started: watching for a controller (card {(_showCard ? "on" : "off")})");
    }

    /// <summary>The stream ended: the card or the icon goes away and nothing is read any more.</summary>
    public void StreamEnded()
    {
        if (IsWatching)
        {
            Write($"the stream ended {Milliseconds(_armedAt)} ms after it started with no controller recognized ({LookName()} on screen)");
        }

        Stop();
    }

    /// <summary>One look at the controllers. <paramref name="curtainUp"/>: the curtain covers the screen now.</summary>
    public void Step(bool curtainUp)
    {
        if (!IsWatching)
        {
            return;
        }

        NoteCurtain(curtainUp);

        int slot = FirstController();
        if (slot >= 0)
        {
            string card = _shownAt == 0
                ? (_showCard ? "the card was not needed" : "card off")
                : $"{LookName()} hidden, {Milliseconds(_shownAt)} ms after the card showed";
            Write($"controller recognized on slot {slot.ToString(CultureInfo.InvariantCulture)}, {Milliseconds(_armedAt)} ms after the stream started; {card}");
            Stop();
            return;
        }

        if (!_showCard)
        {
            return;
        }

        if (!IsVisible)
        {
            if (!curtainUp)
            {
                Look = ControllerWaitLook.Card;
                _shownAt = _time.GetTimestamp();
                Write($"card shown: no controller {Milliseconds(_armedAt)} ms after the stream started");
            }

            return;
        }

        if (Look == ControllerWaitLook.Card && _time.GetElapsedTime(_shownAt) >= Limit)
        {
            Look = ControllerWaitLook.Icon;
            Write(string.Create(CultureInfo.InvariantCulture, $"no controller {Limit.TotalSeconds:0} s after the card showed ({Milliseconds(_armedAt)} ms after the stream started): the card gave way to the disconnected icon"));
        }
    }

    /// <summary>When the curtain held the card back, and when it let it go.</summary>
    private void NoteCurtain(bool curtainUp)
    {
        if (curtainUp && !_curtainSeen)
        {
            _curtainSeen = true;
            Write($"the curtain is up {Milliseconds(_armedAt)} ms after the stream started: the card waits for it");
        }
        else if (!curtainUp && _curtainSeen && !_curtainLeft)
        {
            _curtainLeft = true;
            Write($"the curtain left {Milliseconds(_armedAt)} ms after the stream started");
        }
    }

    private string LookName() => Look switch
    {
        ControllerWaitLook.Card => "card",
        ControllerWaitLook.Icon => "icon",
        _ => "nothing",
    };

    /// <summary>The first slot with a controller, or -1.</summary>
    private int FirstController()
    {
        for (int index = 0; index < Slots; index++)
        {
            if (_reader.Read(index).Connected)
            {
                return index;
            }
        }

        return -1;
    }

    private void Stop()
    {
        Look = ControllerWaitLook.Hidden;
        IsWatching = false;
    }

    private string Milliseconds(long since) =>
        _time.GetElapsedTime(since).TotalMilliseconds.ToString("0", CultureInfo.InvariantCulture);

    private void Write(string message) =>
        _log.Write(DiagnosticLevel.Info, "controller", DiagnosticEvents.ControllerWaitNotice, "controller wait: " + message);
}
