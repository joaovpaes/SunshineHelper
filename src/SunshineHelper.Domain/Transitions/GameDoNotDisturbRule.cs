namespace SunshineHelper.Domain.Transitions;

/// <summary>What Windows' automatic rule "turn on do not disturb when playing a game" says.</summary>
public enum GameDoNotDisturbState
{
    /// <summary>No record, or one in a format this version does not read.</summary>
    Unknown,

    /// <summary>The person never touched the box, which Windows ships checked.</summary>
    OnByDefault,

    On,

    Off,
}

/// <summary>
/// Reads the record Windows keeps for that rule (E25c, addendum E25 of docs/adr/0034-transicoes-sem-windows.md). The
/// format is not documented (a Bond "CB" record that wraps another one), so anything unexpected is
/// <see cref="GameDoNotDisturbState.Unknown"/>, never a guess. Read only: the app never writes it.
/// </summary>
public static class GameDoNotDisturbRule
{
    private const int StopType = 0;
    private const int BoolType = 2;
    private const int EnabledFieldId = 20;

    private static readonly byte[] _magic = [0x43, 0x42, 0x01, 0x00];

    private static readonly byte[] _untouched = [0x43, 0x42, 0x01, 0x00, 0x0A, 0x02, 0x01, 0x00, 0x2A, 0x2A, 0x00, 0x00, 0x00];

    public static GameDoNotDisturbState Read(byte[]? record)
    {
        if (record is null || !record.AsSpan().StartsWith(_magic))
        {
            return GameDoNotDisturbState.Unknown;
        }

        if (record.AsSpan().SequenceEqual(_untouched))
        {
            return GameDoNotDisturbState.OnByDefault;
        }

        int inner = record.AsSpan(_magic.Length).IndexOf(_magic);
        return inner < 0
            ? GameDoNotDisturbState.Unknown
            : ReadEnabled(record.AsSpan(_magic.Length + inner + _magic.Length));
    }

    /// <summary>Walks the inner record's fields, in id order, up to "enabled". A false value is left out.</summary>
    private static GameDoNotDisturbState ReadEnabled(ReadOnlySpan<byte> fields)
    {
        int at = 0;
        while (at < fields.Length)
        {
            int header = fields[at++];
            int type = header & 0x1F;
            int id = header >> 5;
            if (id == 6 && at < fields.Length)
            {
                id = fields[at++];
            }

            if (type == StopType || id > EnabledFieldId)
            {
                return GameDoNotDisturbState.Off;
            }

            if (type != BoolType || at >= fields.Length)
            {
                return GameDoNotDisturbState.Unknown;
            }

            bool value = fields[at++] != 0;
            if (id == EnabledFieldId)
            {
                return value ? GameDoNotDisturbState.On : GameDoNotDisturbState.Off;
            }
        }

        return GameDoNotDisturbState.Unknown;
    }
}
