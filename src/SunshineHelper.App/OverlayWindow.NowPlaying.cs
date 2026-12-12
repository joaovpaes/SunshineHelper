using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using SunshineHelper.Application.Overlay;

namespace SunshineHelper.App;

/// <summary>The card of the open game on the home screen (E27a). It is only information: the
/// controller does not move onto it.</summary>
public partial class OverlayWindow
{
    /// <summary>Marks the card (the tests find it by it).</summary>
    internal const string NowPlayingTag = "overlay-now-playing";

    private void AddNowPlaying(OverlayNowPlaying? now)
    {
        if (now is null)
        {
            return;
        }

        var texts = new StackPanel { VerticalAlignment = System.Windows.VerticalAlignment.Center };
        var content = new DockPanel();
        if (now.Game is { } game)
        {
            var cover = Cover(game.ImagePath);
            DockPanel.SetDock(cover, Dock.Left);
            content.Children.Add(cover);

            texts.Children.Add(Block(game.Name, FS.Item, _text, bold: true));
            if (game.Source.Length > 0)
            {
                texts.Children.Add(Block(game.Source, FS.Body, _dim));
            }

            if (now.Streaming is { } time)
            {
                texts.Children.Add(Block(Fill("Overlay.Now.Streaming", Duration(time)), FS.Body, _dim));
            }
        }
        else if (now.Streaming is { } time)
        {
            texts.Children.Add(Block(Fill("Overlay.Now.NoGameStreaming", Duration(time)), FS.Body, _dim));
        }

        content.Children.Add(texts);

        PanelHost.Children.Add(new Border
        {
            Tag = NowPlayingTag,
            Margin = Mar(24, 0, 24, 24),
            Padding = Mar(16, 16, 16, 16),
            CornerRadius = Rad("Radius.Medium"),
            BorderBrush = _line,
            BorderThickness = (Thickness)FindResource("Line.Thickness"),
            Child = content,
        });
    }

    /// <summary>The cover (or the game's icon) from the cache, or a plain tile when there is none.</summary>
    private Border Cover(string? path)
    {
        var tile = new Border { Background = _raised, CornerRadius = Rad("Radius.Small"), Margin = Mar(0, 0, 16, 0) };
        tile.SetResourceReference(WidthProperty, "Size.NowCoverWidth");
        tile.SetResourceReference(HeightProperty, "Size.NowCoverHeight");

        if (LoadPicture(path) is { } picture)
        {
            tile.Child = new System.Windows.Controls.Image { Source = picture, Stretch = System.Windows.Media.Stretch.Uniform };
        }
        else
        {
            tile.Child = Glyph("Icon.Controller", _dim, "Size.NavIcon");
        }

        return tile;
    }

    private static BitmapImage? LoadPicture(string? path)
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
            picture.DecodePixelHeight = 192;
            picture.EndInit();
            picture.Freeze();
            return picture;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException
            or InvalidOperationException or UriFormatException)
        {
            return null;
        }
    }

    private string Duration(TimeSpan time)
    {
        int minutes = Math.Max(0, (int)time.TotalMinutes);
        string rest = (minutes % 60).ToString(CultureInfo.CurrentCulture);
        return minutes < 60
            ? Fill("Overlay.Now.Minutes", rest)
            : Text("Overlay.Now.Hours")
                .Replace("{0}", (minutes / 60).ToString(CultureInfo.CurrentCulture), StringComparison.Ordinal)
                .Replace("{1}", rest, StringComparison.Ordinal);
    }
}
