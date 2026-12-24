using System.Windows;
using System.Windows.Interop;
using SunshineHelper.Infrastructure.Transitions;

namespace SunshineHelper.App;

/// <summary>
/// The black session backdrop (E25b, addendum E25 of docs/adr/0034-transicoes-sem-windows.md): covers the primary screen
/// just above the desktop, never takes the focus and follows the resolution. No content and no text, so no XAML.
/// </summary>
internal sealed class BackdropWindow : Window
{
    private const int WmWindowPosChanging = 0x0046;
    private const int WmDisplayChange = 0x007E;

    private nint _handle;
    private bool _placing;
    private bool _open;

    public BackdropWindow()
    {
        Title = "SunshineHelper";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        SetResourceReference(BackgroundProperty, "Brush.Backdrop");
    }

    /// <summary>Puts the window on the screen behind everything (a no-op if it is already there).</summary>
    internal void Open()
    {
        if (_open)
        {
            return;
        }

        _open = true;
        if (_handle == 0)
        {
            _handle = new WindowInteropHelper(this).EnsureHandle();
            HwndSource.FromHwnd(_handle)?.AddHook(WndProc);
            DesktopLevelWindow.ApplyStyles(_handle);
        }

        Fit();
        Place(); // Before it shows: it must never appear in front of the game, not even for a frame.
        Show();
    }

    /// <summary>Takes the window off the screen; true when it was there.</summary>
    internal bool Dismiss()
    {
        if (!_open)
        {
            return false;
        }

        _open = false;
        Hide();
        return true;
    }

    private void Fit()
    {
        Left = 0;
        Top = 0;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;
    }

    private void Place()
    {
        _placing = true;
        try
        {
            _ = DesktopLevelWindow.PlaceAboveDesktop(_handle);
        }
        finally
        {
            _placing = false;
        }
    }

    private nint WndProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == WmWindowPosChanging && !_placing)
        {
            DesktopLevelWindow.KeepZOrder(lParam);
        }
        else if (message == WmDisplayChange && _open)
        {
            // The profile changes the resolution during the session: cover the new size. The crash guard hears of an error.
            _ = Dispatcher.BeginInvoke(Fit);
        }

        return 0;
    }
}
