using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Infrastructure.Transitions;

namespace SunshineHelper.App;

/// <summary>The label at the bottom of the screen while the curtain is pulled back (E23d, screen 39 of the prototype).</summary>
public partial class CurtainRetractedWindow : Window
{
    /// <summary>The height of the screen as the prototype draws it, like <see cref="CurtainWindow"/>.</summary>
    private const double DesignHeight = 697;

    public CurtainRetractedWindow()
    {
        InitializeComponent();
        Before.Text = Text("Curtain.Retracted");
        After.Text = Text("Curtain.Retracted.Back");
        ControllerGlyphs.Show(Key, [GamepadButtons.A], _ => Text("Button.A"), compact: true);

        ScaleTo(SystemParameters.PrimaryScreenHeight);
        SizeChanged += (_, _) =>
        {
            double edge = ((Thickness)FindResource("Pad.CurtainRetractedEdge")).Bottom * SystemParameters.PrimaryScreenHeight / DesignHeight;
            Left = (SystemParameters.PrimaryScreenWidth - ActualWidth) / 2;
            Top = SystemParameters.PrimaryScreenHeight - ActualHeight - edge;
        };
    }

    /// <summary>Scales the design to a screen <paramref name="height"/> high.</summary>
    internal void ScaleTo(double height)
    {
        double scale = height / DesignHeight;
        Label.LayoutTransform = new ScaleTransform(scale, scale);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        ClickThroughWindow.Apply(new WindowInteropHelper(this).Handle);
    }

    private string Text(string key) => TryFindResource(key) as string ?? key;
}
