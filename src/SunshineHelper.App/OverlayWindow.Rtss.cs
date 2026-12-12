using System.Windows.Controls;
using SunshineHelper.Application.Controller;

namespace SunshineHelper.App;

/// <summary>The "RTSS is closed" row of the home screen (E27b): the warning tint, and no "soon" badge
/// when it cannot be chosen.</summary>
public partial class OverlayWindow
{
    private Border BuildRtssRow(OverlayModel model)
    {
        bool canOpen = model.IsAvailable(OverlayItem.OpenRtss);

        var texts = new StackPanel();
        texts.Children.Add(Block(Text("Overlay.Item.OpenRtss"), FS.Item, _text, bold: true));
        texts.Children.Add(Block(Text(canOpen ? "Overlay.Item.OpenRtss.Description" : "Overlay.Rtss.NoTask"), FS.Body, _dim));

        Border row = RowCard(texts, model.Selected == OverlayItem.OpenRtss, available: true, "Icon.Warning");
        row.Background = TintOf(_warn);
        return row;
    }
}
