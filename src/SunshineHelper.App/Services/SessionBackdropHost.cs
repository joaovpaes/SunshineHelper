using System.Windows.Threading;
using SunshineHelper.Application.Transitions;

namespace SunshineHelper.App.Services;

/// <summary>
/// The session backdrop in the app (E25b): <see cref="SessionBackdropModule"/> asks from the session's thread, and the
/// window lives on the interface thread. The window is made the first time and kept; it costs nothing while hidden (P13).
/// </summary>
internal sealed class SessionBackdropHost : ISessionBackdrop, IDisposable
{
    private readonly Dispatcher _dispatcher;
    private BackdropWindow? _window;

    public SessionBackdropHost(Dispatcher dispatcher) => _dispatcher = dispatcher;

    public Task ShowAsync(CancellationToken cancellationToken) =>
        _dispatcher.InvokeAsync(() => (_window ??= new BackdropWindow()).Open(), DispatcherPriority.Normal, cancellationToken).Task;

    public Task<bool> HideAsync(CancellationToken cancellationToken) =>
        _dispatcher.InvokeAsync(() => _window?.Dismiss() == true, DispatcherPriority.Normal, cancellationToken).Task;

    /// <summary>The app is exiting: the window goes with it.</summary>
    public void Dispose()
    {
        _window?.Close();
        _window = null;
    }
}
