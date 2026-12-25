namespace SunshineHelper.Application.Overlay;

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

    /// <summary>The question "Open the desktop mode?" was answered with A (CE5).</summary>
    OpenDesktopMode,

    /// <summary>A on the "RTSS is closed" row: start RTSS (E27b).</summary>
    OpenRtss,

    /// <summary>A on the RTSS telemetry row of the "Settings and features" tab: show the statistics if hidden, hide them
    /// if shown (I32, moved there by I41b).</summary>
    ToggleRtssOsd,

    /// <summary>A on the Mouse row of the "Settings and features" tab: show the pointer if hidden, hide it if shown
    /// (I41b).</summary>
    ToggleMouse,
}
