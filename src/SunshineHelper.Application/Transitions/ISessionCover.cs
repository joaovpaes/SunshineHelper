namespace SunshineHelper.Application.Transitions;

/// <summary>Something of Windows that the session hides and the desktop mode shows for a while
/// (docs/adr/0070-modo-desktop-para-corrigir-erros.md). Each one only touches what this session hid, and forgets it when the
/// session is reverted. Both are called in the session's turn, never next to its start or end.</summary>
public interface ISessionCover
{
    /// <summary>Shows what this session hid; nothing when it hid nothing.</summary>
    Task UncoverAsync(CancellationToken cancellationToken);

    /// <summary>Hides again what <see cref="UncoverAsync"/> showed; nothing when it showed nothing or the session was reverted
    /// meanwhile.</summary>
    Task CoverAsync(CancellationToken cancellationToken);
}
