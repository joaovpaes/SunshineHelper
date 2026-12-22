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
    /// <summary>Freeze the game before showing the overlay and find it by what Playnite says
    /// (ROADMAP Q2, docs/adr/0029-overlay-congela-antes-de-aparecer.md). One switch for the three parts.</summary>
    public const string FreezeFirstKey = "overlay.freezeFirst";

    /// <summary>The gate reopens a fullscreen Playnite that was already open, so the close combo finds
    /// the game's lineage (F-7, addendum 8 of docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md).</summary>
    public const string RestartOpenPlayniteKey = "launcher.restartOpenPlaynite";

    /// <summary>The gate also reopens a desktop Playnite that was already open, which would otherwise open the fullscreen
    /// one outside the gate's lineage, so "Quit" in Moonlight closes it (D-STREAM-NAO-PARA, addendum 10 of
    /// docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md).</summary>
    public const string RestartDesktopPlayniteKey = "launcher.restartDesktopPlaynite";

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

    /// <summary>"Back to Playnite" on the overlay's home screen: Playnite runs again and comes to the
    /// front, the game stays frozen until it is back in front (E19c-1, addendum of
    /// docs/adr/0021-tela-janelas-do-overlay.md).</summary>
    public const string BackToPlayniteKey = "overlay.backToPlaynite";

    /// <summary>The card of the overlay's home screen: the open game with its cover and for how long the stream
    /// has been on (E27a).</summary>
    public const string NowPlayingKey = "overlay.nowPlaying";

    /// <summary>The "RTSS is closed" row of the overlay's home screen, with A to open it (E27b).</summary>
    public const string RtssWarningKey = "overlay.rtssWarning";

    /// <summary>"Close the game" on the overlay's home screen: asks the game to close (as the X does),
    /// a second choice ends it (E19c-2, addendum 10 of docs/adr/0016-fechar-jogo-pelo-controle.md).</summary>
    public const string CloseGameFromOverlayKey = "overlay.closeGame";

    /// <summary>The Playnite extension also tells the app "game starting", "start cancelled" and "game stopped", and
    /// sends the cover's path (E12b, docs/adr/0035-extensao-do-playnite-em-csharp.md). The extension reads this key from
    /// <c>settings.json</c> itself, so the name must not change.</summary>
    public const string PlayniteNoticesKey = "playnite.notices";

    /// <summary>During the stream session the Playnite extension keeps Playnite on screen when a game starts, brings it
    /// back when the game closes, leaves the launchers open and mutes the menu music; at the end it puts the person's
    /// values back (E12c, ADR 0034 table; addendum E12c of docs/adr/0035-extensao-do-playnite-em-csharp.md).</summary>
    public const string PlayniteSessionSettingsKey = "playnite.sessionSettings";

    /// <summary>"Restore the PC" in Playnite's main menu (E12d): the extension drops <c>playnite-rescue.json</c> and the app
    /// runs "Restore now". The extension reads this key from <c>settings.json</c> itself (it shows the menu item only
    /// with it on), so the name must not change (addendum E12d of docs/adr/0035-extensao-do-playnite-em-csharp.md).</summary>
    public const string PlayniteRescueMenuKey = "playnite.rescueMenu";

    /// <summary>The transition curtain covers the screen while the stream connects and while a game starts or closes
    /// (E23, docs/adr/0034-transicoes-sem-windows.md). Game start needs <see cref="PlayniteNoticesKey"/> too.</summary>
    public const string CurtainKey = "transitions.curtain";

    /// <summary>The gate deletes Playnite's leftover safe-start marker before opening a closed Playnite, so the safe-mode
    /// question never blocks the stream (D-PLAYNITE-SAFEMODE, addendum 9 of
    /// docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md).</summary>
    public const string ClearPlayniteSafeStartKey = "launcher.clearPlayniteSafeStart";

    /// <summary>The stores' programs open silently when the session starts and the ones the app opened are asked to quit
    /// 5 minutes after it ends (E24, addendum E24 of docs/adr/0034-transicoes-sem-windows.md).</summary>
    public const string SilentLaunchersKey = "transitions.silentLaunchers";

    /// <summary>The taskbar hides by itself during the stream session and comes back as it was at the end (E25a, addendum
    /// E25 of docs/adr/0034-transicoes-sem-windows.md).</summary>
    public const string HideTaskbarKey = "transitions.hideTaskbar";

    /// <summary>A black window of the app stays just above the desktop during the stream session (E25b, addendum E25 of
    /// docs/adr/0034-transicoes-sem-windows.md).</summary>
    public const string SessionBackdropKey = "transitions.blackBackdrop";

    /// <summary>A few moments after a game opens or closes in the stream, a Playnite in front is told it is the active
    /// program, so it takes the controller again (D-PLAYNITE-CONTROLE-SAIDA, addendum of
    /// docs/adr/0035-extensao-do-playnite-em-csharp.md).</summary>
    public const string ReactivatePlayniteKey = "playnite.reactivate";

    /// <summary>While the overlay is open, Playnite is told it is not the active program, so the overlay's buttons do not
    /// also reach it after a change of the screen; it is told it is active again when the overlay closes over it
    /// (D-OVERLAY-PLAYNITE-ENTRADA, addendum of docs/adr/0035-extensao-do-playnite-em-csharp.md).</summary>
    public const string QuietPlayniteKey = "playnite.quietUnderOverlay";

    /// <summary>The Playnite extension holds back the press of LS and of RS for a moment while the stream session is on, so
    /// the overlay's combo (LS + RS) never reaches Playnite's filter panels; one stick alone goes through a moment later,
    /// as always. The extension reads this key from <c>settings.json</c> itself, so the name must not change
    /// (D-OVERLAY-PLAYNITE-ENTRADA, addendum 3 of docs/adr/0035-extensao-do-playnite-em-csharp.md).</summary>
    public const string HoldStickComboKey = "playnite.holdStickCombo";

    /// <summary>At the start of the stream, while the PC sees no controller, a card at the top right asks to move a stick;
    /// it goes away when a controller is recognized or after a minute (I33, addendum I33 of
    /// docs/adr/0015-overlay-pelo-controle.md).</summary>
    public const string ControllerNoticeKey = "session.controllerNotice";

    /// <summary>A row of the overlay's home screen shows or hides RTSS's statistics over the game; they go back as they
    /// were when the stream ends (I32, addendum I32 of docs/adr/0015-overlay-pelo-controle.md).</summary>
    public const string RtssOsdToggleKey = "overlay.rtssOsd";

    /// <summary>Over a game that runs as administrator, one run of the task freezes it and brings the overlay to the
    /// front; the window opens unseen and slides in when that run answered (D-OVERLAY-ADMIN-FLUIDEZ, section 8 of
    /// docs/adr/0017-fechar-jogo-de-administrador.md).</summary>
    public const string FreezeAndFrontKey = "overlay.freezeAndFrontInOneRun";

    /// <summary>The key that lets the overlay take the front is sent before the game is frozen: some games,
    /// frozen, held it for ~630 ms (D-OVERLAY-PRIMEIRA-ABERTURA, addendum of docs/adr/0029).</summary>
    public const string UnlockBeforeFreezeKey = "overlay.unlockBeforeFreeze";

    /// <summary>When a stream starts, the overlay window is shown once outside the screen, so the first opening
    /// over a game does not pay for it (D-OVERLAY-PRIMEIRA-ABERTURA, addendum 3 of docs/adr/0029).</summary>
    public const string WarmUpWindowKey = "overlay.warmUpWindow";

    /// <summary>Windows, not WPF, mixes the overlay with the game behind it, so its frames are not copied back from the
    /// graphics card and the slides keep up with the screen (D-OVERLAY-PAUSA-QUADROS, addendum of
    /// docs/adr/0015-overlay-pelo-controle.md).</summary>
    public const string SmoothWindowKey = "overlay.smoothWindow";

    /// <summary>The game is found while the overlay combo is held, and the opening only checks that it is still the
    /// same program (PV2, D-OVERLAY-PRIMEIRA-ABERTURA, addendum 4 of docs/adr/0029).</summary>
    public const string PrepareWhileHeldKey = "overlay.prepareWhileHeld";

    /// <summary>Over a game frozen before the overlay shows, the overlay window is opaque and shows a picture of the frozen
    /// game under its veil: with FreeSync the screen no longer follows the stopped game, so the slides keep up with the
    /// screen (PV2, D-OVERLAY-PAUSA-QUADROS, addendum 2 of docs/adr/0015-overlay-pelo-controle.md).</summary>
    public const string CoverGameKey = "overlay.coverGame";

    /// <summary>The mouse pointer is hidden during the stream session, on the PC and in the stream, and the person's
    /// pointers come back at the end (I41, docs/adr/0066-ocultar-o-mouse-na-transmissao.md).</summary>
    public const string HideCursorKey = "transitions.hideCursor";

    /// <summary>"Create profile" on the overlay for a device that has none and streams with the default profile (I42,
    /// addendum of docs/adr/0023-salvar-no-perfil-pelo-overlay.md).</summary>
    public const string CreateProfileKey = "overlay.createProfile";

    /// <summary>"End session" on the overlay's home screen: asks the game and then Playnite to close, and the stream ends
    /// (I43a, docs/adr/0068-encerrar-sessao-pelo-overlay.md).</summary>
    public const string EndSessionKey = "overlay.endSession";

    public static IReadOnlyList<FeatureDefinition> All { get; } =
    [
        new FeatureDefinition(FreezeFirstKey, "Feature.FreezeFirst", OnByDefault: true),
        new FeatureDefinition(RestartOpenPlayniteKey, "Feature.RestartOpenPlaynite", OnByDefault: true),
        new FeatureDefinition(MutePlayniteDuringGameKey, "Feature.MutePlayniteDuringGame", OnByDefault: true, Group: FeatureGroup.Preference),
        new FeatureDefinition(MarkProblemKey, "Feature.MarkProblem", Group: FeatureGroup.Debug),
        new FeatureDefinition(CloseGameOnQuitKey, "Feature.CloseGameOnQuit", OnByDefault: true),
        new FeatureDefinition(InputThreadKey, "Feature.InputThread", OnByDefault: true),
        new FeatureDefinition(EventIdsKey, "Feature.EventIds", OnByDefault: true, Group: FeatureGroup.Debug),
        new FeatureDefinition(BackToPlayniteKey, "Feature.BackToPlaynite", OnByDefault: true),
        new FeatureDefinition(CloseGameFromOverlayKey, "Feature.CloseGameFromOverlay", OnByDefault: true),
        new FeatureDefinition(NowPlayingKey, "Feature.NowPlaying", OnByDefault: true),
        new FeatureDefinition(RtssWarningKey, "Feature.RtssWarning", OnByDefault: true),
        new FeatureDefinition(PlayniteNoticesKey, "Feature.PlayniteNotices", OnByDefault: true),
        new FeatureDefinition(PlayniteSessionSettingsKey, "Feature.PlayniteSessionSettings", OnByDefault: true),
        new FeatureDefinition(PlayniteRescueMenuKey, "Feature.PlayniteRescueMenu", OnByDefault: true),
        new FeatureDefinition(CurtainKey, "Feature.Curtain", OnByDefault: true),
        new FeatureDefinition(ClearPlayniteSafeStartKey, "Feature.ClearPlayniteSafeStart", OnByDefault: true),
        new FeatureDefinition(SilentLaunchersKey, "Feature.SilentLaunchers", OnByDefault: true, Group: FeatureGroup.Preference),
        new FeatureDefinition(HideTaskbarKey, "Feature.HideTaskbar", OnByDefault: true, Group: FeatureGroup.Preference),
        new FeatureDefinition(SessionBackdropKey, "Feature.SessionBackdrop", OnByDefault: true, Group: FeatureGroup.Preference),
        new FeatureDefinition(ReactivatePlayniteKey, "Feature.ReactivatePlaynite", OnByDefault: true),
        new FeatureDefinition(QuietPlayniteKey, "Feature.QuietPlaynite", OnByDefault: true),
        new FeatureDefinition(HoldStickComboKey, "Feature.HoldStickCombo", OnByDefault: true),
        new FeatureDefinition(RestartDesktopPlayniteKey, "Feature.RestartDesktopPlaynite", OnByDefault: true),
        new FeatureDefinition(ControllerNoticeKey, "Feature.ControllerNotice", OnByDefault: true),
        new FeatureDefinition(RtssOsdToggleKey, "Feature.RtssOsd", OnByDefault: true),
        new FeatureDefinition(FreezeAndFrontKey, "Feature.FreezeAndFront", OnByDefault: true),
        new FeatureDefinition(UnlockBeforeFreezeKey, "Feature.UnlockBeforeFreeze", OnByDefault: true),
        new FeatureDefinition(WarmUpWindowKey, "Feature.WarmUpWindow", OnByDefault: true),
        new FeatureDefinition(SmoothWindowKey, "Feature.SmoothWindow", OnByDefault: true),
        new FeatureDefinition(PrepareWhileHeldKey, "Feature.PrepareWhileHeld", OnByDefault: true),
        new FeatureDefinition(CoverGameKey, "Feature.CoverGame", OnByDefault: true),
        new FeatureDefinition(HideCursorKey, "Feature.HideCursor", OnByDefault: true, Group: FeatureGroup.Preference),
        new FeatureDefinition(CreateProfileKey, "Feature.CreateProfile", OnByDefault: true),
        new FeatureDefinition(EndSessionKey, "Feature.EndSession", OnByDefault: true),
    ];

    /// <summary>The switches of one card of the General screen, in catalog order.</summary>
    public static IReadOnlyList<FeatureDefinition> InGroup(FeatureGroup group) => [.. All.Where(f => f.Group == group)];

    /// <summary>The state of a key the file does not mention: the catalog default; unknown keys are off.</summary>
    public static bool IsOnByDefault(string key) => All.Any(f => f.Key == key && f.OnByDefault);
}
