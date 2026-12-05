namespace SunshineHelper.Application.Diagnostics;

/// <summary>A deliberate crash for the PC test of the safety net (M25,
/// docs/testes/m25-tratador-global.md). Off unless the app is started with
/// <c>--crash-test ui|fatal</c>.</summary>
public enum CrashTestMode
{
    None,

    /// <summary>Each overlay opening throws on the UI thread: the first two only warn, the
    /// third takes the app down.</summary>
    Ui,

    /// <summary>The first overlay opening (with the game frozen) throws on a thread of its
    /// own, which takes the process down at once.</summary>
    Fatal,
}

public static class CrashTestModes
{
    public const string Flag = "--crash-test";

    /// <summary>Anything unknown or missing means no test: a typo must never crash the app.</summary>
    public static CrashTestMode Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        for (int i = 0; i < args.Count - 1; i++)
        {
            if (string.Equals(args[i], Flag, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1].ToUpperInvariant() switch
                {
                    "UI" => CrashTestMode.Ui,
                    "FATAL" => CrashTestMode.Fatal,
                    _ => CrashTestMode.None,
                };
            }
        }

        return CrashTestMode.None;
    }
}
