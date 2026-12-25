using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace SunshineHelper.App;

/// <summary>
/// The card of the desktop mode (CE5, docs/adr/0070-modo-desktop-para-corrigir-erros.md): what the mode is for and the way back.
/// With Moonlight's mouse mode on, the controller no longer reaches the PC, so its buttons take the click. It is never activated:
/// the window the person is fixing keeps the keyboard. At the bottom left, over the taskbar: at the top right it would cover the
/// buttons of the windows, and at the bottom right are Windows' notices.
/// </summary>
public partial class DesktopModeCardWindow : Window
{
    private const double BaseHeight = 1080;
    private const double EdgeMargin = 24;

    private const int WmMouseActivate = 0x0021;
    private const int MaNoActivate = 3;

    private readonly double _scale;

    public DesktopModeCardWindow()
    {
        InitializeComponent();
        const string Theme = "Dark";
        Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/SunshineHelper;component/Themes/Colors.{Theme}.xaml"),
        });

        // Designed for a 1080p-high screen; a smaller or bigger screen scales it.
        _scale = Math.Clamp(SystemParameters.PrimaryScreenHeight / BaseHeight, 0.6, 2.5);
        Card.LayoutTransform = new ScaleTransform(_scale, _scale);
        SizeChanged += (_, _) => Place();

        // The taskbar this session hid takes its space back a moment after the card shows.
        SystemParameters.StaticPropertyChanged += OnScreenChanged;
        Closed += (_, _) => SystemParameters.StaticPropertyChanged -= OnScreenChanged;

        Back.Click += (_, _) =>
        {
            Back.IsEnabled = false;
            BackChosen?.Invoke();
        };
        TaskManager.Click += (_, _) => TaskManagerChosen?.Invoke();
    }

    internal event Action? BackChosen;

    internal event Action? TaskManagerChosen;

    /// <summary>Windows did not open the Task Manager: the card says so in the place of its text.</summary>
    internal void SayTaskManagerFailed()
    {
        Message.SetResourceReference(System.Windows.Controls.TextBlock.TextProperty, "DesktopCard.TaskManager.Failed");
        Message.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "Brush.Warn");
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(WndProc);
    }

    private static nint WndProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        handled = message == WmMouseActivate;
        return handled ? MaNoActivate : 0;
    }

    private void OnScreenChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.WorkArea))
        {
            Place();
        }
    }

    private void Place()
    {
        Rect area = SystemParameters.WorkArea;
        Left = area.Left + (EdgeMargin * _scale);
        Top = area.Bottom - ActualHeight - (EdgeMargin * _scale);
    }
}
