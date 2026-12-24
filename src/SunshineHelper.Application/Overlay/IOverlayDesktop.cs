using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The Windows calls of <c>OverlaySession</c> (ROADMAP PC2a): the window in front, the focus,
/// the overlay window itself, the screen modes and the texts. In the app each member calls what
/// the host called directly before (<c>WindowsOverlayDesktop</c>); the characterization
/// tests pass a fake that records the order of the calls.
/// </summary>
public interface IOverlayDesktop
{
    /// <summary>The window in front right now.</summary>
    nint GetForeground();

    /// <summary>The process of the window in front right now (0 when there is none).</summary>
    int GetForegroundProcessId();

    /// <summary>Asks Windows to bring <paramref name="window"/> to the front. The requests go out at once, on the
    /// overlay's thread; a switch that shows up a moment later is waited for without holding that thread (REF4).</summary>
    Task<FocusOutcome> RequestFocusAsync(nint window);

    /// <summary>Same as <see cref="RequestFocusAsync"/>, with the requests away from the overlay's thread too: Windows may
    /// take more than 100 ms to answer them, and that thread draws the way out (D-OVERLAY-FECHAR-TRAVA).</summary>
    Task<FocusOutcome> FocusAsync(nint window);

    /// <summary>Sends the key no program uses, which lets this app take the front a moment later.</summary>
    void UnlockFocus();

    /// <summary>Restores a minimized window; true when it was minimized.</summary>
    bool Restore(nint window);

    /// <summary>The resolutions the screen offers.</summary>
    IReadOnlyList<Resolution> ScreenResolutions();

    /// <summary>The resolution the main screen is in right now.</summary>
    Resolution? CurrentResolution();

    /// <summary>The program's name, or "-" when there is none or it is already gone.</summary>
    string ProgramName(int processId);

    /// <summary>The text of a key in the current language (the key itself when missing).</summary>
    string Text(string key);

    /// <summary>A new overlay window, not shown yet. With a <paramref name="cover"/> the window is opaque and shows it
    /// under its veil instead of the screen behind it (PV2, D-OVERLAY-PAUSA-QUADROS).</summary>
    IOverlaySurface CreateSurface(Func<string?, string> displayName, ScreenPicture? cover);

    /// <summary>A picture of the main screen as it is now; null when Windows refused (PV2, D-OVERLAY-PAUSA-QUADROS).</summary>
    ScreenPicture? TakeScreenPicture();

    /// <summary>Makes a diagnostic package from the overlay (ADR 0038).</summary>
    Task<CreatedPackage> CreatePackageAsync();
}

/// <summary>The overlay window as <c>OverlaySession</c> uses it.</summary>
public interface IOverlaySurface
{
    nint Handle { get; }

    /// <summary>Shows the window; with <paramref name="takeFocus"/> false, without activating it.</summary>
    void Open(bool takeFocus);

    /// <summary>Shows the window with nothing to see and without activating it, so the administrator task can
    /// give it the front (D-OVERLAY-ADMIN-FLUIDEZ); <see cref="Reveal"/> brings it in.</summary>
    void OpenHidden();

    /// <summary>The way in of a window opened with <see cref="OpenHidden"/>.</summary>
    void Reveal();

    /// <summary>Shows the window outside the screen and without activating it, only so that the next one
    /// opens faster (D-OVERLAY-PRIMEIRA-ABERTURA); it is closed right after.</summary>
    void OpenOffScreen();

    void Render(OverlayModel model, OverlayView view);

    /// <summary>Fits the window to the screen as it is now and hides everything behind it until it
    /// closes (D-OVERLAY-RESOLUCAO-CONGELADO). A window that shows the picture of the frozen game keeps showing it (FL2);
    /// any other turns black.</summary>
    /// <returns>True when the picture of the game stays on screen.</returns>
    bool CoverBehind();

    /// <summary>PV2 (D-OVERLAY-PAUSA-QUADROS): puts the picture of the frozen game under the
    /// veil of a window already on screen and makes the window opaque, for the window opened with
    /// <see cref="OpenHidden"/> before the game froze. False when this window cannot become opaque (mixed by WPF).</summary>
    bool CoverWith(ScreenPicture picture);

    /// <summary>Starts the way out; the window closes at the end of it.</summary>
    void Close();

    /// <summary>Ends when the window is off the screen, after <see cref="Close"/>.</summary>
    Task WaitUntilGoneAsync();
}
