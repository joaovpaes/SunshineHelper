using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;

namespace SunshineHelper.App;

/// <summary>The "Settings and features" tab (I41b): the values of the screen and, below them, what can be turned on and
/// off.</summary>
public partial class OverlayWindow
{
    private void RenderAdjust(AdjustModel adjust, OverlayModel model, OverlayView view)
    {
        AddHeader(Text("Overlay.Adjust.Title"), view);

        bool hasFeatures = adjust.Has(AdjustField.RtssOsd) || adjust.Has(AdjustField.Mouse);
        if (hasFeatures)
        {
            AddPartTitle("Overlay.Adjust.Screen");
        }

        AddAdjustRow(adjust, AdjustField.Resolution, "Overlay.Adjust.Resolution", ResolutionText(adjust.PendingResolution));
        AddAdjustRow(adjust, AdjustField.Hdr, "Overlay.Adjust.Hdr", HdrText(adjust.PendingHdr));
        AddAdjustRow(adjust, AdjustField.FpsLimit, "Overlay.Adjust.Fps", FpsText(adjust.PendingFpsLimit));

        if (hasFeatures)
        {
            AddPartTitle("Overlay.Adjust.Features");
        }

        if (adjust.Has(AdjustField.RtssOsd))
        {
            bool? osd = model.RtssOsd;
            string state = !adjust.IsAvailable(AdjustField.RtssOsd) || osd is null ? "Overlay.RtssOsd.Closed" : osd.Value ? "Overlay.RtssOsd.On" : "Overlay.RtssOsd.Off";
            AddFeatureRow(adjust, AdjustField.RtssOsd, "Overlay.Item.RtssOsd", state, osd == true, "Icon.Gauge");
        }

        if (adjust.Has(AdjustField.Mouse))
        {
            bool? hidden = model.CursorHidden;
            string state = !adjust.IsAvailable(AdjustField.Mouse) || hidden is null ? "Overlay.Mouse.Unavailable" : hidden.Value ? "Overlay.Mouse.HiddenState" : "Overlay.Mouse.ShownState";
            AddFeatureRow(adjust, AdjustField.Mouse, "Overlay.Item.Mouse", state, hidden == true, "Icon.Cursor");
        }

        AddNote(view);

        var hints = Hints();
        if (!view.Busy && AdjustModel.IsFeature(adjust.Selected))
        {
            string action = adjust.Selected == AdjustField.Mouse
                ? (model.CursorHidden == true ? "Overlay.Hint.Show" : "Overlay.Hint.Hide")
                : (model.RtssOsd == true ? "Overlay.Hint.TurnOff" : "Overlay.Hint.TurnOn");
            hints.Children.Add(Hint("A", _ok, Text(action)));
            hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Back")));
        }
        else if (!view.Busy)
        {
            hints.Children.Add(Hint("✚", _dim, Text("Overlay.Hint.Change")));
            if (adjust.HasPending)
            {
                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.Apply")));
            }

            hints.Children.Add(Hint("Y", _warn, Text("Overlay.Hint.BackToProfile")));

            // X is dimmed while it cannot work; pressing it says why.
            var save = Hint("X", _info, Text(adjust.CreatesProfile ? "Overlay.Hint.CreateProfile" : "Overlay.Hint.SaveProfile"));
            if (adjust.SaveBlock != AdjustSaveBlock.None)
            {
                save.Opacity = 0.35;
            }

            hints.Children.Add(save);
            hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Back")));
        }

        SetFooter(hints);
    }

    /// <summary>The name of a part of the "Settings and features" tab, above its rows.</summary>
    private void AddPartTitle(string key) =>
        PanelHost.Children.Add(Block(Text(key), FS.Body, _dim, bold: true, margin: Mar(24, 8, 24, 8)));

    private void AddAdjustRow(AdjustModel adjust, AdjustField field, string labelKey, string valueText)
    {
        bool selected = adjust.Selected == field;
        bool pending = adjust.IsPending(field);

        var label = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        label.Children.Add(Block(Text(labelKey), FS.Item, _text));
        if (pending)
        {
            label.Children.Add(Badge(Text("Overlay.Adjust.Pending"), _warn, Mar(12, 0, 0, 0)));
        }

        var value = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        value.Children.Add(Arrow("‹", adjust.CanStep(field, -1)));
        var valueBlock = Block(valueText, FS.Item, pending ? _warn : _text, bold: true, margin: Mar(10, 0, 10, 0));
        valueBlock.SetResourceReference(MinWidthProperty, "Size.FieldValue");
        valueBlock.TextAlignment = TextAlignment.Center;
        valueBlock.VerticalAlignment = System.Windows.VerticalAlignment.Center;
        value.Children.Add(valueBlock);
        value.Children.Add(Arrow("›", adjust.CanStep(field, 1)));

        var content = new DockPanel();
        DockPanel.SetDock(value, Dock.Right);
        content.Children.Add(value);
        content.Children.Add(label);

        PanelHost.Children.Add(RowCard(content, selected, available: true, field switch
        {
            AdjustField.Resolution => "Icon.Monitor",
            AdjustField.Hdr => "Icon.HalfCircle",
            _ => "Icon.Gauge",
        }));
    }

    /// <summary>A row of the Resources part (I41b): the name, and how it is now on the right, where the value of a
    /// Screen row goes; greyed out while nothing would undo the change.</summary>
    private void AddFeatureRow(AdjustModel adjust, AdjustField field, string labelKey, string stateKey, bool lit, string icon)
    {
        bool available = adjust.IsAvailable(field);
        var badge = Badge(Text(stateKey), lit && available ? _ok : _dim, new Thickness(0));
        badge.VerticalAlignment = System.Windows.VerticalAlignment.Center;

        var content = new DockPanel();
        DockPanel.SetDock(badge, Dock.Right);
        content.Children.Add(badge);
        content.Children.Add(Block(Text(labelKey), FS.Item, _text));

        PanelHost.Children.Add(RowCard(content, adjust.Selected == field, available, icon));
    }

    private string ResolutionText(Domain.Settings.Resolution? resolution) => resolution is null
        ? Text("Overlay.Adjust.Original")
        : string.Create(CultureInfo.InvariantCulture, $"{resolution.Width}×{resolution.Height}");

    private string HdrText(bool? hdr) => hdr switch
    {
        true => Text("Overlay.Adjust.On"),
        false => Text("Overlay.Adjust.Off"),
        _ => Text("Overlay.Adjust.Original"),
    };

    private string FpsText(int? limit) => limit switch
    {
        null => Text("Overlay.Adjust.Original"),
        0 => Text("Overlay.Adjust.NoLimit"),
        { } cap => Fill("Overlay.Adjust.FpsValue", cap.ToString(CultureInfo.InvariantCulture)),
    };
}
