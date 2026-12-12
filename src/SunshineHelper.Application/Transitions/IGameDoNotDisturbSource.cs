namespace SunshineHelper.Application.Transitions;

/// <summary>The record Windows keeps for its "do not disturb when playing a game" rule, as
/// <see cref="GameDoNotDisturbReport"/> needs it (E25c). Read only.</summary>
public interface IGameDoNotDisturbSource
{
    /// <summary>The record's bytes; null when there is none or it cannot be read.</summary>
    byte[]? ReadRecord();
}
