using System.Windows.Threading;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.App.Services;

/// <summary>
/// The curtain in the app (E23c, docs/adr/0034-transicoes-sem-windows.md): draws what <see cref="CurtainService"/> decides
/// in <see cref="CurtainWindow"/> and hears the events of the stream, of closing a game and of Playnite. The window is made
/// the first time and kept; the timer only runs while the curtain is up (P13).
/// </summary>
internal sealed class CurtainHost : ICurtainSurface, IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly Action _noticeTimeout;
    private readonly DispatcherTimer _timer = new() { Interval = CurtainService.ReadInterval };
    private readonly CurtainService _service;
    private readonly IDisposable _watch;
    private CurtainWindow? _window;

    public CurtainHost(AppHost host, Dispatcher dispatcher, Action noticeTimeout)
    {
        _dispatcher = dispatcher;
        _noticeTimeout = noticeTimeout;
        _service = host.CreateCurtain(this, out var notices);
        _timer.Tick += (_, _) => Run(service => service.Tick());

        host.StreamStarting += (device, profile, desired) => Post(service => service.StreamStarting(device, profile, desired));
        host.StreamApplied += ok => Post(service => service.StreamApplied(ok));
        host.StreamEnded += () => Post(service => service.StreamEnded());
        if (host.CloseGame is { } closeGame)
        {
            // Waits for the curtain: the game must not be asked to close before it is up.
            closeGame.Closing += process => _dispatcher.Invoke(() => Run(service => service.CloseStarted(host.GameNames.Display(process))));
            closeGame.Closed += gone => Post(service => service.CloseSettled(gone));
        }

        _watch = notices.Watch(() => Post(service => service.NoticeChanged()));
    }

    public void Show(CurtainView view)
    {
        _window ??= new CurtainWindow();
        _window.Render(view);
        _window.Open(atOnce: view.Kind == CurtainKind.Close);
    }

    public void Update(CurtainView view) => _window?.Render(view);

    public void Hide() => _window?.Dismiss();

    public void NoticeTimeout() => _noticeTimeout();

    /// <summary>The app is exiting.</summary>
    public void Dispose()
    {
        _watch.Dispose();
        _timer.Stop();
        _window?.Close();
        _window = null;
    }

    private void Post(Action<CurtainService> call) => _dispatcher.InvokeAsync(() => Run(call));

    private void Run(Action<CurtainService> call)
    {
        call(_service);
        if (_service.IsActive)
        {
            _timer.Start();
        }
        else
        {
            _timer.Stop();
        }
    }
}
