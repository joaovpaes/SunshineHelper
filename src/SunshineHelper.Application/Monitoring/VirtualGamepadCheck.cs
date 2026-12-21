using SunshineHelper.Application.Channel;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Gamepad;

namespace SunshineHelper.Application.Monitoring;

/// <summary>
/// Notices when Sunshine would not create the controller the overlay reads: ViGEmBus missing, or
/// <c>gamepad_driver</c> / <c>gamepad</c> not set to <c>vigembus</c> / <c>x360</c> (ADR 0042, CT1).
/// It only reads and warns (P8): installing and configuring belong to the setup assistant (CT2).
/// </summary>
/// <remarks>Checked when the app starts and then on an interval, so a change made in Sunshine's
/// own page shows up without restarting the app. A look that reads nothing changes nothing.</remarks>
public sealed class VirtualGamepadCheck
{
    public static readonly TimeSpan DefaultInterval = TimeSpan.FromSeconds(30);

    private readonly ITriggerFiles _files;
    private readonly ISystemFactsReader _facts;
    private readonly ICurrentSettingsProvider _settingsProvider;
    private readonly TimeProvider _timeProvider;
    private readonly IDiagnosticLog _log;
    private VirtualGamepadProblems? _lastLogged;
    private volatile VirtualGamepadVerdict _current = VirtualGamepadRule.Evaluate(null, null);

    public VirtualGamepadCheck(
        ITriggerFiles files,
        ISystemFactsReader facts,
        ICurrentSettingsProvider settingsProvider,
        TimeProvider? timeProvider = null,
        IDiagnosticLog? log = null)
    {
        _files = files;
        _facts = facts;
        _settingsProvider = settingsProvider;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _log = log ?? NullDiagnosticLog.Instance;
    }

    /// <summary>The last look that read something; unknown before the first one.</summary>
    public VirtualGamepadVerdict Current => _current;

    /// <summary>Raised, on a background thread, when a problem is found that differs from the last one logged.</summary>
    public event Action? ProblemFound;

    public async Task RunAsync(TimeSpan interval, CancellationToken cancellationToken)
    {
        try
        {
            while (true)
            {
                try
                {
                    Check();
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // One bad look must not stop the checking for the rest of the app's life.
                    _log.Write(DiagnosticLevel.Error, "gamepad", DiagnosticEvents.VirtualGamepadCheckFailed, "check failed: " + ex.Message);
                }

                await Task.Delay(interval, _timeProvider, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The app is shutting down.
        }
    }

    /// <summary>One look. <c>sunshine.conf</c> sits in the folder of the log the user pointed the
    /// app at; without a log path only the driver is checked.</summary>
    public void Check()
    {
        string? logPath = _settingsProvider.Current.SunshineLogPath;
        string? folder = string.IsNullOrWhiteSpace(logPath) ? null : Path.GetDirectoryName(logPath);
        string? conf = string.IsNullOrEmpty(folder) ? null : _files.ReadText(Path.Combine(folder, "sunshine.conf"));
        var verdict = VirtualGamepadRule.Evaluate(conf, _facts.VirtualGamepadDriver()?.Installed);
        if (!verdict.IsKnown)
        {
            return;
        }

        bool problem = verdict.Problems != VirtualGamepadProblems.None;
        if (!problem && !verdict.IsOk)
        {
            // Read only in part and nothing wrong in that part: keep what is known.
            return;
        }

        _current = verdict;
        if (_lastLogged == verdict.Problems)
        {
            return;
        }

        _lastLogged = verdict.Problems;
        if (!problem)
        {
            _log.Write(DiagnosticLevel.Info, "gamepad", DiagnosticEvents.VirtualGamepadOk, "virtual controller: " + verdict.Describe());
            return;
        }

        _log.Write(DiagnosticLevel.Warning, "gamepad", DiagnosticEvents.VirtualGamepadProblem, "virtual controller: " + verdict.Describe());
        ProblemFound?.Invoke();
    }
}
