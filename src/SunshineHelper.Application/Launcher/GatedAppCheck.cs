using SunshineHelper.Application.Channel;
using SunshineHelper.Application.Monitoring;
using SunshineHelper.Domain.Launcher;

namespace SunshineHelper.Application.Launcher;

/// <summary>Whether the streamed Sunshine app opens through the gate (PV14).</summary>
public interface IGatedAppCheck
{
    /// <param name="appName">From <c>SUNSHINE_APP_NAME</c>; null when Sunshine did not say.</param>
    bool OpensThroughGate(string? appName);
}

/// <summary>
/// Reads Sunshine's <c>apps.json</c>, in the folder of the log the person pointed the app at (as
/// <see cref="MissingTriggerWatch"/> does), and asks <see cref="LaunchWaitApps"/>. Read at every session start, so a
/// change in Sunshine counts at the next stream; nothing is kept.
/// </summary>
public sealed class GatedAppCheck(ITriggerFiles files, ICurrentSettingsProvider settingsProvider) : IGatedAppCheck
{
    public bool OpensThroughGate(string? appName)
    {
        if (string.IsNullOrEmpty(appName))
        {
            return false;
        }

        string? logPath = settingsProvider.Current.SunshineLogPath;
        string? folder = string.IsNullOrWhiteSpace(logPath) ? null : Path.GetDirectoryName(logPath);
        return !string.IsNullOrEmpty(folder)
            && LaunchWaitApps.OpensThroughGate(files.ReadText(Path.Combine(folder, "apps.json")), appName);
    }
}
