namespace SunshineHelper.Infrastructure.Display;

/// <summary>
/// Counts the changes made to the display, shared by <see cref="HdrModule"/> and
/// <see cref="PrimaryDisplayModule"/>. The late readback of a resolution change acts only
/// while no newer change started: an HDR switch of the next profile already moves the
/// display, before its resolution request arrives (D-TELA-CONFERENCIA-ANTIGA).
/// </summary>
public sealed class DisplayChangeTurns
{
    private int _turn;

    /// <summary>The turn of the latest change.</summary>
    public int Current => Volatile.Read(ref _turn);

    /// <summary>Starts a new change and returns its turn.</summary>
    public int Next() => Interlocked.Increment(ref _turn);
}
