using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;

namespace SunshineHelper.Application.Tests.Pause;

/// <summary>Plays Windows freezing and unfreezing processes, and records the order of the
/// calls next to the writes of paused.json.</summary>
internal sealed class FakeProcessPauser : IProcessPauser
{
    public List<string> Calls { get; } = [];

    public ProcessPauseResult SuspendAnswer { get; set; } = ProcessPauseResult.Done;

    public ProcessPauseResult ResumeAnswer { get; set; } = ProcessPauseResult.Done;

    public ProcessIdentity? LastResumed { get; private set; }

    /// <summary>The store's log, to check that paused.json was written before freezing.</summary>
    public List<string>? Log { get; set; }

    public bool SuspendedWithRecord { get; private set; }

    public ProcessPauseResult Freeze(ProcessIdentity process)
    {
        Calls.Add("suspend:" + process.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        SuspendedWithRecord = Log is null || Log.Contains("store:write");
        return SuspendAnswer;
    }

    public ProcessPauseResult Unfreeze(ProcessIdentity process)
    {
        Calls.Add("resume:" + process.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        LastResumed = process;
        return ResumeAnswer;
    }
}
