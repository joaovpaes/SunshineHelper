using System.Globalization;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Transitions;

/// <summary>The lines of the connection curtain (screen 35 of the prototype), for the real one and its preview.</summary>
internal static class CurtainConnectSteps
{
    /// <summary><paramref name="applied"/>: the profile is on the screen and Playnite is coming up.</summary>
    internal static List<CurtainStepView> For(DesiredEnvironment desired, bool applied)
    {
        CurtainStepState state = applied ? CurtainStepState.Done : CurtainStepState.Running;
        List<CurtainStepView> steps = [];
        if (desired.Resolution is { } size)
        {
            steps.Add(new(CurtainStepText.Resolution, state, string.Create(CultureInfo.InvariantCulture, $"{size.Width} × {size.Height}")));
        }

        if (desired.Hdr is { } hdr)
        {
            steps.Add(new(hdr ? CurtainStepText.HdrOn : CurtainStepText.HdrOff, state));
        }

        if (desired.FpsLimit is { } fps)
        {
            steps.Add(new(CurtainStepText.FpsLimit, state, fps.ToString(CultureInfo.InvariantCulture)));
        }

        steps.Add(new(CurtainStepText.PlayniteFullScreen, applied ? CurtainStepState.Running : CurtainStepState.Pending));
        return steps;
    }
}
