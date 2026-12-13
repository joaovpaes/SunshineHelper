using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Shapes;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;
using ListBox = System.Windows.Controls.ListBox;
using Path = System.Windows.Shapes.Path;

namespace SunshineHelper.App;

/// <summary>The "Curtain card" tab of the profile editor (protótipo, tela 12): an icon over a colour, or a picture of the
/// user's own.</summary>
public partial class MainWindow
{
    /// <summary>One choice per icon and per colour; built once, the first time a form is filled.</summary>
    private void BuildCardChoices()
    {
        if (CardIconBox.Items.Count > 0)
        {
            return;
        }

        foreach (string iconId in ProfileCurtainSettings.IconIds)
        {
            var icon = new Path();
            icon.SetResourceReference(Path.DataProperty, CurtainCardView.IconKey(iconId));
            var item = CardChoice(CardIconBox, iconId, "Profiles.Card.Icon." + iconId);
            icon.SetBinding(Shape.FillProperty, new System.Windows.Data.Binding(nameof(item.Foreground)) { Source = item });
            var canvas = new Canvas { Width = (double)FindResource("Size.Icon"), Height = (double)FindResource("Size.Icon") };
            canvas.Children.Add(icon);
            item.Content = canvas;
        }

        for (int colorId = 1; colorId <= CurtainCardStyle.ColorCount; colorId++)
        {
            string number = colorId.ToString(CultureInfo.InvariantCulture);
            var swatch = new Border
            {
                Width = (double)FindResource("Size.Icon"),
                Height = (double)FindResource("Size.Icon"),
                CornerRadius = (CornerRadius)FindResource("Radius.Large"),
            };
            swatch.SetResourceReference(Border.BackgroundProperty, "Brush.Card" + number);
            CardChoice(CardColorBox, number, "Profiles.Card.Color." + number).Content = swatch;
        }
    }

    private static ListBoxItem CardChoice(ListBox box, string tag, string nameKey)
    {
        var item = new ListBoxItem { Tag = tag };
        item.SetResourceReference(AutomationProperties.NameProperty, nameKey);
        item.SetResourceReference(ToolTipProperty, nameKey);
        box.Items.Add(item);
        return item;
    }

    private void ShowCardFields()
    {
        BuildCardChoices();
        bool image = _card.Kind == CurtainCardKind.Image;
        bool picture = image && _host.CardImage(_card) is not null;
        SelectTag(CardKindBox, _card.Kind.ToString());
        SelectTag(CardIconBox, _card.IconId);
        SelectTag(CardColorBox, _card.ColorId.ToString(CultureInfo.InvariantCulture));
        CardIconRow.Visibility = image ? Visibility.Collapsed : Visibility.Visible;
        CardColorRow.Visibility = image ? Visibility.Collapsed : Visibility.Visible;
        CardImageRow.Visibility = image ? Visibility.Visible : Visibility.Collapsed;
        ShowCard(CardImageThumb, _card, string.Empty);
        CardImageName.SetResourceReference(TextBlock.TextProperty, picture ? "Profiles.Card.Kind.Image" : "Profiles.Card.Image.None");
        RemoveCardImageButton.Visibility = picture ? Visibility.Visible : Visibility.Collapsed;
        CardImageError.Visibility = Visibility.Collapsed;
    }

    private void OnCardChoiceChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loadingProfiles || TagOf((ListBox)sender) is not { } tag)
        {
            return;
        }

        SetCard(ReferenceEquals(sender, CardKindBox) ? _card with { Kind = Enum.Parse<CurtainCardKind>(tag) }
            : ReferenceEquals(sender, CardIconBox) ? _card with { IconId = tag }
            : _card with { ColorId = int.Parse(tag, CultureInfo.InvariantCulture) });
    }

    private void SetCard(ProfileCurtainSettings card)
    {
        if (card == _card)
        {
            return;
        }

        _card = card;
        ShowCardFields();
        UpdateEditorState();
    }

    private void OnChooseCardImage(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "PNG, JPG, WebP|*.png;*.jpg;*.jpeg;*.webp" };
        if (dialog.ShowDialog(this) == true)
        {
            ChooseCardImage(dialog.FileName);
        }
    }

    /// <summary>Copies the picture and puts it on the card; the profile changes only on "Save".</summary>
    internal void ChooseCardImage(string path)
    {
        if (_host.ImportCardImage(path) is not { } file)
        {
            CardImageError.Visibility = Visibility.Visible;
            return;
        }

        SetCard(_card with { Kind = CurtainCardKind.Image, ImageFile = file });
        CardImageError.Visibility = Visibility.Collapsed;
    }

    private void OnRemoveCardImage(object sender, RoutedEventArgs e) => SetCard(_card with { ImageFile = null });
}
