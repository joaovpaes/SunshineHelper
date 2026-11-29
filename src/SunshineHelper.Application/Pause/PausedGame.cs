using System.Text.Json;
using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Application.Pause;

/// <summary>
/// What <c>paused.json</c> holds while a game is frozen: enough to find the same process again
/// after a crash and unfreeze it (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md,
/// section 3). Written before freezing, deleted after unfreezing.
/// </summary>
public sealed record PausedGame
{
    public required int ProcessId { get; init; }

    public required string Name { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    /// <summary>True when it was frozen through the scheduled task (it runs as administrator).</summary>
    public bool Elevated { get; init; }

    public required DateTimeOffset PausedAt { get; init; }

    public ProcessIdentity ToIdentity() => new(ProcessId, Name, StartedAt);

    public static PausedGame From(ProcessIdentity process, bool elevated, DateTimeOffset pausedAt)
    {
        ArgumentNullException.ThrowIfNull(process);

        return new PausedGame
        {
            ProcessId = process.Id,
            Name = process.Name,
            StartedAt = process.StartedAt,
            Elevated = elevated,
            PausedAt = pausedAt,
        };
    }
}

/// <summary>Reads and writes <see cref="PausedGame"/> as JSON.</summary>
public static class PausedGameSerializer
{
    private static readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static string Serialize(PausedGame game) => JsonSerializer.Serialize(game, _options);

    /// <summary>The game in <paramref name="json"/>, or null when the text is not a valid record
    /// (the caller then forgets it: there is nothing it could safely unfreeze).</summary>
    public static PausedGame? TryDeserialize(string json)
    {
        try
        {
            var game = JsonSerializer.Deserialize<PausedGame>(json, _options);
            return game is { ProcessId: > 0, Name.Length: > 0 } ? game : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
