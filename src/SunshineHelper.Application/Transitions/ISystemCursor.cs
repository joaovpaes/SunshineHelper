namespace SunshineHelper.Application.Transitions;

/// <summary>The Windows mouse pointers, as <see cref="HideCursorModule"/> needs them (I41).</summary>
public interface ISystemCursor
{
    /// <summary>Swaps every system pointer for a see-through one; false when Windows did not take all of them (the ones
    /// already swapped are put back).</summary>
    bool Hide();

    /// <summary>Has Windows reload the person's pointers from their saved choice; false when Windows refused.</summary>
    bool Restore();
}
