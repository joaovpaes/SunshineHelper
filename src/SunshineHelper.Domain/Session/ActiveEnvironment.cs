using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Domain.Session;

/// <summary>
/// What is in effect during a session right now: the values the modules were last asked
/// to put in place, and the profile they came from. Changes when the user picks another
/// profile or adjusts a value from the overlay (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md).
/// </summary>
/// <remarks>
/// Only a description of the present, for the overlay, the Dashboard and the log. The
/// way back never reads it: the end of the session always returns to the state captured
/// before the stream began, whatever is active by then.
/// </remarks>
public sealed record ActiveEnvironment
{
    /// <summary>Profile the values came from; null when there was none.</summary>
    public string? ProfileId { get; init; }

    /// <summary>True once a value was changed by hand on the Adjust screen, so the
    /// values no longer match <see cref="ProfileId"/> exactly.</summary>
    public bool Adjusted { get; init; }

    public required DesiredEnvironment Environment { get; init; }

    /// <summary>The values <paramref name="profile"/> asks for, read against what the
    /// client asked for at the start of the session. Without <paramref name="client"/>
    /// (a snapshot written before ADR 0018), whatever follows the client is left alone.</summary>
    public static ActiveEnvironment FromProfile(ClientProfile profile, ClientRequest? client)
    {
        ArgumentNullException.ThrowIfNull(profile);

        return new ActiveEnvironment
        {
            ProfileId = profile.Id,
            Environment = DesiredEnvironmentResolver.Resolve(profile, client ?? new ClientRequest()),
        };
    }
}
