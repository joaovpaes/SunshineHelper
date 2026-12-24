using System.Text.Json.Nodes;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Audio;

/// <summary>
/// Mutes Playnite in the Windows mixer while a game runs in the stream, so the menu music does not
/// play under the game (docs/adr/0063, ROADMAP Q4). Capture only declares the module; Apply starts the
/// watch; the watch mutes when a game opens and unmutes when it closes; Revert undoes any mute this
/// app put. A mute the person already had is never written down and never removed.
/// </summary>
public sealed class PlayniteAudioModule : IEnvironmentModule
{
    public const string ModuleId = "playnite-audio";

    private const int CurrentPayloadVersion = 1;
    private const string LogArea = "audio";

    private readonly IPlayniteMixer _mixer;
    private readonly IPlayniteGameReader _game;
    private readonly IPlayniteMuteNote _note;
    private readonly IFeatureFlags _flags;
    private readonly IDiagnosticLog _log;
    private readonly object _gate = new();
    private IDisposable? _watch;

    public PlayniteAudioModule(
        IPlayniteMixer mixer,
        IPlayniteGameReader game,
        IPlayniteMuteNote note,
        IFeatureFlags flags,
        IDiagnosticLog log)
    {
        _mixer = mixer;
        _game = game;
        _note = note;
        _flags = flags;
        _log = log;
    }

    public string Id => ModuleId;

    public int Order => 5; // After the launcher (4): reverted first.

    /// <summary>Windows keeps each program's mute across a restart; the note stays until it is undone.</summary>
    public bool SurvivesReboot => true;

    public Task<ModuleSnapshot> CaptureAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new ModuleSnapshot { PayloadVersion = CurrentPayloadVersion, Payload = new JsonObject() });

    public Task<ApplyOutcome> ApplyAsync(DesiredEnvironment desired, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(desired);

        if (!_flags.IsEnabled(FeatureCatalog.MutePlayniteDuringGameKey))
        {
            return Task.FromResult(ApplyOutcome.NothingToDo());
        }

        lock (_gate)
        {
            _watch?.Dispose();
            _watch = _game.Watch(OnGameSignal);
        }

        OnGameSignal(); // A game already open when the stream starts.
        return Task.FromResult(ApplyOutcome.Changed());
    }

    public Task<RevertOutcome> RevertAsync(ModuleSnapshot snapshot, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (snapshot.PayloadVersion != CurrentPayloadVersion)
        {
            return Task.FromResult(RevertOutcome.Failed(
                $"O snapshot do módulo de áudio do Playnite foi gravado numa versão ({snapshot.PayloadVersion}) "
                + $"que esta versão do app não lê (esperado {CurrentPayloadVersion})."));
        }

        lock (_gate)
        {
            _watch?.Dispose();
            _watch = null;
        }

        return Task.FromResult(TryUnmute()
            ? RevertOutcome.Success()
            : RevertOutcome.SucceededWithWarning(
                "Não foi possível tirar o mudo do Playnite agora; o app tenta de novo quando o Playnite tocar áudio."));
    }

    /// <summary>After a crash, at startup, when a session opens and when Playnite starts playing audio again
    /// (new-session event): undoes a mute this app left behind. Works with the switch off too, because the mute
    /// is the app's own. With a game open in the stream nothing was left behind: a window of Playnite made a sound behind
    /// the game, and the mute goes on (D-JOGO-ABRE-SOZINHO).</summary>
    public Task RecoverAsync()
    {
        lock (_gate)
        {
            if (!_note.Exists())
            {
                return Task.CompletedTask; // Nothing of this app to undo: silent, it runs at every start.
            }

            if (_watch is not null && _game.GameIsOpen())
            {
                MuteAgain();
                return Task.CompletedTask;
            }
        }

        // F-10: the log tells whether the recovery acted, so a mute that stays is explained by app.log.
        _log.Write(
            DiagnosticLevel.Info,
            LogArea,
            DiagnosticEvents.AudioRecovery,
            TryUnmute()
                ? "Recuperação: mudo do Playnite desfeito."
                : "Recuperação: sem sessão de áudio do Playnite; a nota fica e o app tenta de novo quando o Playnite tocar áudio.");
        return Task.CompletedTask;
    }

    private void OnGameSignal()
    {
        lock (_gate)
        {
            try
            {
                if (_game.GameIsOpen())
                {
                    MuteForGame();
                }
                else if (_note.Exists())
                {
                    TryUnmuteLocked();
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Border of an event handler: a mixer failure must never stop the stream (ADR 0011).
                _log.Write(DiagnosticLevel.Warning, LogArea, DiagnosticEvents.AudioAdjustFailed, $"Não foi possível ajustar o áudio do Playnite: {ex.GetType().Name}.");
            }
        }
    }

    private void MuteForGame()
    {
        if (_note.Exists())
        {
            return; // Already muted by this app.
        }

        if (_mixer.Read() != PlayniteMixerState.NotMuted)
        {
            return; // No session yet, or the person's own mute: leave it alone.
        }

        _note.Write(); // Before muting, so a crash in between still leaves the proof.
        int muted = _mixer.SetMuted(true);
        if (muted == 0)
        {
            _note.Delete();
            return;
        }

        // The number of sessions tells, from app.log, whether an output kept its mute (D-PLAYNITE-MUDO).
        _log.Write(DiagnosticLevel.Info, LogArea, DiagnosticEvents.AudioMuted, $"Playnite silenciado durante o jogo (sessões de áudio: {muted}).");
    }

    /// <summary>The new audio session may have come without the mute.</summary>
    private void MuteAgain()
    {
        try
        {
            int muted = _mixer.SetMuted(true);
            _log.Write(DiagnosticLevel.Info, LogArea, DiagnosticEvents.AudioMuted, $"Playnite continua silenciado durante o jogo (sessões de áudio: {muted}).");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Border of an event handler, like OnGameSignal.
            _log.Write(DiagnosticLevel.Warning, LogArea, DiagnosticEvents.AudioAdjustFailed, $"Não foi possível ajustar o áudio do Playnite: {ex.GetType().Name}.");
        }
    }

    private bool TryUnmute()
    {
        lock (_gate)
        {
            try
            {
                return TryUnmuteLocked();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.Write(DiagnosticLevel.Warning, LogArea, DiagnosticEvents.AudioUnmuteFailed, $"Não foi possível tirar o mudo do Playnite: {ex.GetType().Name}.");
                return false;
            }
        }
    }

    /// <summary>True when nothing is left to undo. With the note but no Playnite session the note stays.</summary>
    private bool TryUnmuteLocked()
    {
        if (!_note.Exists())
        {
            return true;
        }

        int unmuted = _mixer.SetMuted(false);
        if (unmuted == 0)
        {
            return false;
        }

        _log.Write(DiagnosticLevel.Info, LogArea, DiagnosticEvents.AudioUnmuted, $"Mudo do Playnite tirado (sessões de áudio: {unmuted}).");

        _note.Delete();
        return true;
    }
}
