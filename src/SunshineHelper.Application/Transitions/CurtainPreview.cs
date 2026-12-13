using System.Globalization;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.Transitions;

/// <summary>
/// "See the curtain" in the profile editor (E18t-2b, screen 12 of the prototype): the connection curtain as the editor's fields
/// describe it, saved or not. Only values the profile fixes have a line: what follows the client is only known when it connects.
/// </summary>
public static class CurtainPreview
{
    public static CurtainView Connect(ProfileFormInput input, string device, string? imagePath)
    {
        ArgumentNullException.ThrowIfNull(input);

        var desired = new DesiredEnvironment
        {
            Resolution = input.ResolutionMode == ProfileValueMode.Fixed && ProfileForm.TryParseResolution(input.ResolutionText, out var size)
                ? size
                : null,
            Hdr = input.HdrMode == ProfileValueMode.Fixed ? input.HdrOn : null,
            FpsLimit = input.FpsMode == ProfileValueMode.Fixed
                && int.TryParse(input.FpsText.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int fps)
                && fps is >= 1 and <= ProfileForm.MaxFps
                    ? fps
                    : null,
        };

        return new CurtainView(
            CurtainKind.Connect,
            device,
            input.Name.Trim() is { Length: > 0 } name ? name : device,
            Game: null,
            Source: null,
            CurtainConnectSteps.For(desired, applied: true),
            Card: new(input.Card.IconId, input.Card.ColorId, imagePath));
    }
}
