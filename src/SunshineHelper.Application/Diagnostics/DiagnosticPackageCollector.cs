using System.Globalization;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>
/// Asks every source for its part of a diagnostic package, one after the other. A source
/// that fails to read still leaves a line in the package (its warning), and the others go
/// on: the collection itself never fails (ADR 0038).
/// </summary>
public sealed class DiagnosticPackageCollector(IReadOnlyList<IDiagnosticSource> sources)
{
    public async Task<IReadOnlyList<DiagnosticSourceResult>> CollectAsync(DiagnosticWindow window, CancellationToken cancellationToken)
    {
        List<DiagnosticSourceResult> results = [];
        foreach (var source in sources)
        {
            try
            {
                results.Add(await source.CollectAsync(window, cancellationToken).ConfigureAwait(false));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException)
            {
                results.Add(new DiagnosticSourceResult(source.Name) { Warnings = ["could not be read (" + ex.GetType().Name + ")"] });
            }
        }

        return results;
    }
}

/// <summary>
/// <c>SunshineHelper.exe --diagnose [--horas N]</c>: writes a diagnostic package of the last
/// N hours and exits, without opening a window (ADR 0038). <c>--hours</c> works too. Without
/// it, <see cref="Hours"/> is null and the window is the last session's (<see cref="LastSessionWindow"/>).
/// </summary>
public sealed record DiagnoseRequest(int? Hours)
{
    public const string Flag = "--diagnose";
    public const int DefaultHours = 2;
    public const int MaxHours = 168;

    public static bool IsRequested(IReadOnlyList<string> args) =>
        args.Any(arg => string.Equals(arg, Flag, StringComparison.OrdinalIgnoreCase));

    /// <summary>The request, or null with <paramref name="error"/> saying what is wrong.</summary>
    public static DiagnoseRequest? Parse(IReadOnlyList<string> args, out string? error)
    {
        ArgumentNullException.ThrowIfNull(args);
        error = null;
        int? hours = null;
        for (int i = 0; i < args.Count; i++)
        {
            if (!string.Equals(args[i], "--horas", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(args[i], "--hours", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (i + 1 >= args.Count
                || !int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int value)
                || value < 1 || value > MaxHours)
            {
                error = string.Create(CultureInfo.InvariantCulture, $"--horas needs a whole number from 1 to {MaxHours}");
                return null;
            }

            hours = value;
        }

        return new DiagnoseRequest(hours);
    }
}
