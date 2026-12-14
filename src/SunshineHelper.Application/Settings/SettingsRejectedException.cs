namespace SunshineHelper.Application.Settings;

/// <summary>A change to the settings that the validator refused, so nothing was saved. The
/// message is technical and goes to the log.</summary>
public sealed class SettingsRejectedException : InvalidOperationException
{
    public SettingsRejectedException()
    {
    }

    public SettingsRejectedException(string message)
        : base(message)
    {
    }

    public SettingsRejectedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
