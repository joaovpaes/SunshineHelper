using System.Globalization;
using System.Text.Json.Nodes;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Infrastructure.Display;

/// <summary>
/// Changes the resolution of the primary display, keeping its current refresh rate — the
/// app never touches that (see the project's README). Scoped to the primary display for
/// v1, matching the single-monitor setup Phase 0 was tested on
/// (docs/historico/fase0-resultados.md, "Teste 4"); picking the display by the <c>device_id</c>
/// Sunshine reports is future work for a multi-monitor setup.
/// </summary>
/// <remarks>
/// The Win32 calls live in <see cref="WindowsDisplayModeAccess"/>: in-session changes only,
/// never written to the registry, confirmed by this app's own readback. The whole point of
/// this module is to put the mode back later, and persisting the streaming resolution as the
/// default would defeat that.
/// </remarks>
public sealed class PrimaryDisplayModule : IEnvironmentModule
{
    private const int CurrentPayloadVersion = 1;

    // Long enough for anything that re-applies the display's saved mode right after the
    // change (an HDR re-train, the driver) to have done so; the answer goes to the
    // diagnostic log only (docs/adr/0010-hdr-antes-da-resolucao.md).
    private static readonly TimeSpan _defaultLateReadbackDelay = TimeSpan.FromMilliseconds(3_000);

    private readonly IDiagnosticLog _log;
    private readonly IDisplayModeAccess _display;
    private readonly TimeSpan _lateReadbackDelay;

    // Guards the mode changes, so the late readback never re-applies the streaming
    // resolution in the middle of a revert or of a newer change.
    private readonly Lock _gate = new();

    // Moved on by every change of the display (this module's requests and reverts, and
    // HdrModule's switches): a late readback acts only while its turn is still the latest.
    private readonly DisplayChangeTurns _turns;

    // The resolution of the change this module made last, if it sent one.
    private Resolution? _lastChangedTo;

    /// <param name="turns">Shared with <see cref="HdrModule"/>, so an HDR switch of a newer
    /// change ends the readback of an older one.</param>
    public PrimaryDisplayModule(IDiagnosticLog? log = null, DisplayChangeTurns? turns = null)
        : this(log, WindowsDisplayModeAccess.Instance, _defaultLateReadbackDelay, turns)
    {
    }

    /// <summary>For tests: a fake display and a shorter wait before the late readback.</summary>
    public PrimaryDisplayModule(IDiagnosticLog? log, IDisplayModeAccess display, TimeSpan lateReadbackDelay, DisplayChangeTurns? turns = null)
    {
        _log = log ?? NullDiagnosticLog.Instance;
        _display = display;
        _lateReadbackDelay = lateReadbackDelay;
        _turns = turns ?? new DisplayChangeTurns();
    }

    public string Id => "display";

    // After HdrModule (1): an HDR switch resets the display mode, so the resolution has
    // to be set once HDR is settled (docs/adr/0010-hdr-antes-da-resolucao.md).
    public int Order => 2;

    // Windows restores the user's own mode by itself; this module's state does not
    // survive a reboot.
    public bool SurvivesReboot => false;

    public Task<ModuleSnapshot> CaptureAsync(CancellationToken cancellationToken)
    {
        var current = _display.ReadCurrent();

        var payload = new JsonObject
        {
            ["width"] = current.Width,
            ["height"] = current.Height,
            ["refreshRateHz"] = current.RefreshRateHz,
        };

        return Task.FromResult(new ModuleSnapshot { PayloadVersion = CurrentPayloadVersion, Payload = payload });
    }

    public Task<ApplyOutcome> ApplyAsync(DesiredEnvironment desired, CancellationToken cancellationToken)
    {
        if (desired.Resolution is not { } target)
        {
            return Task.FromResult(ApplyOutcome.NothingToDo());
        }

        // Read, compare and change in one go: a late readback of an older change never
        // moves the display between this read and the decision (D-TELA-CONFERENCIA-ANTIGA).
        DisplayMode current;
        ApplyOutcome? outcome = null;
        int turn = 0;
        lock (_gate)
        {
            // The refresh rate always comes from what the display is running right now,
            // never from the profile: this module has no setting of its own for it.
            current = _display.ReadCurrent();

            if (current.Width == target.Width && current.Height == target.Height)
            {
                // This request is now the one in place: a readback still pending from a
                // change to another resolution must not set that one again. A readback for
                // this same resolution stays, still guarding against D-HDR-RES.
                if (_lastChangedTo != target)
                {
                    _turns.Next();
                    _lastChangedTo = null;
                }
            }
            else
            {
                turn = _turns.Next();
                outcome = _display.Change(target.Width, target.Height, current.RefreshRateHz);
                _lastChangedTo = outcome.Status == ApplyStatus.Changed ? target : null;
            }
        }

        // Already there: nothing is sent to Windows, so changing only the FPS cap in the
        // middle of a stream does not make the screen blink
        // (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md). "Changed" all the same, so
        // the end of the session still puts back the user's own mode.
        if (outcome is not { } sent)
        {
            Log(
                DiagnosticLevel.Info,
                string.Create(CultureInfo.InvariantCulture, $"requested {target.Width}x{target.Height}: already the current mode, nothing sent to Windows"));
            return Task.FromResult(ApplyOutcome.Changed());
        }

        Log(
            sent.Status == ApplyStatus.Failed ? DiagnosticLevel.Error : DiagnosticLevel.Info,
            string.Create(
                CultureInfo.InvariantCulture,
                $"requested {target.Width}x{target.Height} (was {current.Width}x{current.Height} at {current.RefreshRateHz} Hz): {sent.Status}{(sent.ErrorMessage is { } failure ? " - " + failure : string.Empty)}"));

        if (sent.Status == ApplyStatus.Changed)
        {
            var previous = new Resolution(current.Width, current.Height);
            ReadBackLaterAsync(target, previous, current.RefreshRateHz, turn, alreadyReapplied: false)
                .Observe(_log, "display", "late display readback");
        }

        return Task.FromResult(sent);
    }

    private async Task ReadBackLaterAsync(Resolution expected, Resolution previous, int refreshRateHz, int turn, bool alreadyReapplied)
    {
        try
        {
            await Task.Delay(_lateReadbackDelay).ConfigureAwait(false);

            LateModeAction action;
            bool stillApplied;
            ApplyOutcome? reapplied = null;
            DisplayMode later;
            lock (_gate)
            {
                later = _display.ReadCurrent();
                var now = new Resolution(later.Width, later.Height);
                stillApplied = turn == _turns.Current;
                action = DisplayModeRecovery.DecideLateCheck(expected, previous, now, stillApplied, alreadyReapplied);
                if (action == LateModeAction.Reapply)
                {
                    reapplied = _display.Change(expected.Width, expected.Height, refreshRateHz);
                }
            }

            // A newer request or the end of the session already took over: this check is
            // only a note in the log, never a warning (D-TELA-CONFERENCIA-ANTIGA).
            var verdict = action == LateModeAction.Keep ? "unchanged since"
                : stillApplied ? "SOMETHING CHANGED IT"
                : "a newer change took over, left alone";
            Log(
                action == LateModeAction.Keep || !stillApplied ? DiagnosticLevel.Info : DiagnosticLevel.Warning,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"mode {(int)_lateReadbackDelay.TotalMilliseconds} ms after the change: {later.Width}x{later.Height} (expected {expected.Width}x{expected.Height}) - {verdict}"));

            if (reapplied is { } outcome)
            {
                // D-HDR-RES (F-3): Windows put the previous mode back after an HDR
                // switch; the streaming resolution is set again once, then checked again.
                Log(
                    outcome.Status == ApplyStatus.Failed ? DiagnosticLevel.Error : DiagnosticLevel.Warning,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"back to the previous mode by itself: set {expected.Width}x{expected.Height} again: {outcome.Status}{(outcome.ErrorMessage is { } failure ? " - " + failure : string.Empty)}"));

                if (outcome.Status == ApplyStatus.Changed)
                {
                    await ReadBackLaterAsync(expected, previous, refreshRateHz, turn, alreadyReapplied: true).ConfigureAwait(false);
                }
            }
        }
        catch (InvalidOperationException ex)
        {
            Log(DiagnosticLevel.Warning, "late readback failed: " + ex.Message);
        }
    }

    private void Log(DiagnosticLevel level, string message) => _log.Write(level, "display", message);

    public Task<RevertOutcome> RevertAsync(ModuleSnapshot snapshot, CancellationToken cancellationToken)
    {
        // First of all, even when nothing is sent to Windows below: a late readback still
        // pending must never set the streaming resolution again after the session ended.
        lock (_gate)
        {
            _turns.Next();
            _lastChangedTo = null;
        }

        if (snapshot.PayloadVersion != CurrentPayloadVersion)
        {
            return Task.FromResult(RevertOutcome.Failed(
                $"O snapshot do módulo de vídeo foi gravado numa versão ({snapshot.PayloadVersion}) "
                + $"que esta versão do app não lê (esperado {CurrentPayloadVersion})."));
        }

        if (snapshot.Payload is not { } payload)
        {
            return Task.FromResult(RevertOutcome.Failed("O snapshot do módulo de vídeo não tem dados."));
        }

        int width = payload["width"]!.GetValue<int>();
        int height = payload["height"]!.GetValue<int>();
        int refreshRateHz = payload["refreshRateHz"]!.GetValue<int>();

        if (IsCurrentMode(width, height, refreshRateHz))
        {
            return Task.FromResult(RevertOutcome.Success());
        }

        ApplyOutcome outcome;
        lock (_gate)
        {
            outcome = _display.Change(width, height, refreshRateHz);
        }

        return Task.FromResult(outcome.Status == ApplyStatus.Failed
            ? RevertOutcome.Failed(outcome.ErrorMessage ?? "Falha desconhecida ao restaurar o vídeo.")
            : RevertOutcome.Success());
    }

    /// <summary>True when the display already runs this mode. A mode that cannot be read
    /// counts as different, so the revert still goes ahead as it always did.</summary>
    private bool IsCurrentMode(int width, int height, int refreshRateHz)
    {
        DisplayMode current;
        try
        {
            current = _display.ReadCurrent();
        }
        catch (InvalidOperationException)
        {
            return false;
        }

        return current.Width == width
            && current.Height == height
            && (refreshRateHz <= 1 || current.RefreshRateHz == refreshRateHz);
    }
}
