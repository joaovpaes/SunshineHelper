using System.Windows.Threading;

namespace SunshineHelper.App.Services;

/// <summary>
/// The timer of everything shown during a stream: the overlay, the curtain, the alert of closing a game and the card of the
/// controller (D-OVERLAY-TRANCO-PLAYNITE). A <see cref="DispatcherTimer"/> made with no priority has the "background" one, and
/// WPF holds that one back for as long as Windows says that the thread has something waiting. Over Playnite this lasted up to
/// 1 s with the thread doing nothing: the overlay stopped reading the controller. At the priority of the input a tick waits
/// only for what is drawn.
/// </summary>
internal static class StreamTimer
{
    /// <summary>A timer of this thread, stopped, that ticks every <paramref name="interval"/>.</summary>
    public static DispatcherTimer Every(TimeSpan interval) => new(DispatcherPriority.Input) { Interval = interval };
}
