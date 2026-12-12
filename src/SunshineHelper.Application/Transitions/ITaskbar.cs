namespace SunshineHelper.Application.Transitions;

/// <summary>The Windows taskbar's "automatically hide" option, as <see cref="HideTaskbarModule"/> needs it (E25a).</summary>
public interface ITaskbar
{
    /// <summary>True when the taskbar hides by itself; null when there is no taskbar to ask (Explorer not running).</summary>
    bool? IsAutoHide();

    /// <summary>Turns "automatically hide" on or off; false when Windows did not take it.</summary>
    bool SetAutoHide(bool hide);
}
