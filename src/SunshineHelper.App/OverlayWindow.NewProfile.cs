using System.Windows.Controls;
using SunshineHelper.Application.Controller;

namespace SunshineHelper.App;

/// <summary>"Create profile" for a device that has none (I42, addendum of
/// docs/adr/0023-salvar-no-perfil-pelo-overlay.md): the last row of the Profiles tab and the question.</summary>
public partial class OverlayWindow
{
    private Border BuildNewProfileRow(string device, bool selected)
    {
        var texts = new StackPanel();
        texts.Children.Add(Block(Text("Overlay.NewProfile.Row"), FS.Item, _text));
        texts.Children.Add(Block(device, FS.Body, _dim));
        return RowCard(texts, selected, available: true, "Icon.Add");
    }

    private bool RenderNewProfileConfirm(OverlayModel model)
    {
        if (model.NewProfile is not { } plan)
        {
            return false;
        }

        var display = plan.Save.Profile.Display;
        var body = new StackPanel { Margin = Mar(0, 8, 0, 0) };
        body.Children.Add(ValueLine("Overlay.Adjust.Resolution", ValueText(display.Resolution, ResolutionText)));
        body.Children.Add(ValueLine("Overlay.Adjust.Hdr", ValueText(display.Hdr, value => HdrText(value))));
        body.Children.Add(ValueLine("Overlay.Adjust.Fps", ValueText(display.FpsLimit, value => FpsText(value))));
        if (plan.Save.FpsNoLimitSkipped)
        {
            body.Children.Add(Block(Text("Overlay.Adjust.Save.NoLimitSkipped"), FS.Body, _warn, margin: Mar(0, 8, 0, 0)));
        }

        ShowConfirm(
            "Icon.Add",
            Br("Brush.InfoTint"),
            _info,
            Fill("Overlay.NewProfile.Title", plan.Save.Profile.Name),
            plan.BaseName is { } kept ? Fill("Overlay.NewProfile.TextWithBase", kept) : Text("Overlay.NewProfile.Text"),
            body,
            Text("Overlay.NewProfile.Confirm"),
            Text("Overlay.Confirm.Cancel"));
        return true;
    }

    private TextBlock ValueLine(string labelKey, string value) =>
        Block(Text(labelKey) + ": " + value, FS.Item, _text, margin: Mar(0, 2, 0, 2));
}
