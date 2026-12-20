using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.App.Services;

/// <summary>
/// The overlay in the app (docs/adr/0015-overlay-pelo-controle.md): a thin shell that gives
/// <see cref="OverlaySession"/> what only the app has — itself as <see cref="IOverlayServices"/>,
/// <see cref="WindowsOverlayDesktop"/> and <see cref="DispatcherOverlayClock"/>. The rules and the
/// order of the calls are in the session (ROADMAP Q1c), tested with fakes in
/// <c>tests/SunshineHelper.App.Tests/Overlay</c>.
/// </summary>
internal sealed class OverlayHost
{
    private readonly OverlaySession _session;

    public OverlayHost(IOverlayServices host)
    {
        var desktop = new WindowsOverlayDesktop(
            line => host.Log(DiagnosticLevel.Info, "overlay", DiagnosticEvents.OverlayAnimationCadence, line),
            line => host.Log(DiagnosticLevel.Info, "overlay", DiagnosticEvents.OverlayOpenSteps, line),
            () => new FeatureFlags(host.Settings).IsEnabled(FeatureCatalog.SmoothWindowKey));
        _session = new OverlaySession(host, desktop, new DispatcherOverlayClock(TimeProvider.System));
    }

    /// <summary>True while the overlay window is on screen, or while it is closing.</summary>
    public bool IsOpen => _session.IsOpen;

    /// <summary>What the overlay shows now (the <c>--ui-test</c> mode reads it).</summary>
    public OverlayProbe Probe => _session.Probe;

    /// <summary>A diagnostic package was made from here; the app window shows what was hidden.</summary>
    public event Action<CreatedPackage>? PackageCreated
    {
        add => _session.PackageCreated += value;
        remove => _session.PackageCreated -= value;
    }

    /// <summary>Opens the overlay. Does nothing when it is already open.</summary>
    public void Open() => _session.Open();

    /// <summary>Gets the window ready for the first opening (D-OVERLAY-PRIMEIRA-ABERTURA).</summary>
    public Task WarmUpAsync() => _session.WarmUpAsync();

    /// <summary>Closes the overlay.</summary>
    public void Close() => _session.Close();
}
