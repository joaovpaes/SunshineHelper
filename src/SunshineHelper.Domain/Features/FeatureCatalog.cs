namespace SunshineHelper.Domain.Features;

/// <summary>Where a switch sits on the General screen (PV0b, addendum of docs/adr/0039-processo-de-codigo.md).</summary>
public enum FeatureGroup
{
    /// <summary>A launch switch already proven on a device: on by default, off the screen, removed by PV13.</summary>
    Proven,

    /// <summary>A launch switch still waiting for the device test: off by default, in "Features in testing".</summary>
    Testing,

    /// <summary>A permanent preference of the person: stays, in "Features".</summary>
    Preference,

    /// <summary>A permanent preference too: the main switch of the "Game stores" card, above its stores (E24d).</summary>
    Stores,

    /// <summary>A permanent tool for tests and diagnosis: stays, in "Debug".</summary>
    Debug,
}

/// <summary>One switch the General screen can show. <see cref="TextKey"/> is the prefix of
/// the two UI strings (<c>TextKey.Name</c> and <c>TextKey.Hint</c>).</summary>
/// <param name="OnByDefault">The state when the key is missing from the file (decided per release, ADR 0040; PV0 of
/// 2026-12-21 turns on every switch proven on a device, all but "Mark problem").</param>
/// <param name="Group">The card of the General screen; a new launch switch is <see cref="FeatureGroup.Testing"/>.</param>
public sealed record FeatureDefinition(string Key, string TextKey, bool OnByDefault = false, FeatureGroup Group = FeatureGroup.Proven);

/// <summary>The release switches this build ships with. Every key here must also have a line in
/// docs/interruptores.md (rule of the sh-padroes-codigo skill).</summary>
public static class FeatureCatalog
{
    /// <summary>Mutes Playnite in the Windows mixer while a game runs in the stream (Q4,
    /// docs/adr/0063-silenciar-o-playnite-durante-o-jogo.md).</summary>
    public const string MutePlayniteDuringGameKey = "audio.mutePlayniteDuringGame";

    /// <summary>"Mark problem" in the tray and in the overlay: keeps two minutes of log, a picture of the
    /// main monitor and the current game (T3, docs/adr/0037-testes-manuais-medidos-pelo-app.md).</summary>
    public const string MarkProblemKey = "diagnostics.markProblem";

    /// <summary>Puts a numbered event code in each log line (<c>area#2001: message</c>) so readers find an
    /// event by its code (M19, addendum of 2026-12-09 to docs/adr/0044-persistencia-de-dados-e-logs.md).</summary>
    public const string EventIdsKey = "diagnostics.eventIds";

    /// <summary>The stores' programs open silently when the session starts and the ones the app opened are asked to quit
    /// 5 minutes after it ends (E24, addendum E24 of docs/adr/0034-transicoes-sem-windows.md).</summary>
    public const string SilentLaunchersKey = "transitions.silentLaunchers";

    /// <summary>The taskbar hides by itself during the stream session and comes back as it was at the end (E25a, addendum
    /// E25 of docs/adr/0034-transicoes-sem-windows.md).</summary>
    public const string HideTaskbarKey = "transitions.hideTaskbar";

    /// <summary>A black window of the app stays just above the desktop during the stream session (E25b, addendum E25 of
    /// docs/adr/0034-transicoes-sem-windows.md).</summary>
    public const string SessionBackdropKey = "transitions.blackBackdrop";

    /// <summary>The mouse pointer is hidden during the stream session, on the PC and in the stream, and the person's
    /// pointers come back at the end (I41, docs/adr/0066-ocultar-o-mouse-na-transmissao.md).</summary>
    public const string HideCursorKey = "transitions.hideCursor";

    /// <summary>A game the person asked to close and that has had no window for 45 s is ended (CE1, addendum 14 of
    /// docs/adr/0016-fechar-jogo-pelo-controle.md).</summary>
    public const string EndStuckGameKey = "closeGame.endStuck";

    /// <summary>A curtain that takes long shows a way out, on B (CE2, addendum of docs/adr/0034-transicoes-sem-windows.md).</summary>
    public const string CurtainExitKey = "transitions.curtainExit";

    /// <summary>What Playnite opened in the stream and keeps it open after "End session" is closed too (CE3, addendum CE3 of
    /// docs/adr/0068-encerrar-sessao-pelo-overlay.md).</summary>
    public const string EndLeftoversKey = "closeGame.endLeftovers";

    /// <summary>Y on the overlay's Windows tab also ends a program that was open before the stream, after its own question (CE4,
    /// addendum 9 of docs/adr/0021-tela-janelas-do-overlay.md).</summary>
    public const string EndOpenedBeforeKey = "overlay.endOpenedBefore";

    /// <summary>"Desktop mode" on the overlay's Problem tab: shows Windows during the stream, to fix an error (CE5,
    /// docs/adr/0070-modo-desktop-para-corrigir-erros.md).</summary>
    public const string DesktopModeKey = "overlay.desktopMode";

    public static IReadOnlyList<FeatureDefinition> All { get; } =
    [
        new FeatureDefinition(MutePlayniteDuringGameKey, "Feature.MutePlayniteDuringGame", OnByDefault: true, Group: FeatureGroup.Preference),
        new FeatureDefinition(MarkProblemKey, "Feature.MarkProblem", Group: FeatureGroup.Debug),
        new FeatureDefinition(EventIdsKey, "Feature.EventIds", OnByDefault: true, Group: FeatureGroup.Debug),
        new FeatureDefinition(SilentLaunchersKey, "Feature.SilentLaunchers", OnByDefault: true, Group: FeatureGroup.Stores),
        new FeatureDefinition(HideTaskbarKey, "Feature.HideTaskbar", OnByDefault: true, Group: FeatureGroup.Preference),
        new FeatureDefinition(SessionBackdropKey, "Feature.SessionBackdrop", OnByDefault: true, Group: FeatureGroup.Preference),
        new FeatureDefinition(HideCursorKey, "Feature.HideCursor", OnByDefault: true, Group: FeatureGroup.Preference),
        new FeatureDefinition(EndStuckGameKey, "Feature.EndStuckGame", Group: FeatureGroup.Testing),
        new FeatureDefinition(CurtainExitKey, "Feature.CurtainExit", Group: FeatureGroup.Testing),
        new FeatureDefinition(EndLeftoversKey, "Feature.EndLeftovers", Group: FeatureGroup.Testing),
        new FeatureDefinition(EndOpenedBeforeKey, "Feature.EndOpenedBefore", Group: FeatureGroup.Testing),
        new FeatureDefinition(DesktopModeKey, "Feature.DesktopMode", Group: FeatureGroup.Testing),
    ];

    /// <summary>The switches of one card of the General screen, in catalog order.</summary>
    public static IReadOnlyList<FeatureDefinition> InGroup(FeatureGroup group) => [.. All.Where(f => f.Group == group)];

    /// <summary>The state of a key the file does not mention: the catalog default; unknown keys are off.</summary>
    public static bool IsOnByDefault(string key) => All.Any(f => f.Key == key && f.OnByDefault);
}
