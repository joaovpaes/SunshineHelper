using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Playnite;

/// <summary>Which process is the full-screen launcher: the names in the settings, or Playnite's own when there are
/// none.</summary>
internal static class PlayniteProcess
{
    private const string DefaultName = "Playnite.FullscreenApp";

    public static IReadOnlyList<string> Names(AppSettings settings) =>
        settings.Launcher.ProcessNames is { Count: > 0 } named ? named : [DefaultName];

    public static bool Is(AppSettings settings, string name) =>
        Names(settings).Contains(name, StringComparer.OrdinalIgnoreCase);
}
