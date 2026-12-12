using SunshineHelper.Application.Launcher;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Infrastructure.Launcher;

/// <summary>
/// <see cref="IPlayniteSafeStart"/> over Windows (addendum 9 of
/// docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md). Playnite creates <c>safestart.flag</c> when it
/// starts and deletes it once its main view is open and the startup library update is done; a stream that ends
/// sooner leaves it, and the next opening asks about safe mode. Installed Playnite keeps it in
/// <c>%AppData%\Playnite</c>, portable Playnite next to its program, so both places are looked at. Only this one
/// file is ever deleted, never anything else of Playnite (P5). Like <see cref="WindowsPlayniteRestartProbe"/>,
/// this file is also compiled into SunshineHelper.LaunchWait by link: no reflection, only the framework.
/// </summary>
public sealed class WindowsPlayniteSafeStart(string program, string settingsPath, string appDataFolder) : IPlayniteSafeStart
{
    public const string MarkerFileName = "safestart.flag";

    public static string DefaultAppDataFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Playnite");

    public bool SwitchOn() => WindowsPlayniteRestartProbe.ReadSwitch(settingsPath, FeatureCatalog.ClearPlayniteSafeStartKey);

    public bool DesktopOpen() => WindowsPlayniteRestartProbe.IsRunningInThisSession(WindowsPlayniteRestartProbe.DesktopProcessName);

    public SafeStartClearResult Clear()
    {
        int removed = 0;
        foreach (string folder in Folders())
        {
            string marker = Path.Combine(folder, MarkerFileName);
            try
            {
                if (File.Exists(marker))
                {
                    File.Delete(marker);
                    removed++;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new SafeStartClearResult(removed, ex.GetType().Name);
            }
        }

        return new SafeStartClearResult(removed, null);
    }

    private IEnumerable<string> Folders()
    {
        yield return appDataFolder;
        if (Path.GetDirectoryName(Path.GetFullPath(program)) is { } programFolder
            && !string.Equals(Path.GetFullPath(programFolder), Path.GetFullPath(appDataFolder), StringComparison.OrdinalIgnoreCase))
        {
            yield return programFolder;
        }
    }
}
