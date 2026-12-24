using System.Globalization;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Transitions;

/// <summary>
/// What Playnite tells the curtain (ROADMAP REF10): reads the notice file, leaves out a repeated or old notice, and notes the
/// new one in <see cref="LiveSessionOwner"/>. Every way out writes a line: a start that never brought the curtain left no
/// trace (E23-AVISO-INICIO).
/// </summary>
internal sealed class CurtainNotices
{
    private readonly IPlayniteNoticeSource _source;
    private readonly TimeProvider _time;
    private readonly LiveSessionOwner _live;
    private readonly IDiagnosticLog _log;
    private PlayniteNotice? _last;

    public CurtainNotices(IPlayniteNoticeSource source, TimeProvider time, LiveSessionOwner live, IDiagnosticLog log)
    {
        _source = source;
        _time = time;
        _live = live;
        _log = log;
    }

    /// <returns>The notice in the file, already noted; null when there is nothing new to act on.</returns>
    public PlayniteNotice? Next()
    {
        string? text = _source.Read();
        if (PlayniteNotice.TryParse(text) is not { } notice)
        {
            Log("notice ignored: " + (text is null ? "the file could not be read" : "not understood"));
            return null;
        }

        if (notice == _last)
        {
            return null;
        }

        TimeSpan age = _time.GetUtcNow() - notice.At;
        if (age > CurtainService.NoticeMaxAge)
        {
            Log(string.Create(CultureInfo.InvariantCulture, $"notice ignored: {notice.Kind} is {age.TotalSeconds:0} s old"));
            return null;
        }

        LiveSession known = _live.Current;
        Log("notice: " + notice.Kind + (known.Stream is null ? " (no stream)" : known.CurtainOn() ? string.Empty : " (curtain off)"));
        _last = notice;
        Note(notice);
        return notice;
    }

    public void Log(string message) =>
        _log.Write(DiagnosticLevel.Info, CurtainService.Area, DiagnosticEvents.CurtainNotice, message);

    /// <summary>What Playnite told, for whoever else needs it: noted with or without a stream (ADR 0069).</summary>
    private void Note(PlayniteNotice notice)
    {
        switch (notice.Kind)
        {
            case PlayniteNoticeKind.Starting:
                _live.GameStarting(notice.Name, notice.Source, notice.InstallDirectory, notice.CoverPath);
                break;
            case PlayniteNoticeKind.Cancelled:
                _live.StartCancelled();
                break;
            default:
                _live.GameStopped(_time.GetUtcNow());
                break;
        }
    }
}
