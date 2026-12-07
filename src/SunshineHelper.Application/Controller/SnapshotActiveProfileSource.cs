using System.Threading;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Controller;

/// <summary>
/// Reads the profile in use from the session snapshot: the one the screen Ajustes switched to
/// (<see cref="ActiveEnvironment.ProfileId"/>, docs/adr/0018-trocar-perfil-no-meio-da-sessao.md)
/// or, before any switch, the one applied when the session began. The snapshot is already the
/// single record of the session, so there is no second place to keep in step.
/// </summary>
public sealed class SnapshotActiveProfileSource : IActiveProfileSource
{
    private readonly ISessionSnapshotStore _store;

    public SnapshotActiveProfileSource(ISessionSnapshotStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        _store = store;
    }

    public async ValueTask<string?> ReadActiveProfileIdAsync(CancellationToken cancellationToken)
    {
        string? content;
        try
        {
            content = await _store.ReadAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }

        if (content is null)
        {
            return null;
        }

        try
        {
            SessionSnapshot snapshot = SessionSnapshotSerializer.Deserialize(content);
            return snapshot.Active?.ProfileId ?? snapshot.ProfileId;
        }
        catch (SnapshotFormatException)
        {
            return null;
        }
    }
}
