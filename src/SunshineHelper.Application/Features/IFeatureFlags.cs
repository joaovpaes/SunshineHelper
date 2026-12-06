namespace SunshineHelper.Application.Features;

/// <summary>Asks whether a release switch is on (PC3). Always answers from the settings in use
/// right now, so turning a switch on or off takes effect without restarting the app. Never read
/// settings.json directly to decide this.</summary>
public interface IFeatureFlags
{
    bool IsEnabled(string key);
}
