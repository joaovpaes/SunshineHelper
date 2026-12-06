namespace SunshineHelper.Application.Monitoring;

/// <summary>The little the Trigger check needs from the disk. The Trigger itself is never
/// opened: only whether it is there.</summary>
public interface ITriggerFiles
{
    /// <summary>The text of a Sunshine configuration file; null when it cannot be read.</summary>
    string? ReadText(string path);

    /// <summary>True only when Windows says the file is not there. A file or folder that cannot
    /// be looked at is not reported as gone.</summary>
    bool IsGone(string path);
}
