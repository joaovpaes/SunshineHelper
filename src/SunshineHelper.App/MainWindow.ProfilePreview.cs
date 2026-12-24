using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.App;

/// <summary>The device's card outside the curtain (protótipo, telas 10 to 16): "how it looks" beside
/// the editor, the thumbnail of each profile and the chips that go with them.</summary>
public partial class MainWindow
{
    /// <summary>The card of the profile in the editor (a copy brings the original's).</summary>
    private ProfileCurtainSettings _card = new();

    private void ShowCard(CurtainCardView view, ProfileCurtainSettings curtain, string title) =>
        view.ShowDevice(curtain.IconId, curtain.ColorId, _host.CardImage(curtain), title);

    /// <summary>A card scaled down to <paramref name="widthKey"/>, without its title.</summary>
    private Viewbox CardThumbnail(ProfileCurtainSettings curtain, string widthKey)
    {
        var card = new CurtainCardView();
        ShowCard(card, curtain, string.Empty);
        return new Viewbox { Width = (double)FindResource(widthKey), Child = card };
    }

    /// <summary>Follows the fields as they are typed, saved or not.</summary>
    private void UpdatePreview()
    {
        var input = ReadProfileForm();
        string device = PreviewDevice(input);

        ShowCard(PreviewCard, input.Card, device);
        PreviewTitle.Text = string.Format(CultureInfo.CurrentCulture, Text("Curtain.Connect.Title"), device);
        ShowChips(PreviewChips, input);
    }

    private string PreviewDevice(ProfileFormInput input)
    {
        var clients = ProfileForm.ParseClientNames(input.ClientNamesText);
        return clients.Count > 0 ? clients[0]
            : input.Name.Trim() is { Length: > 0 } name ? name
            : Text("Profiles.Preview.Device");
    }

    private void OnSeeCurtain(object sender, RoutedEventArgs e)
    {
        var window = CreateCurtainPreview();
        Action<string, ClientProfile, DesiredEnvironment> close = (_, _, _) => _host.Fire(Dispatcher.InvokeAsync(window.Dismiss).Task, "ui", "close the curtain preview");

        // A stream connecting now must not find the preview over the screen.
        _host.StreamStarting += close;
        window.Closed += (_, _) => _host.StreamStarting -= close;
        window.Open();
    }

    /// <summary>The full-screen curtain of the profile in the editor, not yet shown.</summary>
    internal CurtainWindow CreateCurtainPreview()
    {
        var input = ReadProfileForm();
        var window = new CurtainWindow { IsPreview = true };
        window.Render(CurtainPreview.Connect(input, PreviewDevice(input), _host.CardImage(input.Card)));
        return window;
    }

    /// <summary>One chip per value the profile sets, written as typed (a wrong value shows too).</summary>
    private void ShowChips(System.Windows.Controls.Panel panel, ProfileFormInput input)
    {
        panel.Children.Clear();

        string? resolution = input.ResolutionMode switch
        {
            ProfileValueMode.Fixed => ProfileForm.TryParseResolution(input.ResolutionText, out var fixedSize)
                ? ResolutionLabel.ForChip(fixedSize)
                : input.ResolutionText.Trim(),
            ProfileValueMode.FollowClient => Text("Profiles.Chip.Resolution.Follow"),
            _ => null,
        };
        AddChip(panel, resolution);

        string? hdr = input.HdrMode switch
        {
            ProfileValueMode.Fixed => input.HdrOn ? "HDR" : "SDR",
            ProfileValueMode.FollowClient => Text("Profiles.Chip.Hdr.Follow"),
            _ => null,
        };
        AddChip(panel, hdr, highlight: hdr == "HDR");

        string? fps = input.FpsMode switch
        {
            ProfileValueMode.Fixed => input.FpsText.Trim() is { Length: > 0 } typed ? typed + " FPS" : null,
            ProfileValueMode.FollowClient => Text("Profiles.Chip.Fps.Follow"),
            _ => null,
        };
        AddChip(panel, fps);
    }

    private void AddChip(System.Windows.Controls.Panel panel, string? text, bool highlight = false)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        var chip = new Border
        {
            Style = (Style)FindResource(highlight ? "Chip.Info" : "Chip"),
            Child = new TextBlock { Style = (Style)FindResource(highlight ? "Text.Chip.Info" : "Text.Chip"), Text = text },
        };
        chip.SetResourceReference(MarginProperty, "Space.Chip.Wrap");
        panel.Children.Add(chip);
    }
}
