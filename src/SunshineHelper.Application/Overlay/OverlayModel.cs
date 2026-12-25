using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The home screen of the overlay as a state machine (docs/adr/0015-overlay-pelo-controle.md,
/// PR F): which row is selected, and the confirmation of "Restore now". Profiles and Adjust
/// (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md) are screens of their own, available once
/// <see cref="Configure"/> gives them their data. Shortcuts (PR H) is a screen of its own too and
/// does not depend on the session, and neither does Windows (docs/adr/0021-tela-janelas-do-overlay.md).
/// Pure, so every press is tested without a window. This part has the state and the presses; <c>OverlayModel.Setup.cs</c> has what
/// the window tells it, and <c>OverlayModel.Answers.cs</c> what the window answers (ROADMAP REF10).
/// </summary>
public sealed partial class OverlayModel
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
        OverlayItem.DesktopMode,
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

    /// <summary>True once <see cref="ConfigureDesktopMode"/> was called (the switch is on).</summary>
    private bool _hasDesktopMode;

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

    /// <summary>True while the "Open the desktop mode?" question is on screen (CE5).</summary>
    public bool ConfirmingDesktopMode { get; private set; }

    /// <summary>True once the environment was restored from here: there is nothing left to
    /// restore, and the stream goes on without the profile.</summary>
    public bool Restored { get; private set; }

    /// <summary>What the home screen says about RTSS (E27b).</summary>
    public RtssWarning Rtss { get; private set; }

    /// <summary>Takes the controller's raw buttons while <see cref="ControlSuspendsCombos"/>.</summary>
    public OverlayRequest FeedControl(GamepadSample sample)
    {
        if (IsBusy || Screen != OverlayScreen.Control || Control is not { } control)
        {
            return OverlayRequest.None;
        }

        return control.Feed(sample) == ControlRequest.Save ? OverlayRequest.SaveControl : OverlayRequest.None;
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

        if (ConfirmingDesktopMode)
        {
            ConfirmingDesktopMode = input is not (NavInput.Confirm or NavInput.Back);
            return input == NavInput.Confirm ? OverlayRequest.OpenDesktopMode : OverlayRequest.None;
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
            case NavInput.Confirm when Selected == OverlayItem.DesktopMode && IsAvailable(OverlayItem.DesktopMode):
                ConfirmingDesktopMode = true;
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

    /// <summary>True while a question (restore, end a program, save to the profile) is on screen:
    /// the tabs wait until it is answered.</summary>
    private bool HasQuestionOpen =>
        Confirming
        || ConfirmingCloseGame
        || ConfirmingEndSession
        || ConfirmingDesktopMode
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
