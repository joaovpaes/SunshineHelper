using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.Transitions;

/// <param name="ImagePath">The reduced copy to draw; null for the generated card.</param>
public sealed record CurtainCover(CurtainCoverSource Source, string? ImagePath)
{
    public static CurtainCover Generated { get; } = new(CurtainCoverSource.Generated, null);
}

/// <summary>The pictures of the games' cards (E23e, docs/adr/0060-identidade-visual.md). Only pictures already on the PC: nothing is
/// downloaded. Never throws.</summary>
public interface ICurtainCovers
{
    /// <summary>Waits very little: what is not ready becomes the generated card, and the curtain never swaps it later.</summary>
    /// <param name="coverPath">Playnite's cover of the game; empty when it said none.</param>
    /// <param name="processId">The running game, for its icon; 0 when unknown.</param>
    CurtainCover Pick(string game, string coverPath, int processId);

    /// <summary>Keeps the icon of the running game for the next time, without making anyone wait.</summary>
    /// <summary>The full path of the reduced copy the user chose for a profile's card; null when it is not there.</summary>
    string? CardImage(string fileName);

    void KeepIcon(string game, int processId);
}
