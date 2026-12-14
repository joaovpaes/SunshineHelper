using System.Globalization;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Controller;

/// <summary>
/// The "waiting for the controller" card at the start of a stream (I33, addendum I33 of
/// docs/adr/0015-overlay-pelo-controle.md): the client's controller only reaches the PC some seconds after the stream
/// starts (Moonlight announces it after the first move), so while the PC sees none the card asks to move a stick.
/// </summary>
/// <remarks>
/// <para>Armed when a stream starts (also on a resume), only with <see cref="FeatureCatalog.ControllerNoticeKey"/> on.
/// While the curtain is up nothing shows: the card waits for it to leave. It goes away when any controller is
/// recognized, a minute after it showed, or when the stream ends. A controller already there at the start means it
/// never shows.</para>
/// <para>The caller runs <see cref="Step"/> about every <see cref="CheckInterval"/> while <see cref="IsWatching"/>, and
/// not at all otherwise, so the idle cost is nil. Not thread-safe: every call comes from one thread (the UI's).</para>
/// </remarks>
public sealed class ControllerWaitNotice
{
    /// <summary>How long the card stays with no controller before it goes away by itself.</summary>
    public static readonly TimeSpan Limit = TimeSpan.FromMinutes(1);

    /// <summary>How often the controllers are looked at while waiting.</summary>
    public static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(1);

    private const int Slots = 4;

    private readonly IGamepadReader _reader;
    private readonly IFeatureFlags _flags;
    private readonly TimeProvider _time;
    private readonly IDiagnosticLog _log;

    private long _armedAt;
    private long _shownAt;

    public ControllerWaitNotice(IGamepadReader reader, IFeatureFlags flags, TimeProvider? timeProvider = null, IDiagnosticLog? log = null)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(flags);

        _reader = reader;
        _flags = flags;
        _time = timeProvider ?? TimeProvider.System;
        _log = log ?? NullDiagnosticLog.Instance;
    }

    /// <summary>True from the start of a stream until a controller shows up, the minute is over or the stream ends.</summary>
    public bool IsWatching { get; private set; }

    /// <summary>True while the card is on screen.</summary>
    public bool IsVisible { get; private set; }

    /// <summary>A stream started (or came back from a pause): watch again if the switch is on.</summary>
    public void StreamStarted()
    {
        IsVisible = false;
        IsWatching = _flags.IsEnabled(FeatureCatalog.ControllerNoticeKey);
        _armedAt = _time.GetTimestamp();
    }

    /// <summary>The stream ended: the card goes away and nothing is read any more.</summary>
    public void StreamEnded()
    {
        if (IsVisible)
        {
            Write("hidden: the stream ended with no controller");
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

        if (AnyController())
        {
            string ms = Milliseconds(_armedAt);
            Write(IsVisible
                ? $"controller recognized {ms} ms after the stream started; card hidden"
                : $"controller recognized {ms} ms after the stream started; the card was not needed");
            Stop();
            return;
        }

        if (!IsVisible)
        {
            if (!curtainUp)
            {
                IsVisible = true;
                _shownAt = _time.GetTimestamp();
                Write($"shown: no controller {Milliseconds(_armedAt)} ms after the stream started");
            }

            return;
        }

        if (_time.GetElapsedTime(_shownAt) >= Limit)
        {
            Write(string.Create(CultureInfo.InvariantCulture, $"hidden: no controller after {Limit.TotalSeconds:0} s on screen"));
            Stop();
        }
    }

    private bool AnyController()
    {
        for (int index = 0; index < Slots; index++)
        {
            if (_reader.Read(index).Connected)
            {
                return true;
            }
        }

        return false;
    }

    private void Stop()
    {
        IsVisible = false;
        IsWatching = false;
    }

    private string Milliseconds(long since) =>
        _time.GetElapsedTime(since).TotalMilliseconds.ToString("0", CultureInfo.InvariantCulture);

    private void Write(string message) =>
        _log.Write(DiagnosticLevel.Info, "controller", DiagnosticEvents.ControllerWaitNotice, "waiting card: " + message);
}
