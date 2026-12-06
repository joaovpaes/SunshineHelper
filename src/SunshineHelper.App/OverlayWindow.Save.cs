using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.App;

/// <summary>The question of "Save to profile" on the Adjust screen
/// (docs/adr/0023-salvar-no-perfil-pelo-overlay.md): the profile and each change, from what the
/// profile has to what it gets. Only A Confirm and B Cancel.</summary>
public partial class OverlayWindow
{
    private bool RenderSaveConfirm(OverlayModel model)
    {
        if (model.Screen != OverlayScreen.Adjust || model.Adjust is not { SavePlan: { } plan })
        {
            return false;
        }

        var hints = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        hints.Children.Add(Hint("A", _ok, Text("Overlay.Confirm.Confirm")));
        hints.Children.Add(Hint("B", _danger, Text("Overlay.Confirm.Cancel")));

        var card = new StackPanel();
        card.Children.Add(Block(Fill("Overlay.Adjust.Save.Title", plan.Profile.Name), 28, _text, bold: true));

        var changes = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        if (plan.ResolutionChange is { } resolution)
        {
            changes.Children.Add(ChangeLine("Overlay.Adjust.Resolution", ValueText(resolution.From, ResolutionText), ValueText(resolution.To, ResolutionText)));
        }

        if (plan.HdrChange is { } hdr)
        {
            changes.Children.Add(ChangeLine("Overlay.Adjust.Hdr", ValueText(hdr.From, value => HdrText(value)), ValueText(hdr.To, value => HdrText(value))));
        }

        if (plan.FpsChange is { } fps)
        {
            changes.Children.Add(ChangeLine("Overlay.Adjust.Fps", ValueText(fps.From, value => FpsText(value)), ValueText(fps.To, value => FpsText(value))));
        }

        card.Children.Add(changes);

        if (plan.FpsNoLimitSkipped)
        {
            card.Children.Add(Block(Text("Overlay.Adjust.Save.NoLimitSkipped"), 17, _warn, margin: new Thickness(0, 8, 0, 0)));
        }

        card.Children.Add(Block(Text("Overlay.Adjust.Save.Text"), 19, _dim, margin: new Thickness(0, 8, 0, 0)));
        card.Children.Add(hints);
        ConfirmCard.Child = card;
        ConfirmLayer.Visibility = Visibility.Visible;
        return true;
    }

    private TextBlock ChangeLine(string labelKey, string from, string to)
    {
        string line = Text("Overlay.Adjust.Save.Change")
            .Replace("{0}", Text(labelKey), StringComparison.Ordinal)
            .Replace("{1}", from, StringComparison.Ordinal)
            .Replace("{2}", to, StringComparison.Ordinal);
        return Block(line, 22, _text, margin: new Thickness(0, 2, 0, 2));
    }

    /// <summary>What a profile setting says, in words: follows the device, is left alone, or the value.</summary>
    private string ValueText<T>(ProfileValue<T> value, Func<T?, string> fixedText) => value.Mode switch
    {
        ProfileValueMode.Fixed => fixedText(value.FixedValue),
        ProfileValueMode.FollowClient => Text("Overlay.Adjust.Save.Follow"),
        _ => Text("Overlay.Adjust.Save.Leave"),
    };
}
