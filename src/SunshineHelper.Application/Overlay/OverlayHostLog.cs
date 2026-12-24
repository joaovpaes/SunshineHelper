using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Application.Overlay;

/// <summary>Lets <see cref="SafeFire"/> write through the overlay host's own log.</summary>
internal sealed class OverlayHostLog(IOverlayServices host) : IDiagnosticLog
{
    public void Write(DiagnosticLevel level, string area, string message) => host.Log(level, area, message);
}
