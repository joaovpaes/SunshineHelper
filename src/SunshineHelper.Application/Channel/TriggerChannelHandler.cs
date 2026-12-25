using System.Globalization;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Devices;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Protocol;

namespace SunshineHelper.Application.Channel;

/// <summary>
/// Turns one <see cref="TriggerRequest"/> into one <see cref="ChannelResponse"/>: picks the
/// profile and calls <see cref="SessionOrchestrator"/>. The pipe server in
/// SunshineHelper.Infrastructure owns the actual connection; this class has no I/O of its
/// own, so it is unit-testable with fake modules exactly like
/// <see cref="SessionOrchestrator"/> itself.
/// </summary>
/// <remarks>
/// <para>
/// <b>Serialized, not per-connection:</b> a single <see cref="SemaphoreSlim"/> ensures only
/// one <see cref="SessionOrchestrator"/> call ever runs at a time, however many pipe
/// connections arrive concurrently. <see cref="SessionOrchestrator"/> has no locking of its
/// own — <c>ApplyAsync</c> and <c>RestoreAsync</c> both read and rewrite the same snapshot
/// file in steps, so running two calls side by side could revert a module the other call
/// is mid-way through applying. This is core "núcleo" territory
/// (docs/adr/0003-canal-e-auxiliar-de-gatilho.md), not something a later PR should have to
/// discover by a race it hit in the field.
/// </para>
/// <para>
/// <b>The <c>waitMs</c> race is a reply deadline, not a work deadline:</b> the real
/// <see cref="SessionOrchestrator"/> call is handed the server lifetime token (tied
/// to the app itself, never to one connection), so it keeps running to completion even
/// after this method has already replied <see cref="ChannelState.Timeout"/> and the
/// auxiliary has moved on. The semaphore still serializes it correctly: the next op simply
/// waits its turn, same as the auxiliary would if it stayed around to ask again.
/// </para>
/// <para>
/// This part receives the request and answers in time. What "the stream began" does is in <c>TriggerChannelHandler.Start.cs</c>, and
/// "the stream ended" in <c>TriggerChannelHandler.End.cs</c>.
/// </para>
/// </remarks>
public sealed partial class TriggerChannelHandler : IDisposable
{
    private readonly SessionOrchestrator _orchestrator;
    private readonly ICurrentSettingsProvider _settingsProvider;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly IDiagnosticLog _log;
    private readonly DeviceRegistry? _devices;
    private readonly QuitGameCloser? _quitCloser;
    private readonly SilentLaunchersModule? _silentLaunchers;
    private readonly PlayniteDesktopModule? _playniteDesktop;
    private readonly IGatedAppCheck? _gatedApp;

    /// <summary>The stream a plain disconnect just reverted, for a <c>/resume</c>: when it began, for the same
    /// client (addendum 8 of docs/adr/0016-fechar-jogo-pelo-controle.md), and its app. Only touched under
    /// <see cref="_gate"/>; any other start or end forgets it.</summary>
    private StreamOrigin? _disconnected;

    /// <summary>What did not work at the start of the stream in progress, until the overlay shows it (PV10).</summary>
    private IReadOnlyList<UserNotice> _startNotices = [];

    public TriggerChannelHandler(
        SessionOrchestrator orchestrator,
        ICurrentSettingsProvider settingsProvider,
        IDiagnosticLog? log = null,
        DeviceRegistry? devices = null,
        QuitGameCloser? quitCloser = null,
        SilentLaunchersModule? silentLaunchers = null,
        PlayniteDesktopModule? playniteDesktop = null,
        IGatedAppCheck? gatedApp = null)
    {
        _orchestrator = orchestrator;
        _settingsProvider = settingsProvider;
        _log = log ?? NullDiagnosticLog.Instance;
        _devices = devices;
        _quitCloser = quitCloser;
        _silentLaunchers = silentLaunchers;
        _playniteDesktop = playniteDesktop;
        _gatedApp = gatedApp;
    }

    /// <summary>Raised after a <c>session-end</c> was answered and logged (ROADMAP T1: the session report).
    /// Handlers run on the caller's thread, so they must be quick or hand the work off.</summary>
    public event Action? SessionEndAnswered;

    /// <summary>Raised after a <c>session-end</c> that means the stream is over: any reason but
    /// <see cref="SessionEndReason.Disconnect"/>, which "Restore now" also sends with the stream still on.
    /// Handlers run on the caller's thread, so they must be quick.</summary>
    public event Action? StreamQuitAnswered;

    /// <summary>Raised after a <c>session-start</c> was applied (ROADMAP PF2: the cost sampling starts).
    /// Handlers run on the caller's thread, so they must be quick.</summary>
    public event Action? SessionStartApplied;

    /// <summary>Raised right before a <c>session-start</c> changes anything (E23: the curtain goes up): the device,
    /// the profile and what will be applied. Handlers must be quick and hand the work off.</summary>
    public event Action<string, ClientProfile, DesiredEnvironment>? SessionApplying;

    /// <summary>Raised when the apply announced by <see cref="SessionApplying"/> is over; false when it failed.</summary>
    public event Action<bool>? SessionApplyFinished;

    public void Dispose() => _gate.Dispose();

    /// <summary>What did not work at the start of the stream in progress, in plain words (PV10), handed over once:
    /// the overlay shows it the first time it opens. Empty when everything went in, or after the stream ended.</summary>
    public IReadOnlyList<UserNotice> TakeStartNotices() => Interlocked.Exchange(ref _startNotices, []);

    /// <param name="serverLifetime">Cancelled only when the app itself is shutting down —
    /// never by the pipe connection going away, so a slow apply/revert is never abandoned
    /// just because the auxiliary stopped waiting.</param>
    public async Task<ChannelResponse> HandleAsync(TriggerRequest request, CancellationToken serverLifetime)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.V != ProtocolVersion.Current)
        {
            return new ChannelResponse
            {
                Ok = false,
                Error = string.Create(
                    CultureInfo.InvariantCulture,
                    $"Versão de protocolo {request.V} não suportada (esperado {ProtocolVersion.Current})."),
            };
        }

        string clientText = request.Client is null
            ? "-"
            : string.Create(
                CultureInfo.InvariantCulture,
                $"'{request.Client.Name}' {request.Client.Width}x{request.Client.Height} hdr {request.Client.Hdr}");
        _log.Write(
            DiagnosticLevel.Info,
            "channel",
            DiagnosticEvents.RequestReceived,
            string.Create(
                CultureInfo.InvariantCulture,
                $"request received: op '{request.Op}', reason '{request.Reason ?? "-"}', client {clientText}"));

        var response = request.Op switch
        {
            TriggerOp.SessionStart => await RaceAsync(request, StartAsync, serverLifetime).ConfigureAwait(false),
            TriggerOp.SessionEnd => await RaceAsync(
                request,
                async (end, cancellationToken) => ToResponse(await EndAsync(end, cancellationToken).ConfigureAwait(false)),
                serverLifetime).ConfigureAwait(false),
            _ => new ChannelResponse { Ok = false, Error = $"Operação desconhecida: '{request.Op}'." },
        };

        string elapsedText = response.ElapsedMs is { } elapsedMs
            ? string.Create(CultureInfo.InvariantCulture, $"{elapsedMs} ms")
            : "-";
        _log.Write(
            response.Ok ? DiagnosticLevel.Info : DiagnosticLevel.Error,
            "channel",
            request.Op == TriggerOp.SessionEnd ? DiagnosticEvents.SessionEndAnswered : DiagnosticEvents.SessionStartAnswered,
            string.Create(
                CultureInfo.InvariantCulture,
                $"request answered: op '{request.Op}', ok {response.Ok}, state '{response.State}', profile '{response.Profile ?? "-"}', elapsed {elapsedText}{(response.Error is { } error ? ", error: " + error : string.Empty)}"));

        if (request.Op == TriggerOp.SessionEnd)
        {
            SessionEndAnswered?.Invoke();
            if (!string.Equals(request.Reason, SessionEndReason.Disconnect, StringComparison.Ordinal))
            {
                StreamQuitAnswered?.Invoke();
            }
        }
        else if (request.Op == TriggerOp.SessionStart && response.Ok)
        {
            SessionStartApplied?.Invoke();
        }

        return response;
    }

    /// <summary>
    /// Puts <paramref name="active"/> in place in the session in progress, from the
    /// overlay's Profiles and Adjust screens (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md).
    /// In-process only: nothing on the pipe asks for this. It waits its turn with any
    /// session-start or session-end, and changes nothing unless the snapshot on disk still
    /// belongs to <paramref name="sessionId"/> by then: a session-end that got in first has
    /// already put everything back, and a new session must not get another one's values.
    /// </summary>
    /// <remarks>No reply deadline, unlike the pipe: the overlay waits for the real
    /// outcome, which can take a few seconds when HDR is switched.</remarks>
    public async Task<SessionChangeResult> ChangeEnvironmentIfCurrentAsync(
        string sessionId,
        ActiveEnvironment active,
        CancellationToken serverLifetime)
    {
        ArgumentNullException.ThrowIfNull(sessionId);
        ArgumentNullException.ThrowIfNull(active);

        await _gate.WaitAsync(serverLifetime).ConfigureAwait(false);
        try
        {
            // The launcher has nothing to change mid-session; running it again would only
            // wait its delay for no reason.
            var modulesToLeave = new HashSet<string>(StringComparer.Ordinal) { LauncherModule.ModuleId, SilentLaunchersModule.ModuleId };
            var result = await _orchestrator.ChangeAsync(active, modulesToLeave, sessionId, serverLifetime).ConfigureAwait(false);

            string errorText = result.ErrorMessage is { } error ? ", error: " + error : string.Empty;
            _log.Write(
                result.Status == SessionChangeStatus.Changed ? DiagnosticLevel.Info : DiagnosticLevel.Warning,
                "channel",
                DiagnosticEvents.InProcessChangeAnswered,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"in-process change answered: status '{result.Status}', {result.Problems.Count} warning(s){errorText}"));

            return result;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Runs <paramref name="work"/> with no session-start, session-end or change next to it (the desktop mode,
    /// docs/adr/0070-modo-desktop-para-corrigir-erros.md): what it hides again can never come after the end of the stream put the
    /// PC back. It must be quick: a stream that starts or ends waits for it.</summary>
    public async Task RunInTurnAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(work);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await work(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<ChannelResponse> RaceAsync(
        TriggerRequest request,
        Func<TriggerRequest, CancellationToken, Task<ChannelResponse>> work,
        CancellationToken serverLifetime)
    {
        // Waits its turn with whatever session-start/session-end is already running.
        // Cancelled only by server shutdown, never by this connection's own lifetime.
        await _gate.WaitAsync(serverLifetime).ConfigureAwait(false);

        Task<ChannelResponse> workTask = RunGuardedAsync(request, work, serverLifetime);

        var timing = _settingsProvider.Current.Timing;
        int waitMs = Math.Clamp(request.WaitMs ?? timing.BarrierDefaultMs, 0, timing.BarrierCeilingMs);

        var finished = await Task.WhenAny(workTask, Task.Delay(waitMs, serverLifetime)).ConfigureAwait(false);

        return finished == workTask
            ? await workTask.ConfigureAwait(false)
            : new ChannelResponse { Ok = true, State = ChannelState.Timeout };
    }

    /// <summary>Releases the gate when the real work finishes, whenever that is — and
    /// never lets an exception escape as a faulted task, so a caller that stopped
    /// observing this task after a timeout reply can never crash the process with it.</summary>
    private async Task<ChannelResponse> RunGuardedAsync(
        TriggerRequest request,
        Func<TriggerRequest, CancellationToken, Task<ChannelResponse>> work,
        CancellationToken serverLifetime)
    {
        try
        {
            return await work(request, serverLifetime).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return new ChannelResponse { Ok = false, State = ChannelState.Failed, Error = ex.Message };
        }
        finally
        {
            _gate.Release();
        }
    }

    private static ChannelResponse ToResponse(SessionRestoreResult result) => result.Status switch
    {
        RestoreStatus.NothingToDo => new ChannelResponse { Ok = true, State = ChannelState.NothingToDo },
        RestoreStatus.Restored => new ChannelResponse { Ok = true, State = ChannelState.Reverted },
        // Best effort already happened and the snapshot was cleared — what is left is
        // informational, not a reason to report failure to the auxiliary.
        RestoreStatus.Incomplete => new ChannelResponse
        {
            Ok = true,
            State = ChannelState.Reverted,
            Error = JoinProblems(result.Problems),
        },
        _ => new ChannelResponse
        {
            Ok = false,
            State = ChannelState.Failed,
            Error = JoinProblems(result.Problems),
        },
    };

    private static string? JoinProblems(IReadOnlyList<string> problems) =>
        problems.Count == 0 ? null : string.Join(" ", problems);
}
