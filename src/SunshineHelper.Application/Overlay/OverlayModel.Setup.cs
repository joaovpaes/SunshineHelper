namespace SunshineHelper.Application.Overlay;

/// <summary>What the window tells the overlay when it opens, and while it is open: the data of each tab, what can be chosen and
/// what is on. From it comes what each row looks like.</summary>
public sealed partial class OverlayModel
{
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
        OverlayItem.DesktopMode => IsAvailable(item),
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

        // Without the gate it is not Playnite's stream: Windows is already on the screen.
        OverlayItem.DesktopMode => _hasDesktopMode && CanEndSession == true && !Restored,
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

    /// <summary>Offers "Desktop mode" on the Problem tab. Called only with the switch on and outside the mode; it is drawn once
    /// <see cref="ShowEndSession"/> says the gate runs.</summary>
    public void ConfigureDesktopMode() => _hasDesktopMode = true;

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
}
