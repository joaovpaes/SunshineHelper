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
/// <remarks>Blocks on the store's read: meant for the watcher's background loop, which runs on
/// the thread pool and reads a small local file once a second.</remarks>
public sealed class SnapshotActiveProfileSource : IActiveProfileSource
{
    private readonly ISessionSnapshotStore _store;

    public SnapshotActiveProfileSource(ISessionSnapshotStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        _store = store;
    }

    public string? ReadActiveProfileId()
    {
        string? content;
        try
        {
            content = _store.ReadAsync(CancellationToken.None).GetAwaiter().GetResult();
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
