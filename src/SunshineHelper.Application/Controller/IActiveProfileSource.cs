namespace SunshineHelper.Application.Controller;

/// <summary>Which profile is in use in the session right now, so the controller watcher can
/// use that profile's combos (docs/adr/0020-combos-por-perfil-e-gravacao-pelo-overlay.md).</summary>
public interface IActiveProfileSource
{
    /// <summary>The id of the profile in use, or null when there is no session, no profile was
    /// identified, or it cannot be read. Called from the watcher's loop about once a second;
    /// the loop never waits on it (a read still running is picked up on a later pass).</summary>
    ValueTask<string?> ReadActiveProfileIdAsync(CancellationToken cancellationToken);
}
