using System.Globalization;
using System.Windows;
using System.Windows.Interop;
using SunshineHelper.Application.CloseGame;

namespace SunshineHelper.App;

/// <summary>
/// The alert shown at the top right while the close-game combo is held
/// (docs/adr/0016-fechar-jogo-pelo-controle.md): the game's name, a bar up to the hold time and,
/// afterwards, how the round ended. Same dark look as the overlay. It must not disturb the game,
/// so it is never activated (<c>ShowActivated="False"</c>) and the mouse does nothing to it: a
/// click neither gives it the focus (<c>WM_MOUSEACTIVATE</c> answers "do not activate") nor is
/// taken as a click on it (<c>WM_NCHITTEST</c> answers "transparent"). Drawn from a
/// <see cref="CloseGameAlertView"/>; the rules of what to show are in
/// <see cref="CloseGameAlertModel"/>.
/// </summary>
public partial class CloseGameAlertWindow : Window
{
    private const double BaseHeight = 1080;
    private const double BarWidth = 306;
    private const double EdgeMargin = 24;

    private const int WmNcHitTest = 0x0084;
    private const int WmMouseActivate = 0x0021;
    private const int MaNoActivate = 3;
    private const int HtTransparent = -1;

    private static readonly System.Windows.Media.SolidColorBrush _text = Rgb("#E8ECF4");
    private static readonly System.Windows.Media.SolidColorBrush _dim = Rgb("#98A2B5");
    private static readonly System.Windows.Media.SolidColorBrush _accent = Rgb("#5A97FF");
    private static readonly System.Windows.Media.SolidColorBrush _ok = Rgb("#3DDC97");
    private static readonly System.Windows.Media.SolidColorBrush _warn = Rgb("#FFB020");
    private static readonly System.Windows.Media.SolidColorBrush _danger = Rgb("#FF5C6C");

    private readonly double _scale;

    public CloseGameAlertWindow()
    {
        InitializeComponent();

        // Designed for a 1080p-high screen; a smaller or bigger screen scales it.
        _scale = Math.Clamp(SystemParameters.PrimaryScreenHeight / BaseHeight, 0.6, 2.5);
        Card.LayoutTransform = new System.Windows.Media.ScaleTransform(_scale, _scale);
        Top = EdgeMargin * _scale;
        SizeChanged += (_, _) => Left = SystemParameters.PrimaryScreenWidth - ActualWidth - (EdgeMargin * _scale);
    }

    /// <summary>Shows the window without activating it (a no-op if it is already open).</summary>
    internal void Open()
    {
        if (!IsVisible)
        {
            Show();
        }
    }

    /// <summary>Draws <paramref name="view"/>.</summary>
    internal void Render(CloseGameAlertView view)
    {
        string name = view.GameName ?? Text("CloseAlert.Game.Unknown");

        switch (view.Kind)
        {
            case CloseGameAlertKind.Holding:
                Set(Format("CloseAlert.Title.Holding", name), Text("CloseAlert.Hint.Holding"), _danger, view.Progress);
                break;
            case CloseGameAlertKind.Working:
                Set(Format("CloseAlert.Title.Working", name), Text("CloseAlert.Hint.Working"), _accent, 1);
                break;
            case CloseGameAlertKind.Cancelled:
                Set(Text("CloseAlert.Cancelled"), Format("CloseAlert.Cancelled.Hint", name), _dim, null);
                break;
            case CloseGameAlertKind.Result:
                RenderResult(view.Result, name, view.FromOverlay);
                break;
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        (PresentationSource.FromVisual(this) as HwndSource)?.AddHook(WndProc);
    }

    private static System.Windows.Media.SolidColorBrush Rgb(string hex)
    {
        var brush = (System.Windows.Media.SolidColorBrush)new System.Windows.Media.BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }

    private static nint WndProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        switch (message)
        {
            case WmMouseActivate:
                handled = true;
                return MaNoActivate;
            case WmNcHitTest:
                handled = true;
                return HtTransparent;
            default:
                return 0;
        }
    }

    private void RenderResult(CloseGameResult result, string name, bool fromOverlay)
    {
        switch (result)
        {
            case CloseGameResult.Closed:
                Set(Format("CloseAlert.Closed", name), null, _ok, null);
                break;
            case CloseGameResult.Forced:
                Set(Format("CloseAlert.Forced", name), null, _ok, null);
                break;
            case CloseGameResult.AwaitingConfirmation:
                Set(Format("CloseAlert.Awaiting", name), Text(fromOverlay ? "CloseAlert.Awaiting.Overlay.Hint" : "CloseAlert.Awaiting.Hint"), _warn, null);
                break;
            case CloseGameResult.Protected:
                Set(Format("CloseAlert.Protected", name), Text("CloseAlert.Protected.Hint"), _warn, null);
                break;
            case CloseGameResult.AmbiguousTarget:
                Set(Text("CloseAlert.Ambiguous"), Text("CloseAlert.Ambiguous.Hint"), _warn, null);
                break;
            case CloseGameResult.NoTarget:
                Set(Text("CloseAlert.NoTarget"), Text("CloseAlert.NoTarget.Hint"), _warn, null);
                break;
            case CloseGameResult.NoSession:
                Set(Text("CloseAlert.NoSession"), Text("CloseAlert.NoSession.Hint"), _warn, null);
                break;
            case CloseGameResult.Busy:
                Set(Text("CloseAlert.Busy"), Text("CloseAlert.Busy.Hint"), _warn, null);
                break;
            case CloseGameResult.ForceFailed:
                Set(Format("CloseAlert.ForceFailed", name), Text("CloseAlert.ForceFailed.Hint"), _danger, null);
                break;
            default:
                // Not inspectable or access denied: both mean "runs as administrator".
                Set(Format("CloseAlert.NoPermission", name), Text("CloseAlert.NoPermission.Hint"), _danger, null);
                break;
        }
    }

    /// <summary>Sets the three lines. A null <paramref name="progress"/> hides the bar.</summary>
    private void Set(string title, string? hint, System.Windows.Media.Brush color, double? progress)
    {
        TitleText.Text = title;
        TitleText.Foreground = progress is null ? color : _text;
        HintText.Text = hint ?? string.Empty;
        HintText.Visibility = hint is null ? Visibility.Collapsed : Visibility.Visible;

        BarTrack.Visibility = progress is null ? Visibility.Collapsed : Visibility.Visible;
        BarFill.Background = color;
        BarFill.Width = BarWidth * Math.Clamp(progress ?? 0, 0, 1);
    }

    private string Text(string key) => TryFindResource(key) as string ?? key;

    private string Format(string key, string name) => string.Format(CultureInfo.CurrentCulture, Text(key), name);
}
