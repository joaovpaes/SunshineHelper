namespace SunshineHelper.Application.Overlay;

/// <summary>
/// A picture of the main screen, taken once the game is frozen, which the overlay window shows under its veil (PV2,
/// D-OVERLAY-PAUSA-QUADROS, switch <c>overlay.coverGame</c>). The session only passes it on: what the picture is made of
/// belongs to the window that draws it.
/// </summary>
/// <param name="Image">The picture as the window draws it.</param>
/// <param name="Width">Its width in pixels.</param>
/// <param name="Height">Its height in pixels.</param>
public sealed record ScreenPicture(object Image, int Width, int Height);
