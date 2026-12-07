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
