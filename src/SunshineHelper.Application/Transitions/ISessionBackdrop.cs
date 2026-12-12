namespace SunshineHelper.Application.Transitions;

/// <summary>The app's black window just above the desktop during a session, as <see cref="SessionBackdropModule"/> needs it
/// (E25b).</summary>
public interface ISessionBackdrop
{
    /// <summary>Puts the window on the screen, behind every other window and without the focus.</summary>
    Task ShowAsync(CancellationToken cancellationToken);

    /// <summary>Takes the window down; true when it was on the screen.</summary>
    Task<bool> HideAsync(CancellationToken cancellationToken);
}
