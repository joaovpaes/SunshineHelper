using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Application.Transitions;

/// <summary>
/// Tells the curtain that a game's window went (hidden or destroyed), the moment it happens and without any polling (P13):
/// leaving a game from its own menu puts Playnite in front before Playnite says the game stopped, so the curtain cannot wait for
/// that notice (D-CORTINA-SAIDA-PELO-JOGO, docs/adr/0034-transicoes-sem-windows.md). Read-only: it never touches the window.
/// </summary>
public interface IGameWindowWatch
{
    /// <summary>Calls <paramref name="gone"/> on the app's UI thread when <paramref name="window"/> of <paramref name="process"/>
    /// is hidden or destroyed. Must be called on the UI thread; disposing stops it.</summary>
    IDisposable Watch(ProcessIdentity process, nint window, Action gone);
}
