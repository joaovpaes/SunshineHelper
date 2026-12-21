using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Path = System.Windows.Shapes.Path;
using UserControl = System.Windows.Controls.UserControl;

namespace SunshineHelper.App;

/// <summary>Draws one card of the curtain; who is on it is decided by whoever shows it.</summary>
public partial class CurtainCardView : UserControl
{
    public CurtainCardView() => InitializeComponent();

    /// <summary>The theme's drawing for one of the profile's card icons.</summary>
    internal static string IconKey(string? iconId) => iconId switch
    {
        "phone" => "Icon.Phone",
        "laptop" => "Icon.Laptop",
        "pc" => "Icon.DesktopTower",
        "controller" => "Icon.Controller",
        "monitor" => "Icon.Stick", // The saved id stays: an older version refuses a settings file with an unknown icon.
        _ => "Icon.Tv",
    };

    /// <summary>The card of a device: the chosen picture, or the icon over the colour.</summary>
    internal void ShowDevice(string iconId, int colorId, string? imagePath, string title)
    {
        BitmapImage? picture = Load(imagePath);
        Draw(picture, title, colorId);
        CoverIcon.Visibility = picture is null ? Visibility.Visible : Visibility.Collapsed;
        CoverIconPath.SetResourceReference(Path.DataProperty, IconKey(iconId));
        CoverInitials.Visibility = Visibility.Collapsed;
    }

    /// <summary>The card of a game: the cover, the program's icon or the initials, over a colour.</summary>
    internal void ShowGame(string? imagePath, bool programIcon, string initials, int colorId, string title)
    {
        BitmapImage? picture = Load(imagePath);
        Draw(programIcon ? null : picture, title, colorId);
        CoverIcon.Visibility = Visibility.Collapsed;
        CoverProgram.Source = programIcon ? picture : null;
        CoverInitials.Visibility = picture is null ? Visibility.Visible : Visibility.Collapsed;
        CoverInitials.Text = initials;
    }

    private void Draw(BitmapImage? picture, string title, int colorId)
    {
        CoverPicture.Background = picture is null ? null : new ImageBrush(picture) { Stretch = Stretch.UniformToFill };
        CoverProgram.Source = null;
        CoverTitle.Text = title;
        Cover.SetResourceReference(Border.BackgroundProperty, "Brush.Card" + colorId.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>A copy of the cache, read whole so the file is not held; null draws the card without a picture.</summary>
    private static BitmapImage? Load(string? path)
    {
        if (path is null)
        {
            return null;
        }

        try
        {
            var picture = new BitmapImage();
            picture.BeginInit();
            picture.CacheOption = BitmapCacheOption.OnLoad;
            picture.UriSource = new Uri(path);
            picture.EndInit();
            picture.Freeze();
            return picture;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or FormatException or ArgumentException)
        {
            return null;
        }
    }
}
