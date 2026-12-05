using SunshineHelper.App;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.Overlay;

namespace SunshineHelper.App.Services;

/// <summary>
/// The Windows calls of <see cref="OverlayHost"/> (ROADMAP PC2a): the window in front, the focus,
/// the overlay window itself, the screen modes and the texts. In the app each member calls what
/// the host called directly before (<see cref="WindowsOverlayDesktop"/>); the characterization
/// tests pass a fake that records the order of the calls.
/// </summary>
internal interface IOverlayDesktop
{
    /// <summary>The window in front right now.</summary>
    nint GetForeground();

    /// <summary>The process of the window in front right now (0 when there is none).</summary>
    int GetForegroundProcessId();

    /// <summary>Asks Windows to bring <paramref name="window"/> to the front.</summary>
    FocusOutcome Focus(nint window);

    /// <summary>Restores a minimized window; true when it was minimized.</summary>
    bool Restore(nint window);

    /// <summary>The resolutions the screen offers.</summary>
    IReadOnlyList<Resolution> ScreenResolutions();

    /// <summary>The program's name, or "-" when there is none or it is already gone.</summary>
    string ProgramName(int processId);

    /// <summary>The text of a key in the current language (the key itself when missing).</summary>
    string Text(string key);

    /// <summary>A new overlay window, not shown yet.</summary>
    IOverlaySurface CreateSurface(Func<string?, string> displayName);

    /// <summary>Makes a diagnostic package from the overlay (ADR 0038).</summary>
    Task<CreatedPackage> CreatePackageAsync();
}

/// <summary>The overlay window as <see cref="OverlayHost"/> uses it.</summary>
internal interface IOverlaySurface
{
    nint Handle { get; }

    /// <summary>Shows the window; with <paramref name="takeFocus"/> false, without activating it.</summary>
    void Open(bool takeFocus);

    void Render(OverlayModel model, OverlayView view);

    void Close();
}
