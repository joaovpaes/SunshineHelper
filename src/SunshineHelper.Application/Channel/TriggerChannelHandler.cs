using System.Globalization;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Devices;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Devices;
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
/// </remarks>
public sealed class TriggerChannelHandler : IDisposable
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
    /// Ends the session only if the snapshot on disk still belongs to
    /// <paramref name="sessionId"/> when this call gets its turn. In-process only, for the
    /// Sunshine watchdog (docs/adr/0013-sunshine-encerrado-restaura.md): between deciding
    /// that a session is dead and getting through the gate, a new session-start may already
    /// have restored it and applied a new one, which must not be reverted by mistake.
    /// </summary>
    /// <returns>With no <see cref="ChannelResponse.State"/> when the snapshot could not be read at that instant:
    /// nothing was decided and nothing was touched, so the caller may ask again.</returns>
    public async Task<ChannelResponse> EndSessionIfCurrentAsync(
        string sessionId,
        string reason,
        CancellationToken serverLifetime)
    {
        var request = new TriggerRequest { Op = TriggerOp.SessionEnd, Reason = reason };
        var response = await RaceAsync(
            request,
            (endRequest, cancellationToken) => EndIfCurrentAsync(sessionId, endRequest, cancellationToken),
            serverLifetime).ConfigureAwait(false);

        _log.Write(
            response.Ok ? DiagnosticLevel.Info : DiagnosticLevel.Error,
            "channel",
            DiagnosticEvents.InProcessEndAnswered,
            string.Create(
                CultureInfo.InvariantCulture,
                $"in-process end answered: reason '{reason}', ok {response.Ok}, state '{response.State}'{(response.Error is { } error ? ", error: " + error : string.Empty)}"));

        return response;
    }

    private async Task<ChannelResponse> EndIfCurrentAsync(string sessionId, TriggerRequest request, CancellationToken cancellationToken)
    {
        string? current = await _orchestrator.ReadSessionIdAsync(cancellationToken).ConfigureAwait(false);
        if (current is null && _orchestrator.HasSessionOnDisk)
        {
            // Another program had the file open: that says nothing about whose session it is.
            return new ChannelResponse { Ok = false, Error = "Não foi possível ler o snapshot da sessão; nada foi restaurado." };
        }

        if (!string.Equals(current, sessionId, StringComparison.Ordinal))
        {
            return new ChannelResponse { Ok = true, State = ChannelState.NothingToDo };
        }

        SessionRestoreResult result = await EndAsync(request, cancellationToken).ConfigureAwait(false);
        return result.NotRead ? ToResponse(result) with { State = null } : ToResponse(result);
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

    private async Task<ChannelResponse> StartAsync(TriggerRequest request, CancellationToken cancellationToken)
    {
        // Sunshine only runs the Prep Command for a new launch, so a snapshot still on disk
        // at that point belongs to a session that is over without its Undo ever running —
        // Sunshine restarted or crashed. It is put back first, with the same restore the
        // app runs at startup; the new session only starts if that worked, because the
        // snapshot is only deleted after a complete revert, and capturing over a modified
        // environment would lose the user's own values (docs/adr/0011). A /resume does not
        // prove the old session is dead, so it keeps the plain refusal.
        StreamOrigin? paused = TakePausedStream(request);
        DateTimeOffset? streamStartedAt = ResumedStreamStart(paused, request);
        _ = TakeStartNotices();
        List<string> notes = [];
        if (!string.Equals(request.Reason, SessionStartReason.Resume, StringComparison.Ordinal)
            && _orchestrator.HasSessionOnDisk)
        {
            _log.Write(DiagnosticLevel.Warning, "channel", DiagnosticEvents.LeftoverSessionRestored, "session-start found a previous session on disk; restoring it first");
            var leftover = await _orchestrator.RestoreAsync(cancellationToken).ConfigureAwait(false);
            if (leftover.Status == RestoreStatus.Failed)
            {
                return new ChannelResponse
                {
                    Ok = false,
                    State = ChannelState.Failed,
                    Error = "Uma sessão anterior que não foi encerrada não pôde ser restaurada, então a nova não começou. "
                        + JoinProblems(leftover.Problems),
                };
            }

            notes.Add("Uma sessão anterior que não foi encerrada foi restaurada antes desta.");
            notes.AddRange(leftover.Problems);
        }

        var clientRequest = ToClientRequest(request.Client, paused);
        var settings = _settingsProvider.Current;
        var profile = ClientProfileSelector.Select(settings, clientRequest);

        // For the Devices screen only. The registry swallows its own I/O errors, so this can
        // never keep the stream from starting; with no profile it still notes the device,
        // which is how the user finds the name to give a new profile.
        if (_devices is not null)
        {
            var display = new DeviceDisplay(clientRequest.Width, clientRequest.Height, clientRequest.Hdr);
            await _devices.RecordConnectionAsync(clientRequest.Name, profile?.Name, display, cancellationToken).ConfigureAwait(false);
        }

        if (profile is null)
        {
            return new ChannelResponse
            {
                Ok = false,
                State = ChannelState.Failed,
                Error = JoinProblems([.. notes, "Nenhum perfil corresponde a este cliente, e não há perfil padrão configurado."]),
            };
        }

        // A /resume with the session still on disk changes nothing and is refused below: no curtain for it.
        bool announce = !_orchestrator.HasSessionOnDisk;
        if (announce)
        {
            SessionApplying?.Invoke(clientRequest.Name ?? profile.Name, profile, DesiredEnvironmentResolver.Resolve(profile, clientRequest));
        }

        var result = await _orchestrator.ApplyAsync(profile, clientRequest, streamStartedAt, cancellationToken).ConfigureAwait(false);
        if (result.Status != SessionApplyStatus.Refused)
        {
            Volatile.Write(ref _startNotices, result.Notices);
        }

        if (announce)
        {
            SessionApplyFinished?.Invoke(result.Status == SessionApplyStatus.Applied);
        }

        return result.Status switch
        {
            SessionApplyStatus.Applied => new ChannelResponse
            {
                Ok = true,
                State = ChannelState.Applied,
                ElapsedMs = (int)result.Elapsed.TotalMilliseconds,
                Profile = profile.Name,
                // A module that could not be applied is a warning, not a failure: the
                // stream goes on with the rest of the profile (docs/adr/0011).
                Error = JoinProblems([.. notes, .. result.Problems]),
            },
            _ => new ChannelResponse
            {
                Ok = false,
                State = ChannelState.Failed,
                Error = JoinProblems([.. notes, result.ErrorMessage ?? "Falha desconhecida ao aplicar a sessão."]),
            },
        };
    }

    /// <summary>The stream a <c>/resume</c> goes on with; null for any other start, which forgets it.</summary>
    private StreamOrigin? TakePausedStream(TriggerRequest request)
    {
        StreamOrigin? disconnected = _disconnected;
        _disconnected = null;
        return string.Equals(request.Reason, SessionStartReason.Resume, StringComparison.Ordinal) ? disconnected : null;
    }

    /// <summary>The start kept for a <c>/resume</c> of the client that just disconnected;
    /// null for anything else, so in doubt the stream starts now and protects more.</summary>
    private DateTimeOffset? ResumedStreamStart(StreamOrigin? paused, TriggerRequest request)
    {
        if (paused is not { ClientName: { Length: > 0 } name }
            || !string.Equals(name, request.Client?.Name, StringComparison.Ordinal))
        {
            return null;
        }

        _log.Write(DiagnosticLevel.Info, "channel", DiagnosticEvents.ResumeSameClient, "resume of the same client: keeping when the stream began");
        return paused.StartedAt;
    }

    private async Task<SessionRestoreResult> EndAsync(TriggerRequest request, CancellationToken cancellationToken)
    {
        // A plain disconnect leaves the launcher open: the client may still /resume, and
        // Sunshine ends the stream on its own if the app it launched is gone.
        bool disconnect = string.Equals(request.Reason, SessionEndReason.Disconnect, StringComparison.Ordinal);
        _ = TakeStartNotices();
        HashSet<string> modulesToLeave = disconnect
            ? new HashSet<string>(StringComparer.Ordinal) { LauncherModule.ModuleId, SilentLaunchersModule.ModuleId }
            : new HashSet<string>(StringComparer.Ordinal);

        // Only a plain disconnect can be resumed.
        StreamOrigin? origin = disconnect
            ? await _orchestrator.ReadStreamOriginAsync(cancellationToken).ConfigureAwait(false)
            : null;

        // "Quit" in Moonlight: the game is chosen before the launcher module closes Playnite, and
        // asked to close only after everything is back (addendum 9 of ADR 0016).
        GameCandidate? quitGame = await ChooseQuitGameAsync(request.Reason, cancellationToken).ConfigureAwait(false);
        var result = await _orchestrator.RestoreAsync(modulesToLeave, cancellationToken).ConfigureAwait(false);
        _disconnected = result.Status is RestoreStatus.Restored or RestoreStatus.Incomplete ? origin : null;
        if (quitGame is not null && _quitCloser is not null)
        {
            _quitCloser.StartClosing(quitGame, cancellationToken);
        }

        // "Quit" after a disconnect has nothing left to revert, but the stream only ends for good here
        // (E24; addendum 10 of ADR 0062 for desktop Playnite).
        if (!disconnect)
        {
            _playniteDesktop?.ReopenIfMarked();
        }

        if (!disconnect && _silentLaunchers is not null)
        {
            await _silentLaunchers.ScheduleCloseAsync(cancellationToken).ConfigureAwait(false);
        }

        return result;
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

    /// <summary>The game to ask to close, only for the real end of the stream ("Quit"): never for a
    /// plain disconnect (it may still be resumed) nor when Sunshine itself went away.</summary>
    private async Task<GameCandidate?> ChooseQuitGameAsync(string? reason, CancellationToken cancellationToken)
    {
        if (_quitCloser is null
            || string.Equals(reason, SessionEndReason.Disconnect, StringComparison.Ordinal)
            || string.Equals(reason, SessionEndReason.SunshineExited, StringComparison.Ordinal))
        {
            return null;
        }

        StreamOrigin? stream = await _orchestrator.ReadStreamOriginAsync(cancellationToken).ConfigureAwait(false);
        if (stream is not null)
        {
            return _quitCloser.Choose(stream.StartedAt);
        }

        // "Back" on the tablet already ended the session as a plain disconnect, so "Quit" arrives
        // with no session on disk: the stream that disconnect kept for a /resume is the one to use (F-11).
        if (_disconnected is { } kept)
        {
            _log.Write(DiagnosticLevel.Info, "closeGame", DiagnosticEvents.QuitAfterDisconnect, "quit: session already ended by a disconnect; using the stream it kept");
            return _quitCloser.Choose(kept.StartedAt);
        }

        _log.Write(DiagnosticLevel.Info, "closeGame", DiagnosticEvents.QuitNoSession, "quit: no session on disk and no disconnected stream; nothing to close");
        return null;
    }

    private ClientRequest ToClientRequest(ClientInfo? client, StreamOrigin? paused)
    {
        // A /resume comes from Sunshine's log, which does not name the app; it is the one that was paused, on any device
        // (D-RETOMADA-SEM-FUNDO).
        bool gated = client?.App is { Length: > 0 } ? _gatedApp?.OpensThroughGate(client.App) ?? false : paused?.GatedApp ?? false;

        // Whether the app was named at all, never its name: it is the person's own label.
        _log.Write(
            DiagnosticLevel.Info,
            "channel",
            DiagnosticEvents.StreamedApp,
            $"streamed app: named {client?.App is { Length: > 0 }}, opens through the gate {gated}, resumed {paused is not null}");
        return new ClientRequest
        {
            Name = client?.Name,
            Width = client?.Width,
            Height = client?.Height,
            Fps = client?.Fps,
            Hdr = client?.Hdr,
            GatedApp = gated,
        };
    }

    private static string? JoinProblems(IReadOnlyList<string> problems) =>
        problems.Count == 0 ? null : string.Join(" ", problems);
}
