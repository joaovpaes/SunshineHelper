namespace SunshineHelper.Domain.Session;

/// <summary>D-OVERLAY-RESOLUCAO-CONGELADO: whether a change made from the overlay has to hide what is
/// behind it. A frozen game cannot redraw at a new resolution, so it stays at the old size and the
/// rest of the screen shows what is under it until the overlay closes.</summary>
public static class FrozenScreenCover
{
    public static bool Needed(bool gameFrozen, DesiredEnvironment? before, DesiredEnvironment after)
    {
        ArgumentNullException.ThrowIfNull(after);

        return gameFrozen && after.Resolution is { } resolution && resolution != before?.Resolution;
    }
}
