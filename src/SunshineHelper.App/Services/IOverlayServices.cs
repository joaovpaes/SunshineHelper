using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Settings;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Protocol;

namespace SunshineHelper.App.Services;

/// <summary>
/// What <see cref="OverlayHost"/> uses from the app (ROADMAP PC2a): exactly the members of
/// <see cref="AppHost"/> it called before, so the app passes itself and the characterization
/// tests pass a fake. No member here does anything of its own.
/// </summary>
internal interface IOverlayServices
{
    CurrentSettingsHolder Settings { get; }

    GameNameResolver GameNames { get; }

    SessionStatusReader Status { get; }

    GamePauseService Pause { get; }

    WindowActionService WindowActions { get; }

    OverlayFrontService OverlayFront { get; }

    CloseGameService? CloseGame { get; }

    IGamepadReader GamepadReader { get; }

    IKeyboardSender KeyboardSender { get; }

    ForegroundWindow GetGameForeground();

    void Log(DiagnosticLevel level, string source, string message);

    Task<ChannelResponse> RestoreNowAsync(CancellationToken cancellationToken);

    Task<SessionChangeResult> ChangeEnvironmentAsync(string sessionId, ActiveEnvironment active, CancellationToken cancellationToken);

    Task UpdateSettingsAsync(Func<AppSettings, AppSettings> change, CancellationToken cancellationToken);

    IDisposable SuspendCombos();
}
