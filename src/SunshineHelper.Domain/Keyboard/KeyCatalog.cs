namespace SunshineHelper.Domain.Keyboard;

/// <summary>
/// The keys a shortcut may use, by the name stored in settings.json, with the Windows virtual-key
/// code each one is sent as (docs/adr/0015-overlay-pelo-controle.md, PR H). Pure: no Windows API
/// here, so the rules are tested in the CI. Names are matched without regard to case; the
/// canonical spelling is the one in <see cref="Names"/>.
/// </summary>
public static class KeyCatalog
{
    /// <summary>The modifier keys, which a shortcut holds down while it presses its main key.</summary>
    private static readonly string[] _modifiers = ["Ctrl", "Alt", "Shift", "Win"];

    private static readonly Dictionary<string, int> _codes = Build();

    // Keys the keyboard sends with the "extended" flag; without it Windows reads the numeric
    // keypad versions of these instead.
    private static readonly HashSet<int> _extended = [0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x2D, 0x2E, 0x5B];

    /// <summary>Every accepted key, in a stable order, spelled the canonical way.</summary>
    public static IReadOnlyList<string> Names { get; } = [.. _codes.Keys];

    /// <summary>True when the name is a known key.</summary>
    public static bool IsKnown(string? name) => name is not null && _codes.ContainsKey(name);

    /// <summary>Ctrl, Alt, Shift or Win.</summary>
    public static bool IsModifier(string? name) =>
        name is not null && Array.Exists(_modifiers, modifier => string.Equals(modifier, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The canonical spelling of a known key ("alt" becomes "Alt"); null when unknown.</summary>
    public static string? Canonical(string? name)
    {
        if (name is null)
        {
            return null;
        }

        foreach (var known in _codes.Keys)
        {
            if (string.Equals(known, name, StringComparison.OrdinalIgnoreCase))
            {
                return known;
            }
        }

        return null;
    }

    /// <summary>The virtual-key code of a known key; null when unknown.</summary>
    public static int? VirtualKey(string? name) =>
        name is not null && _codes.TryGetValue(name, out int code) ? code : null;

    /// <summary>Whether the key has to be sent with the extended-key flag.</summary>
    public static bool IsExtended(int virtualKey) => _extended.Contains(virtualKey);

    /// <summary>The virtual-key codes of a shortcut in the order they are pressed: the modifiers
    /// first, in the order given, then the rest. Null when a name is unknown.</summary>
    public static IReadOnlyList<int>? ToPressOrder(IReadOnlyList<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);

        var modifiers = new List<int>();
        var others = new List<int>();
        foreach (string key in keys)
        {
            if (VirtualKey(key) is not { } code)
            {
                return null;
            }

            (IsModifier(key) ? modifiers : others).Add(code);
        }

        modifiers.AddRange(others);
        return modifiers;
    }

    private static Dictionary<string, int> Build()
    {
        var codes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Ctrl"] = 0x11,
            ["Alt"] = 0x12,
            ["Shift"] = 0x10,
            ["Win"] = 0x5B,
            ["Esc"] = 0x1B,
            ["Enter"] = 0x0D,
            ["Tab"] = 0x09,
            ["Space"] = 0x20,
            ["Backspace"] = 0x08,
            ["Delete"] = 0x2E,
            ["Insert"] = 0x2D,
            ["Home"] = 0x24,
            ["End"] = 0x23,
            ["PageUp"] = 0x21,
            ["PageDown"] = 0x22,
            ["Up"] = 0x26,
            ["Down"] = 0x28,
            ["Left"] = 0x25,
            ["Right"] = 0x27,
            ["PrintScreen"] = 0x2C,
        };

        for (char letter = 'A'; letter <= 'Z'; letter++)
        {
            codes[letter.ToString()] = letter;
        }

        for (char digit = '0'; digit <= '9'; digit++)
        {
            codes[digit.ToString()] = digit;
        }

        for (int number = 1; number <= 24; number++)
        {
            codes["F" + number.ToString(System.Globalization.CultureInfo.InvariantCulture)] = 0x6F + number;
        }

        return codes;
    }
}
