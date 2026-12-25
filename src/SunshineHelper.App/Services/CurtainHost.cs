using System.Diagnostics;
using System.Windows.Threading;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.App.Services;

/// <summary>
/// The curtain in the app (E23c, docs/adr/0034-transicoes-sem-windows.md): draws what <see cref="CurtainService"/> decides
/// in <see cref="CurtainWindow"/> and hears the events of the stream, of closing a game and of Playnite. The window is made
/// the first time and kept; the timer only runs while the curtain is up, and the controller is only read while it asks
/// something (P13).
/// </summary>
internal sealed class CurtainHost : ICurtainSurface, IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly Action _noticeTimeout;
    private readonly DispatcherTimer _timer = StreamTimer.Every(CurtainService.ReadInterval);
    private readonly DispatcherTimer _padTimer = StreamTimer.Every(TimeSpan.FromMilliseconds(30));
    private readonly DispatcherTimer _raiseTimer = StreamTimer.Every(TimeSpan.FromMilliseconds(100));
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly AppHost _host;
    private readonly CurtainService _service;
    private readonly IDisposable _watch;
    private CurtainWindow? _window;
    private CurtainRetractedWindow? _retracted;
    private GamepadPoller? _pad;

    public CurtainHost(AppHost host, Dispatcher dispatcher, Action noticeTimeout)
    {
        _host = host;
        _dispatcher = dispatcher;
        _noticeTimeout = noticeTimeout;
        _service = host.CreateCurtain(this, action => Post(_ => action()), out var notices);
        _service.GameLeftAlone += process => host.FollowLeftGame(process);
        if (host.LeavingGame is { } leavingGame)
        {
            _service.GameAnswered += leavingGame.Answer;
        }

        _timer.Tick += (_, _) => Run(service => service.Tick());
        _raiseTimer.Tick += (_, _) => _window?.Raise();
        _padTimer.Tick += (_, _) => Run(service => service.Buttons(_pad!.Read(_clock.Elapsed)));

        host.StreamStarting += (device, profile, desired) => Post(service => service.StreamStarting(device, profile, desired));
        host.StreamApplied += ok => Post(service => service.StreamApplied(ok));
        host.StreamEnded += () => Post(service => service.StreamEnded());
        if (host.CloseGame is { } closeGame)
        {
            // Waits for the curtain: the game must not be asked to close before it is up.
            closeGame.Closing += process => _dispatcher.Invoke(() => Run(service => service.CloseStarted(host.GameNames.Display(process), process)));
            closeGame.Closed += result => Post(service => service.CloseSettled(
                result is CloseGameResult.Closed or CloseGameResult.Forced,
                stillClosing: result == CloseGameResult.AwaitingConfirmation));
        }

        if (host.EndSession is { } endSession)
        {
            // Waits for the curtain, for the same reason.
            endSession.StageChanged += stage => _dispatcher.Invoke(() => Run(service => service.EndSessionStage(stage)));
            _service.HolderAnswered += endSession.AnswerAboutLeftovers;
            endSession.Finished += result => Post(service => service.EndSessionFinished(result));
        }

        _watch = notices.Watch(() => Post(service => service.NoticeChanged()));
    }

    public void Show(CurtainView view)
    {
        _window ??= new CurtainWindow();
        _window.Render(view);
        _window.Open(atOnce: CurtainRule.EntersAtOnce(view.Kind));
    }

    public void Update(CurtainView view) => _window?.Render(view);

    public void Hide() => _window?.Dismiss();

    public void ShowRetracted()
    {
        _retracted ??= new CurtainRetractedWindow();
        _retracted.Show();
    }

    public void HideRetracted() => _retracted?.Hide();

    public void NoticeTimeout() => _noticeTimeout();

    /// <summary>The app is exiting.</summary>
    public void Dispose()
    {
        _watch.Dispose();
        _timer.Stop();
        _padTimer.Stop();
        _raiseTimer.Stop();
        _retracted?.Close();
        _window?.Close();
        _window = null;
    }

    private void Post(Action<CurtainService> call) =>
        _host.Fire(_dispatcher.InvokeAsync(() => Run(call)).Task, "curtain", "follow an event");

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

        // Starting a timer that runs would put its next tick off.
        if (_raiseTimer.IsEnabled != _service.EndsSession)
        {
            _raiseTimer.IsEnabled = _service.EndsSession;
        }

        if (!_service.NeedsController)
        {
            _padTimer.Stop();
        }
        else if (!_padTimer.IsEnabled)
        {
            _pad = new GamepadPoller(_host.GamepadReader);
            _padTimer.Start();
        }
    }
}
