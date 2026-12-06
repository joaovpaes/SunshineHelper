using SunshineHelper.Application.Channel;

namespace SunshineHelper.Application.Features;

/// <summary><see cref="IFeatureFlags"/> over the settings in use (<see cref="ICurrentSettingsProvider"/>).</summary>
public sealed class FeatureFlags(ICurrentSettingsProvider settings) : IFeatureFlags
{
    public bool IsEnabled(string key) => settings.Current.Features.IsEnabled(key);
}
