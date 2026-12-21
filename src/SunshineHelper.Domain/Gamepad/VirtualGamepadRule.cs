namespace SunshineHelper.Domain.Gamepad;

/// <summary>What keeps the overlay from reading the controller Sunshine creates (ADR 0042, addendum).</summary>
[Flags]
public enum VirtualGamepadProblems
{
    None = 0,

    /// <summary>The ViGEmBus driver is not installed.</summary>
    DriverMissing = 1,

    /// <summary><c>gamepad_driver</c> is not <c>vigembus</c> (missing: Sunshine asks the person to choose).</summary>
    DriverOptionNotViGEm = 2,

    /// <summary><c>gamepad</c> is not <c>x360</c> (missing: Sunshine's automatic choice).</summary>
    GamepadNotX360 = 4,
}

/// <summary>The result of one look. The options are null when <c>sunshine.conf</c> does not set
/// them; <paramref name="ConfigRead"/> and <paramref name="DriverInstalled"/> say what could be read.</summary>
public sealed record VirtualGamepadVerdict(
    VirtualGamepadProblems Problems,
    bool ConfigRead,
    bool? DriverInstalled,
    string? DriverOption,
    string? GamepadOption)
{
    /// <summary>Something could be read: without it there is nothing to say either way.</summary>
    public bool IsKnown => ConfigRead || DriverInstalled is not null;

    /// <summary>Everything was read and everything is as the overlay needs it.</summary>
    public bool IsOk => ConfigRead && DriverInstalled == true && Problems == VirtualGamepadProblems.None;

    /// <summary>One line for the log and the diagnostic package. The option values are Sunshine's
    /// own words, never a path or anything personal (P11).</summary>
    public string Describe()
    {
        string driver = DriverInstalled switch
        {
            true => "ViGEmBus installed",
            false => "ViGEmBus not installed",
            null => "ViGEmBus unknown",
        };
        string options = ConfigRead
            ? "gamepad_driver " + (DriverOption ?? "(default)") + " · gamepad " + (GamepadOption ?? "(default)")
            : "sunshine.conf not read";
        string result = Problems == VirtualGamepadProblems.None
            ? (IsOk ? "ok" : "incomplete")
            : "problems: " + Problems.ToString();
        return driver + " · " + options + " · " + result;
    }
}

/// <summary>
/// Checks that Sunshine creates the controller the overlay reads: ViGEmBus installed,
/// <c>gamepad_driver = vigembus</c> and <c>gamepad = x360</c> (ADR 0042, CT1). Only reads (P8).
/// What could not be read is never reported as a problem.
/// </summary>
public static class VirtualGamepadRule
{
    public const string DriverKey = "gamepad_driver";
    public const string GamepadKey = "gamepad";
    public const string ExpectedDriver = "vigembus";
    public const string ExpectedGamepad = "x360";

    public static VirtualGamepadVerdict Evaluate(string? sunshineConf, bool? driverInstalled)
    {
        var problems = driverInstalled == false ? VirtualGamepadProblems.DriverMissing : VirtualGamepadProblems.None;
        string? driverOption = null, gamepadOption = null;

        if (sunshineConf is not null)
        {
            driverOption = Value(sunshineConf, DriverKey);
            gamepadOption = Value(sunshineConf, GamepadKey);
            if (!string.Equals(driverOption, ExpectedDriver, StringComparison.OrdinalIgnoreCase))
            {
                problems |= VirtualGamepadProblems.DriverOptionNotViGEm;
            }

            if (!string.Equals(gamepadOption, ExpectedGamepad, StringComparison.OrdinalIgnoreCase))
            {
                problems |= VirtualGamepadProblems.GamepadNotX360;
            }
        }

        return new VirtualGamepadVerdict(problems, sunshineConf is not null, driverInstalled, driverOption, gamepadOption);
    }

    /// <summary>The value of <c>key = value</c>; the last one wins, as in Sunshine. Null when absent.</summary>
    private static string? Value(string conf, string key)
    {
        string? found = null;
        foreach (string raw in conf.Split('\n'))
        {
            string line = raw.Trim();
            int equals = line.IndexOf('=', StringComparison.Ordinal);
            if (equals > 0 && !line.StartsWith('#')
                && line.AsSpan(0, equals).Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                found = line[(equals + 1)..].Trim();
            }
        }

        return string.IsNullOrEmpty(found) ? null : found;
    }
}
