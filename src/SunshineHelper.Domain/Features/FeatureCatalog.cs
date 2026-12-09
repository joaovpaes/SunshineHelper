namespace SunshineHelper.Domain.Features;

/// <summary>One release switch the General screen can show. <see cref="TextKey"/> is the prefix of
/// the two UI strings (<c>TextKey.Name</c> and <c>TextKey.Hint</c>).</summary>
public sealed record FeatureDefinition(string Key, string TextKey);

/// <summary>The release switches this build ships with. Every key here must also have a line in
/// docs/interruptores.md (rule of the sh-padroes-codigo skill).</summary>
public static class FeatureCatalog
{
    /// <summary>Freeze the game before showing the overlay and find it by what Playnite says
    /// (ROADMAP Q2, docs/adr/0029-overlay-congela-antes-de-aparecer.md). One switch for the three parts.</summary>
    public const string FreezeFirstKey = "overlay.freezeFirst";

    /// <summary>The gate reopens a fullscreen Playnite that was already open, so the close combo finds
    /// the game's lineage (F-7, addendum 8 of docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md).</summary>
    public const string RestartOpenPlayniteKey = "launcher.restartOpenPlaynite";

    /// <summary>Mutes Playnite in the Windows mixer while a game runs in the stream (Q4,
    /// docs/adr/0063-silenciar-o-playnite-durante-o-jogo.md).</summary>
    public const string MutePlayniteDuringGameKey = "audio.mutePlayniteDuringGame";

    /// <summary>"Mark problem" in the tray and in the overlay: keeps two minutes of log, a picture of the
    /// main monitor and the current game (T3, docs/adr/0037-testes-manuais-medidos-pelo-app.md).</summary>
    public const string MarkProblemKey = "diagnostics.markProblem";

    /// <summary>Asks the game Playnite opened during the stream to close when the stream ends with "Quit"
    /// in Moonlight; never ends it (M35, addendum 9 of docs/adr/0016-fechar-jogo-pelo-controle.md).</summary>
    public const string CloseGameOnQuitKey = "session.closeGameOnQuit";

    /// <summary>Reads the controller of the overlay on a thread of its own, so a slow frame no longer
    /// delays or loses a button press (Q5b, ROADMAP Q5).</summary>
    public const string InputThreadKey = "overlay.inputThread";

    /// <summary>Puts a numbered event code in each log line (<c>area#2001: message</c>) so readers find an
    /// event by its code (M19, addendum of 2026-12-09 to docs/adr/0044-persistencia-de-dados-e-logs.md).</summary>
    public const string EventIdsKey = "diagnostics.eventIds";

    public static IReadOnlyList<FeatureDefinition> All { get; } =
    [
        new FeatureDefinition(FreezeFirstKey, "Feature.FreezeFirst"),
        new FeatureDefinition(RestartOpenPlayniteKey, "Feature.RestartOpenPlaynite"),
        new FeatureDefinition(MutePlayniteDuringGameKey, "Feature.MutePlayniteDuringGame"),
        new FeatureDefinition(MarkProblemKey, "Feature.MarkProblem"),
        new FeatureDefinition(CloseGameOnQuitKey, "Feature.CloseGameOnQuit"),
        new FeatureDefinition(InputThreadKey, "Feature.InputThread"),
        new FeatureDefinition(EventIdsKey, "Feature.EventIds"),
    ];
}
