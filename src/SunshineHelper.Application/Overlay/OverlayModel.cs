using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>The quick actions of the overlay, in the order they are drawn: the ones of the home screen first,
/// then the ones of the Problem tab (I30, addendum of docs/adr/0015-overlay-pelo-controle.md). The other screens are tabs (<see cref="OverlayScreen"/>), reached with LB and RB.</summary>
public enum OverlayItem
{
    /// <summary>RTSS is closed and the profile caps the frame rate (E27b): the warning, first in the list and
    /// only drawn while there is something to say.</summary>
    OpenRtss,

    /// <summary>Bring Playnite to the front, the game kept frozen (E19c-1); behind a release switch.</summary>
    BackToPlaynite,

    /// <summary>Close the game from the overlay, after a question (E19c-2); behind a release switch.</summary>
    CloseGame,

    /// <summary>Close the game and Playnite so that the stream ends, after a question (I43a); only drawn with its release
    /// switch on, and greyed out when the stream did not start through the launch-wait gate.</summary>
    EndSession,

    /// <summary>Put the screen back to how it was before the stream, now, with the stream going on.</summary>
    Restore,

    /// <summary>Make a diagnostic package, without leaving the stream (ADR 0038).</summary>
    Package,

    /// <summary>Keep the evidence of a problem (T3, ADR 0037); only drawn with its release switch on.</summary>
    MarkProblem,
}

/// <summary>What the overlay's window must do after a press.</summary>
public enum OverlayRequest
{
    None,

    /// <summary>Close the overlay.</summary>
    Close,

    /// <summary>Restore the environment now (the user confirmed).</summary>
    RestoreNow,

    /// <summary>Put <see cref="OverlayModel.PendingChange"/> in place now, from the Profiles or
    /// Adjust screen. The model ignores every press until <see cref="OverlayModel.ChangeFinished"/>.</summary>
    ApplyChange,

    /// <summary>Close the overlay, give the focus back to the game and send
    /// <see cref="OverlayModel.PendingShortcut"/> (docs/adr/0015-overlay-pelo-controle.md, PR H).</summary>
    SendShortcut,

    /// <summary>Write <see cref="ControlModel.PendingEdit"/> to the settings now, from the Controle
    /// screen. The model ignores every press until <see cref="OverlayModel.ControlSaveFinished"/>.</summary>
    SaveControl,

    /// <summary>Close the overlay and put <see cref="OverlayModel.PendingWindow"/> in front
    /// (docs/adr/0021-tela-janelas-do-overlay.md).</summary>
    BringWindowToFront,

    /// <summary>Write what the Adjust screen changed into the profile in use (confirmed on screen,
    /// docs/adr/0023-salvar-no-perfil-pelo-overlay.md).</summary>
    SaveProfile,

    /// <summary>Make the profile of <see cref="OverlayModel.NewProfile"/> (confirmed on screen, I42).</summary>
    CreateProfile,

    /// <summary>Ask <see cref="OverlayModel.PendingWindow"/> to close (confirmed on screen).</summary>
    CloseWindow,

    /// <summary>End the program of <see cref="OverlayModel.PendingWindow"/> (confirmed on screen).</summary>
    EndWindow,

    /// <summary>Make a diagnostic package in the background: the overlay keeps answering.</summary>
    CreatePackage,

    /// <summary>Keep the evidence of a problem in the background: the overlay keeps answering.</summary>
    MarkProblem,

    /// <summary>Close the overlay and put Playnite in front; the game stays frozen (E19c-1).</summary>
    BackToPlaynite,

    /// <summary>The question "Close the game?" was answered with A: let the game run, close the overlay and ask the game to close (E19c-2).</summary>
    CloseGame,

    /// <summary>The question "End the session?" was answered with A (I43a).</summary>
    EndSession,

    /// <summary>A on the "RTSS is closed" row: start RTSS (E27b).</summary>
    OpenRtss,

    /// <summary>A on the RTSS telemetry row of the "Settings and features" tab: show the statistics if hidden, hide them
    /// if shown (I32, moved there by I41b).</summary>
    ToggleRtssOsd,

    /// <summary>A on the Mouse row of the "Settings and features" tab: show the pointer if hidden, hide it if shown
    /// (I41b).</summary>
    ToggleMouse,
}

/// <summary>What the home screen says about RTSS (E27b).</summary>
public enum RtssWarning
{
    /// <summary>Nothing to say: RTSS is open, or the profile does not cap the frame rate.</summary>
    None,

    /// <summary>RTSS is closed and the overlay can start it.</summary>
    CanOpen,

    /// <summary>RTSS is closed and there is no way to start it without administrator.</summary>
    CannotOpen,
}

/// <summary>The screens of the overlay that work with the controller.</summary>
public enum OverlayScreen
{
    Home,
    Profiles,
    Adjust,
    Shortcuts,
    Control,
    Windows,

    /// <summary>The Problem tab: restore the PC, make a diagnostic package and keep the evidence of a problem.</summary>
    Problem,
}

/// <summary>
/// The home screen of the overlay as a state machine (docs/adr/0015-overlay-pelo-controle.md,
/// PR F): which row is selected, and the confirmation of "Restore now". Profiles and Adjust
/// (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md) are screens of their own, available once
/// <see cref="Configure"/> gives them their data. Shortcuts (PR H) is a screen of its own too and
/// does not depend on the session, and neither does Windows (docs/adr/0021-tela-janelas-do-overlay.md).
/// Pure, so every press is tested without a window.
/// </summary>
public sealed class OverlayModel
{
    private static readonly OverlayItem[] _home =
    [
        OverlayItem.OpenRtss,
        OverlayItem.BackToPlaynite,
        OverlayItem.CloseGame,
        OverlayItem.EndSession,
    ];

    private static readonly OverlayItem[] _problem =
    [
        OverlayItem.Restore,
        OverlayItem.Package,
        OverlayItem.MarkProblem,
    ];

    private static readonly OverlayItem[] _all = [.. _home, .. _problem];

    /// <summary>The tabs, in the order of the prototype; LB and RB walk them.</summary>
    private static readonly OverlayScreen[] _tabs =
    [
        OverlayScreen.Home,
        OverlayScreen.Profiles,
        OverlayScreen.Adjust,
        OverlayScreen.Windows,
        OverlayScreen.Shortcuts,
        OverlayScreen.Control,
        OverlayScreen.Problem,
    ];

    public OverlayModel()
    {
        Selected = FirstAvailable();
    }

    /// <summary>Every quick action, in screen order.</summary>
    public static IReadOnlyList<OverlayItem> Items => _all;

    /// <summary>The quick actions of one screen, in screen order; empty for the screens without them.</summary>
    public static IReadOnlyList<OverlayItem> ItemsOf(OverlayScreen screen) => screen switch
    {
        OverlayScreen.Home => _home,
        OverlayScreen.Problem => _problem,
        _ => [],
    };

    /// <summary>Every tab, in screen order.</summary>
    public static IReadOnlyList<OverlayScreen> Tabs => _tabs;

    /// <summary>The selected entry, or null when nothing can be selected.</summary>
    public OverlayItem? Selected { get; private set; }

    /// <summary>True while the "Restore now?" question is on screen.</summary>
    public bool Confirming { get; private set; }

    /// <summary>The screen on show.</summary>
    public OverlayScreen Screen { get; private set; }

    /// <summary>The Profiles screen; null while the session is not known.</summary>
    public ProfilesModel? Profiles { get; private set; }

    /// <summary>The Adjust screen; null while the session is not known.</summary>
    public AdjustModel? Adjust { get; private set; }

    /// <summary>The "Create the profile?" question on screen (I42): what is about to be made. Null when it is not.</summary>
    public DeviceProfilePlan? NewProfile { get; private set; }

    /// <summary>The Shortcuts screen; null until <see cref="ConfigureShortcuts"/>.</summary>
    public ShortcutsModel? Shortcuts { get; private set; }

    /// <summary>The Windows screen; null until <see cref="ConfigureWindows"/>.</summary>
    public WindowsModel? Windows { get; private set; }

    /// <summary>The window a Windows-screen request is about; null otherwise.</summary>
    public DesktopWindow? PendingWindow => Windows?.Target;

    /// <summary>The Controle screen; null until <see cref="ConfigureControl"/>.</summary>
    public ControlModel? Control { get; private set; }

    /// <summary>True while a recording on the Controle screen holds the controller's buttons:
    /// the window keeps the watcher's combos suspended and feeds <see cref="FeedControl"/>
    /// instead of navigating.</summary>
    public bool ControlSuspendsCombos => Screen == OverlayScreen.Control && Control?.SuspendsCombos == true;

    /// <summary>What <see cref="OverlayRequest.SendShortcut"/> asked for; null otherwise.</summary>
    public KeyShortcut? PendingShortcut { get; private set; }

    /// <summary>What <see cref="OverlayRequest.ApplyChange"/> asked for; null otherwise.</summary>
    public ActiveEnvironment? PendingChange { get; private set; }

    /// <summary>True from the moment a change is asked for until <see cref="ChangeFinished"/>:
    /// the window shows "Applying" and the presses are ignored.</summary>
    public bool IsBusy { get; private set; }

    /// <summary>Something was asked for and nobody said yet how it ended: a change, a save of the controller or a window.
    /// Until then the screen that asked takes no press, B included.</summary>
    public bool IsWaiting => IsBusy || Control is { IsSaving: true } || Windows is { IsBusy: true };

    /// <summary>True once <see cref="ConfigurePackage"/> was called.</summary>
    private bool _canPackage;

    /// <summary>True once <see cref="ConfigureMarkProblem"/> was called (the switch is on).</summary>
    private bool _canMarkProblem;

    /// <summary>True once <see cref="ConfigureBackToPlaynite"/> was called (the switch is on).</summary>
    private bool _canBackToPlaynite;

    /// <summary>True once <see cref="ConfigureCloseGame"/> was called (the switch is on).</summary>
    private bool _canCloseGame;

    /// <summary>True once <see cref="ConfigureEndSession"/> was called (the switch is on).</summary>
    private bool _hasEndSession;

    /// <summary>True once <see cref="ConfigureRtssOsd"/> was called (the switch is on).</summary>
    private bool _hasRtssOsd;

    /// <summary>True once <see cref="ConfigureMouse"/> was called (the switch is on).</summary>
    private bool _hasMouse;

    /// <summary>Whether this session hides the mouse pointer now (I41b); null while no session could undo a change.</summary>
    public bool? CursorHidden { get; private set; }

    /// <summary>Whether RTSS shows its statistics over the game (I32); null while RTSS is closed or the
    /// stream session could not undo a change.</summary>
    public bool? RtssOsd { get; private set; }

    /// <summary>True while the "Close the game?" question is on screen (E19c-2).</summary>
    public bool ConfirmingCloseGame { get; private set; }

    /// <summary>Whether the stream can be ended from here (I43a); null until it was read.</summary>
    public bool? CanEndSession { get; private set; }

    /// <summary>True while the "End the session?" question is on screen (I43a).</summary>
    public bool ConfirmingEndSession { get; private set; }

    /// <summary>True once the environment was restored from here: there is nothing left to
    /// restore, and the stream goes on without the profile.</summary>
    public bool Restored { get; private set; }

    /// <summary>What the home screen says about RTSS (E27b).</summary>
    public RtssWarning Rtss { get; private set; }

    /// <summary>Puts up or takes down the RTSS row. It never takes the focus by itself.</summary>
    public void ShowRtss(RtssWarning warning)
    {
        Rtss = warning;
        if (Selected is not { } current || !IsAvailable(current))
        {
            Selected = FirstAvailable();
        }
    }

    /// <summary>Whether the window draws the row: the RTSS one only while there is a warning.</summary>
    public bool IsVisible(OverlayItem item) => item switch
    {
        OverlayItem.OpenRtss => Rtss != RtssWarning.None && !Restored,
        OverlayItem.MarkProblem => _canMarkProblem,
        OverlayItem.EndSession => _hasEndSession,
        _ => true,
    };

    /// <summary>Whether a quick action works in this version. Restore only works while there is
    /// something to restore.</summary>
    public bool IsAvailable(OverlayItem item) => item switch
    {
        OverlayItem.OpenRtss => Rtss == RtssWarning.CanOpen && !Restored,
        OverlayItem.Package => _canPackage,
        OverlayItem.Restore => !Restored,
        OverlayItem.BackToPlaynite => _canBackToPlaynite,
        OverlayItem.CloseGame => _canCloseGame,
        OverlayItem.EndSession => _hasEndSession && CanEndSession == true && !Restored,
        OverlayItem.MarkProblem => _canMarkProblem,
        _ => false,
    };

    /// <summary>Whether a tab works now. Profiles, Adjust and Control need the session still on.</summary>
    public bool IsAvailable(OverlayScreen tab) => tab switch
    {
        OverlayScreen.Home => true,
        OverlayScreen.Shortcuts => Shortcuts is not null,
        OverlayScreen.Control => !Restored && Control is not null,
        OverlayScreen.Windows => Windows is not null,
        OverlayScreen.Problem => true,
        OverlayScreen.Profiles => !Restored && Profiles is not null,
        OverlayScreen.Adjust => !Restored && Adjust is not null,
        _ => false,
    };

    /// <summary>Gives the Profiles and Adjust screens their data, which makes them available.
    /// Called when the overlay opens, with the session on disk.</summary>
    public void Configure(ProfilesModel? profiles, AdjustModel? adjust)
    {
        Profiles = profiles;
        Adjust = adjust;
        ConfigureFeatures();
        Selected = FirstAvailable();
    }

    /// <summary>Lets a device without a profile get one, from the Profiles tab and from X on the "Settings and
    /// features" tab (I42). Called after <see cref="Configure"/> on every opening.</summary>
    public void ConfigureNewProfile(string? defaultProfileId)
    {
        Profiles?.OfferNewProfile();
        Adjust?.OfferNewProfile(defaultProfileId);
    }

    /// <summary>Called by the window once the device has a profile, or once it turned out not to be possible: both
    /// screens show the profiles now in the settings.</summary>
    /// <param name="inUse">What the session uses now; null when it kept the profile it had.</param>
    public void ProfileCreated(IReadOnlyList<ClientProfile> profiles, ActiveEnvironment? inUse)
    {
        ProfileSaved(profiles);
        Profiles?.MarkDeviceProfile();
        if (inUse is not null)
        {
            Profiles?.MarkApplied(inUse);
            Adjust?.MarkApplied(inUse);
        }
    }

    /// <summary>Gives the Shortcuts screen its list, which makes it available. Unlike Profiles
    /// and Adjust it does not depend on the session, so it works after a restore too.</summary>
    public void ConfigureShortcuts(ShortcutsModel? shortcuts)
    {
        Shortcuts = shortcuts;
        Selected = FirstAvailable();
    }

    /// <summary>Gives the Windows screen its list, which makes it available. Like Shortcuts it
    /// works without a session (finishing a program then needs a stream, see the rules).</summary>
    public void ConfigureWindows(WindowsModel? windows)
    {
        Windows = windows;
        Selected = FirstAvailable();
    }

    /// <summary>Gives the Controle screen its data, which makes it available.</summary>
    public void ConfigureControl(ControlModel? control)
    {
        Control = control;
        Selected = FirstAvailable();
    }

    /// <summary>Makes the diagnostic package entry available. It does not depend on the
    /// session.</summary>
    public void ConfigurePackage()
    {
        _canPackage = true;
        Selected = FirstAvailable();
    }

    /// <summary>Makes the "Mark problem" entry available. Called only with the switch on; it does
    /// not depend on the session.</summary>
    public void ConfigureMarkProblem()
    {
        _canMarkProblem = true;
        Selected = FirstAvailable();
    }

    /// <summary>Makes "Back to Playnite" available. Called on every opening; it does not
    /// depend on the session.</summary>
    public void ConfigureBackToPlaynite()
    {
        _canBackToPlaynite = true;
        Selected = FirstAvailable();
    }

    /// <summary>Makes "Close the game" available. Called on every opening; it does not
    /// depend on the session (the round itself says when there is no stream or no game).</summary>
    public void ConfigureCloseGame()
    {
        _canCloseGame = true;
        Selected = FirstAvailable();
    }

    /// <summary>Draws "End session" on the home screen. Called on every opening; it answers once
    /// <see cref="ShowEndSession"/> says it can work.</summary>
    public void ConfigureEndSession()
    {
        _hasEndSession = true;
        Selected = FirstAvailable();
    }

    /// <summary>Whether the stream can be ended from here. It never moves the focus.</summary>
    public void ShowEndSession(bool possible)
    {
        CanEndSession = possible;
        Selected ??= FirstAvailable();
    }

    /// <summary>Draws the RTSS telemetry row in the Resources part of the "Settings and features" tab (I32, I41b).
    /// Called on every opening.</summary>
    public void ConfigureRtssOsd()
    {
        _hasRtssOsd = true;
        ConfigureFeatures();
    }

    /// <summary>Draws the Mouse row in the Resources part of the "Settings and features" tab (I41b). Called only with
    /// the switch <c>transitions.hideCursor</c> on.</summary>
    public void ConfigureMouse()
    {
        _hasMouse = true;
        ConfigureFeatures();
    }

    /// <summary>Whether RTSS shows its statistics now; null greys the row out, and so does a restore (nothing
    /// would undo the change any more).</summary>
    public void ShowRtssOsd(bool? visible)
    {
        RtssOsd = visible;
        Adjust?.SetAvailable(AdjustField.RtssOsd, visible is not null && !Restored);
    }

    /// <summary>Whether the mouse pointer is hidden now; null greys the row out, and so does a restore.</summary>
    public void ShowCursor(bool? hidden)
    {
        CursorHidden = hidden;
        Adjust?.SetAvailable(AdjustField.Mouse, hidden is not null && !Restored);
    }

    /// <summary>Takes the controller's raw buttons while <see cref="ControlSuspendsCombos"/>.</summary>
    public OverlayRequest FeedControl(GamepadSample sample)
    {
        if (IsBusy || Screen != OverlayScreen.Control || Control is not { } control)
        {
            return OverlayRequest.None;
        }

        return control.Feed(sample) == ControlRequest.Save ? OverlayRequest.SaveControl : OverlayRequest.None;
    }

    /// <summary>Called by the window when the save it was asked for finished.</summary>
    public void ControlSaveFinished(bool succeeded) => Control?.EditFinished(succeeded);

    /// <summary>Called by the window once the profile was saved: the Profiles and Adjust screens
    /// show the profiles now in the settings.</summary>
    public void ProfileSaved(IReadOnlyList<ClientProfile> profiles)
    {
        Profiles?.UpdateProfiles(profiles);
        Adjust?.MarkSaved(profiles);
    }

    /// <summary>Called by the window when the change it was asked for finished. When it went
    /// through, both screens show the new values; when it did not, what was picked stays pending.</summary>
    public void ChangeFinished(bool succeeded)
    {
        IsBusy = false;
        if (succeeded && PendingChange is { } applied)
        {
            Profiles?.MarkApplied(applied);
            Adjust?.MarkApplied(applied);
        }

        PendingChange = null;
    }

    /// <summary>Called by the window when what it was asked for stopped halfway: nothing is waited for any more, and what
    /// was picked stays pending.</summary>
    public void RequestStopped()
    {
        ChangeFinished(succeeded: false);
        ControlSaveFinished(succeeded: false);
        Windows?.ActionFinished();
    }

    /// <summary>Applies one press and says what the window has to do about it.</summary>
    public OverlayRequest Handle(NavInput input)
    {
        PendingShortcut = null;
        if (IsBusy)
        {
            return OverlayRequest.None;
        }

        if (input is NavInput.PrevTab or NavInput.NextTab)
        {
            if (!HasQuestionOpen)
            {
                SwitchTab(input == NavInput.NextTab ? 1 : -1);
            }

            return OverlayRequest.None;
        }

        if (NewProfile is not null)
        {
            if (input is NavInput.Confirm or NavInput.Back)
            {
                NewProfile = null;
            }

            return input == NavInput.Confirm ? OverlayRequest.CreateProfile : OverlayRequest.None;
        }

        if (Screen == OverlayScreen.Shortcuts && Shortcuts is { } shortcuts)
        {
            switch (shortcuts.Handle(input))
            {
                case ShortcutsRequest.Back:
                    return GoHome();
                case ShortcutsRequest.Send:
                    PendingShortcut = shortcuts.ToSend;
                    return PendingShortcut is null ? OverlayRequest.None : OverlayRequest.SendShortcut;
                default:
                    return OverlayRequest.None;
            }
        }

        if (Screen == OverlayScreen.Windows && Windows is { } windows)
        {
            return windows.Handle(input) switch
            {
                WindowsRequest.Back => GoHome(),
                WindowsRequest.BringToFront => OverlayRequest.BringWindowToFront,
                WindowsRequest.Close => OverlayRequest.CloseWindow,
                WindowsRequest.End => OverlayRequest.EndWindow,
                _ => OverlayRequest.None,
            };
        }

        if (Screen == OverlayScreen.Control && Control is { } control)
        {
            return control.Handle(input) switch
            {
                ControlRequest.Back => GoHome(),
                ControlRequest.Save => OverlayRequest.SaveControl,
                _ => OverlayRequest.None,
            };
        }

        if (Screen == OverlayScreen.Profiles && Profiles is { } profiles)
        {
            return profiles.Handle(input) switch
            {
                ProfilesRequest.Back => GoHome(),
                ProfilesRequest.Apply => StartChange(profiles.Change),
                ProfilesRequest.Create => AskNewProfile(),
                _ => OverlayRequest.None,
            };
        }

        if (Screen == OverlayScreen.Adjust && Adjust is { } adjust)
        {
            return adjust.Handle(input) switch
            {
                AdjustRequest.Back => GoHome(),
                AdjustRequest.Apply => StartChange(adjust.Change),
                AdjustRequest.Save => OverlayRequest.SaveProfile,
                AdjustRequest.CreateProfile => AskNewProfile(),
                AdjustRequest.ToggleRtssOsd => OverlayRequest.ToggleRtssOsd,
                AdjustRequest.ToggleMouse => OverlayRequest.ToggleMouse,
                _ => OverlayRequest.None,
            };
        }

        if (ConfirmingCloseGame)
        {
            switch (input)
            {
                case NavInput.Confirm:
                    ConfirmingCloseGame = false;
                    return OverlayRequest.CloseGame;
                case NavInput.Back:
                    ConfirmingCloseGame = false;
                    return OverlayRequest.None;
                default:
                    return OverlayRequest.None;
            }
        }

        if (ConfirmingEndSession)
        {
            switch (input)
            {
                case NavInput.Confirm:
                    ConfirmingEndSession = false;
                    return OverlayRequest.EndSession;
                case NavInput.Back:
                    ConfirmingEndSession = false;
                    return OverlayRequest.None;
                default:
                    return OverlayRequest.None;
            }
        }

        if (Confirming)
        {
            switch (input)
            {
                case NavInput.Confirm:
                    Confirming = false;
                    return OverlayRequest.RestoreNow;
                case NavInput.Back:
                    Confirming = false;
                    return OverlayRequest.None;
                default:
                    return OverlayRequest.None;
            }
        }

        switch (input)
        {
            case NavInput.Up:
                Move(-1);
                return OverlayRequest.None;
            case NavInput.Down:
                Move(1);
                return OverlayRequest.None;
            case NavInput.Back:
                return Screen == OverlayScreen.Home ? OverlayRequest.Close : GoHome();
            case NavInput.Confirm when Selected == OverlayItem.OpenRtss && IsAvailable(OverlayItem.OpenRtss):
                return OverlayRequest.OpenRtss;
            case NavInput.Confirm when Selected == OverlayItem.Restore:
                Confirming = true;
                return OverlayRequest.None;
            case NavInput.Confirm when Selected == OverlayItem.Package && _canPackage:
                return OverlayRequest.CreatePackage;
            case NavInput.Confirm when Selected == OverlayItem.BackToPlaynite && _canBackToPlaynite:
                return OverlayRequest.BackToPlaynite;
            case NavInput.Confirm when Selected == OverlayItem.MarkProblem && _canMarkProblem:
                return OverlayRequest.MarkProblem;
            case NavInput.Confirm when Selected == OverlayItem.CloseGame && _canCloseGame:
                ConfirmingCloseGame = true;
                return OverlayRequest.None;
            case NavInput.Confirm when Selected == OverlayItem.EndSession && IsAvailable(OverlayItem.EndSession):
                ConfirmingEndSession = true;
                return OverlayRequest.None;
            default:
                return OverlayRequest.None;
        }
    }

    /// <summary>Called by the window once the restore finished.</summary>
    public void MarkRestored()
    {
        Restored = true;
        Confirming = false;
        NewProfile = null;
        Adjust?.SetAvailable(AdjustField.RtssOsd, false);
        Adjust?.SetAvailable(AdjustField.Mouse, false);
        if (Screen is not (OverlayScreen.Shortcuts or OverlayScreen.Windows or OverlayScreen.Problem))
        {
            Screen = OverlayScreen.Home;
        }

        Selected = FirstAvailable();
    }

    /// <summary>True while a question (restore, end a program, save to the profile) is on screen:
    /// the tabs wait until it is answered.</summary>
    private bool HasQuestionOpen =>
        Confirming
        || ConfirmingCloseGame
        || ConfirmingEndSession
        || NewProfile is not null
        || Windows?.Confirming is not null
        || Adjust?.SavePlan is not null;

    /// <summary>Moves to the next (or previous) tab that works now.</summary>
    private void SwitchTab(int step)
    {
        // The Controle tab is always entered on its cards (I31).
        Control?.ResetPage();

        // LB on Início goes straight to the Problem tab, the other end of the row, so that "Restore now" stays
        // three presses away (I30). Nowhere else do the tabs wrap around.
        if (step < 0 && Screen == OverlayScreen.Home)
        {
            Screen = OverlayScreen.Problem;
            Selected = FirstAvailable();
            return;
        }

        int index = Array.IndexOf(_tabs, Screen);
        for (int next = index + step; next >= 0 && next < _tabs.Length; next += step)
        {
            if (IsAvailable(_tabs[next]))
            {
                Screen = _tabs[next];
                Selected = FirstAvailable();
                return;
            }
        }
    }

    /// <summary>Gives the Adjust screen the Resources rows the switches asked for, lit as last read.</summary>
    private void ConfigureFeatures()
    {
        if (Adjust is not { } adjust)
        {
            return;
        }

        if (_hasRtssOsd)
        {
            adjust.AddFeature(AdjustField.RtssOsd);
            adjust.SetAvailable(AdjustField.RtssOsd, RtssOsd is not null && !Restored);
        }

        if (_hasMouse)
        {
            adjust.AddFeature(AdjustField.Mouse);
            adjust.SetAvailable(AdjustField.Mouse, CursorHidden is not null && !Restored);
        }
    }

    private OverlayRequest GoHome()
    {
        Screen = OverlayScreen.Home;
        Selected = FirstAvailable();
        return OverlayRequest.None;
    }

    private OverlayRequest AskNewProfile()
    {
        NewProfile = Adjust?.PlanNewProfile();
        return OverlayRequest.None;
    }

    private OverlayRequest StartChange(ActiveEnvironment? change)
    {
        if (change is null)
        {
            return OverlayRequest.None;
        }

        PendingChange = change;
        IsBusy = true;
        return OverlayRequest.ApplyChange;
    }

    private OverlayItem? FirstAvailable()
    {
        // The RTSS warning is first in the list, but the focus opens on the action under it.
        foreach (var item in ItemsOf(Screen))
        {
            if (item != OverlayItem.OpenRtss && IsAvailable(item))
            {
                return item;
            }
        }

        return Screen == OverlayScreen.Home && IsAvailable(OverlayItem.OpenRtss) ? OverlayItem.OpenRtss : null;
    }

    private void Move(int step)
    {
        if (Selected is not { } current)
        {
            return;
        }

        var items = Screen == OverlayScreen.Problem ? _problem : _home;
        int index = Array.IndexOf(items, current);
        for (int next = index + step; next >= 0 && next < items.Length; next += step)
        {
            if (IsAvailable(items[next]))
            {
                Selected = items[next];
                return;
            }
        }
    }
}
