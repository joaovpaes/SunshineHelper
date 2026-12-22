using System.Text.Json;
using System.Text.RegularExpressions;

namespace SunshineHelper.Domain.Launcher;

/// <summary>
/// Whether the app Sunshine is streaming opens through the gate (<c>SunshineHelper.LaunchWait.exe</c>,
/// docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md): the Playnite stream. Only that stream hides the mouse
/// and the taskbar and shows the black backdrop; Desktop and any other app stay as they are (PV14, addendum E25 of
/// docs/adr/0034-transicoes-sem-windows.md).
/// </summary>
public static partial class LaunchWaitApps
{
    /// <param name="appsJson">The text of Sunshine's <c>apps.json</c>; null when it could not be read.</param>
    /// <param name="appName">The streamed app, from <c>SUNSHINE_APP_NAME</c>; null when Sunshine did not say.</param>
    /// <returns>False in any doubt: no name, no file, a file it does not understand, or no such app.</returns>
    public static bool OpensThroughGate(string? appsJson, string? appName)
    {
        if (string.IsNullOrEmpty(appName) || string.IsNullOrWhiteSpace(appsJson))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(appsJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("apps", out var apps)
                || apps.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            foreach (var app in apps.EnumerateArray())
            {
                if (app.ValueKind == JsonValueKind.Object
                    && app.TryGetProperty("name", out var name)
                    && name.ValueKind == JsonValueKind.String
                    && string.Equals(name.GetString(), appName, StringComparison.Ordinal))
                {
                    return app.TryGetProperty("cmd", out var cmd)
                        && cmd.ValueKind == JsonValueKind.String
                        && GatePath().IsMatch(cmd.GetString()!);
                }
            }
        }
        catch (JsonException)
        {
            // Sunshine may be rewriting the file: in doubt, nothing is hidden.
        }

        return false;
    }

    // The gate's own file name, with or without its folder, never a longer name that ends or starts the same way.
    [GeneratedRegex(@"(?<![\w.])SunshineHelper\.LaunchWait\.exe(?![\w.])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex GatePath();
}
