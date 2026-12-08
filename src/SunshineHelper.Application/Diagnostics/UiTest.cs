using System.Globalization;
using System.Text;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>
/// <c>SunshineHelper.exe --ui-test &lt;fake-game.exe&gt;</c> (ROADMAP TA5, docs/regras/testes-automatizados.md):
/// the CI starts the real app with a scripted controller and a fake game, and the app drives its own
/// overlay end to end. Without the flag nothing changes.
/// </summary>
public static class UiTestRequest
{
    public const string Flag = "--ui-test";

    /// <summary>The path of the fake game after the flag, or null when the flag is absent or has no path
    /// (a test without a game proves nothing, so it does not run).</summary>
    public static string? Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        for (int i = 0; i < args.Count - 1; i++)
        {
            if (string.Equals(args[i], Flag, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(args[i + 1])
                && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                return args[i + 1];
            }
        }

        return null;
    }

    /// <summary>True when the flag is on the command line, with or without a path.</summary>
    public static bool IsRequested(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        return args.Any(a => string.Equals(a, Flag, StringComparison.OrdinalIgnoreCase));
    }

    public const string StopFlag = "--ui-test-stop";

    /// <summary>Where the scenario stops (E48e): anything unknown or missing runs it whole.</summary>
    public static UiTestStop ParseStop(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        for (int i = 0; i < args.Count - 1; i++)
        {
            if (string.Equals(args[i], StopFlag, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1].ToUpperInvariant() switch
                {
                    "HOLD" => UiTestStop.Hold,
                    "FATAL" => UiTestStop.Fatal,
                    "EXIT" => UiTestStop.Exit,
                    _ => UiTestStop.None,
                };
            }
        }

        return UiTestStop.None;
    }
}

/// <summary>How the scenario ends (E48e, P2): the CI script then checks that the PC comes back.</summary>
public enum UiTestStop
{
    /// <summary>The whole scenario, and the app closes clean.</summary>
    None,

    /// <summary>Stops with the stream on and the game frozen, and waits there: the script kills the app
    /// and opens it again (pr-9b-bandeja-2, passo 2; i2-pausa-admin-1, passo 3).</summary>
    Hold,

    /// <summary>Stops with the stream on and the game frozen, then throws on a thread of its own: the
    /// safety net must let the game go and undo the session before the app dies (m25, passos 3 e 4).</summary>
    Fatal,

    /// <summary>Stops with the stream on and the game frozen, then leaves the way the tray's Exit does: the
    /// closing app must let the game go (E48f: adr0019-pr-i1-pausa-2, passo 5; q3-congelar-playnite, passo 3).</summary>
    Exit,
}

/// <summary>One check of the scenario: what was expected and whether it held.</summary>
public sealed record UiTestStep(string Name, bool Passed, string Detail);

/// <summary>What the scenario found; the CI step reads it from <c>diagnosticos\ui-test.json</c>.</summary>
public sealed class UiTestReport
{
    private readonly List<UiTestStep> _steps = [];

    public IReadOnlyList<UiTestStep> Steps => _steps;

    /// <summary>No step at all fails: a test that checked nothing proves nothing.</summary>
    public bool Passed => _steps.Count > 0 && _steps.All(s => s.Passed);

    public void Add(string name, bool passed, string detail = "") => _steps.Add(new UiTestStep(name, passed, detail));

    /// <summary>Fixed order, no external dependency (the app has no reflection-free JSON context for this).</summary>
    public string ToJson()
    {
        var json = new StringBuilder();
        json.Append(CultureInfo.InvariantCulture, $"{{\"passed\":{(Passed ? "true" : "false")},\"steps\":[");
        for (int i = 0; i < _steps.Count; i++)
        {
            UiTestStep step = _steps[i];
            json.Append(i == 0 ? "" : ",")
                .Append("{\"name\":").Append(Quote(step.Name))
                .Append(",\"passed\":").Append(step.Passed ? "true" : "false")
                .Append(",\"detail\":").Append(Quote(step.Detail))
                .Append('}');
        }

        return json.Append("]}").ToString();
    }

    private static string Quote(string text) =>
        "\"" + text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
}
