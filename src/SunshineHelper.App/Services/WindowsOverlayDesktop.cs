using System.Diagnostics;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.DesktopWindows;
using SunshineHelper.Infrastructure.Display;
using SunshineHelper.Infrastructure.Overlay;

namespace SunshineHelper.App.Services;

/// <summary>The Windows calls of the overlay in the app; each member only forwards to what
/// <see cref="OverlayHost"/> called directly before (ROADMAP PC2a).</summary>
internal sealed class WindowsOverlayDesktop : IOverlayDesktop
{
    private readonly Action<string>? _cadenceLog;
    private readonly Action<string>? _focusLog;
    private readonly IDiagnosticLog _errors;

    public WindowsOverlayDesktop(Action<string>? cadenceLog = null, Action<string>? focusLog = null, IDiagnosticLog? errors = null)
    {
        _errors = errors ?? NullDiagnosticLog.Instance;
        _cadenceLog = cadenceLog;
        _focusLog = focusLog;
    }

    public nint GetForeground() => WindowsForegroundFocus.GetForeground();

    public int GetForegroundProcessId() => WindowsForegroundFocus.GetForegroundProcessId();

    public Task<FocusOutcome> RequestFocusAsync(nint window) => WindowsForegroundFocus.FocusAsync(window, _focusLog);

    public Task<FocusOutcome> FocusAsync(nint window) => Task.Run(() => RequestFocusAsync(window));

    public void UnlockFocus() => WindowsForegroundFocus.SendUnlockKey();

    public bool Restore(nint window) => WindowsDesktopWindowList.Restore(window);

    public IReadOnlyList<Resolution> ScreenResolutions() => WindowsScreenResolutions.List();

    public Resolution? CurrentResolution()
    {
        try
        {
            var mode = WindowsDisplayModeAccess.Instance.ReadCurrent();
            return new Resolution(mode.Width, mode.Height);
        }
        catch (InvalidOperationException)
        {
            // Unreadable: nothing to compare, so the overlay covers nothing.
            return null;
        }
    }

    public string ProgramName(int processId)
    {
        if (processId <= 0)
        {
            return "-";
        }

        try
        {
            using var process = Process.GetProcessById(processId);
            return process.ProcessName;
        }
        catch (ArgumentException)
        {
            return "-";
        }
        catch (InvalidOperationException)
        {
            return "-";
        }
    }

    public string Text(string key) =>
        System.Windows.Application.Current.TryFindResource(key) as string ?? key;

    public IOverlaySurface CreateSurface(Func<string?, string> displayName, ScreenPicture? cover) =>
        new OverlayWindow
        {
            DisplayName = displayName,
            CadenceLog = _cadenceLog,
            Errors = _errors,
            GamePicture = cover?.Image as System.Windows.Media.ImageSource,
            BlendedByWindows = true,
        };

    public ScreenPicture? TakeScreenPicture()
    {
        try
        {
            var (seenWidth, seenHeight) = GdiScreenCopy.SeenSize();
            return GdiScreenCopy.Copy((bitmap, width, height) =>
            {
                // A copy of its own, frozen so it is free to draw: the bitmap is deleted right after.
                var image = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(
                    bitmap,
                    0,
                    new System.Windows.Int32Rect(0, 0, width, height),
                    System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                image.Freeze();
                return new ScreenPicture(image, width, height, seenWidth, seenHeight);
            });
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            // Out of graphics memory or the screen changed meanwhile: the session falls back to the window of today.
            return null;
        }
    }

    public Task<CreatedPackage> CreatePackageAsync() =>
        // Event logs and the other programs' files take a while: off the overlay's thread.
        Task.Run(() => DiagnosticPackageCreator.CreateAsync(null, "overlay", CancellationToken.None));
}
