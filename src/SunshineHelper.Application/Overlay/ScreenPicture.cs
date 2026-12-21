namespace SunshineHelper.Application.Overlay;

/// <summary>
/// A picture of the main screen, taken once the game is frozen, which the overlay window shows under its veil (PV2,
/// D-OVERLAY-PAUSA-QUADROS, switch <c>overlay.coverGame</c>). The session only passes it on: what the picture is made of
/// belongs to the window that draws it.
/// </summary>
/// <param name="Image">The picture as the window draws it.</param>
/// <param name="Width">Its width in pixels.</param>
/// <param name="Height">Its height in pixels.</param>
/// <param name="SeenWidth">The width of the screen as the app sees it, in its own scale; 0 when not known.</param>
/// <param name="SeenHeight">The height of the screen as the app sees it; 0 when not known.</param>
public sealed record ScreenPicture(object Image, int Width, int Height, int SeenWidth = 0, int SeenHeight = 0)
{
    /// <summary>The sizes for the log (D-OVERLAY-FOTO-ZOOM): a picture smaller than the screen shows as a zoom.</summary>
    public string Describe()
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        string size = string.Create(culture, $"{Width}x{Height}");
        return SeenWidth > 0 ? size + string.Create(culture, $" (the app sees the screen as {SeenWidth}x{SeenHeight})") : size;
    }
}
