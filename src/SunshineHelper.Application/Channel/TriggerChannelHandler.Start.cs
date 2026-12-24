using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Devices;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Protocol;

namespace SunshineHelper.Application.Channel;

/// <summary>"The stream began": the profile of the device that connected is put in place, or the stream that was paused goes
/// on.</summary>
public sealed partial class TriggerChannelHandler
{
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
}
