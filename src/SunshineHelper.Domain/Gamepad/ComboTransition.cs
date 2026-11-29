namespace SunshineHelper.Domain.Gamepad;

/// <summary>What one reading changed in a controller's combo count
/// (<see cref="ComboDetector.Step"/>). Every field is null when nothing changed, which is
/// the case for almost every reading. When more than one is set, they happened in this
/// order: <see cref="Cancelled"/>, then <see cref="Started"/>, then <see cref="Fired"/>.</summary>
public readonly record struct ComboTransition
{
    /// <summary>The combo whose count stopped before its hold time: a button was let go, an
    /// extra one was pressed, or the controller went away.</summary>
    public ComboDefinition? Cancelled { get; init; }

    /// <summary>How long <see cref="Cancelled"/> had been held when it was cancelled.</summary>
    public TimeSpan CancelledAfter { get; init; }

    /// <summary>The combo whose count started on this reading (exactly its buttons are now
    /// down).</summary>
    public ComboDefinition? Started { get; init; }

    /// <summary>The combo that fired on this reading.</summary>
    public ComboDefinition? Fired { get; init; }
}
