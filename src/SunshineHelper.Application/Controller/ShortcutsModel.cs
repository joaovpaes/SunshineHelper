using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Controller;

/// <summary>What the window must do after a press on the Shortcuts screen.</summary>
public enum ShortcutsRequest
{
    None,

    /// <summary>Go back to the home screen.</summary>
    Back,

    /// <summary>Send <see cref="ShortcutsModel.ToSend"/> to the game.</summary>
    Send,

    /// <summary>A on the RTSS telemetry row: show the statistics if hidden, hide them if shown (I32).</summary>
    ToggleRtssOsd,
}

/// <summary>
/// The overlay's Shortcuts screen as a state machine (docs/adr/0015-overlay-pelo-controle.md,
/// PR H): which shortcut is selected, and what A asks for. B goes back. With the switch
/// <c>overlay.rtssOsd</c> the first row is "RTSS telemetry" (I32), greyed out while it cannot be used;
/// <see cref="SelectedIndex"/> counts it. Pure, so every press is tested without a window.
/// </summary>
public sealed class ShortcutsModel
{
    /// <summary>True once a press moved the selection here: the row coming available no longer takes it.</summary>
    private bool _moved;

    public ShortcutsModel(IReadOnlyList<KeyShortcut> shortcuts)
    {
        ArgumentNullException.ThrowIfNull(shortcuts);

        Shortcuts = shortcuts;
    }

    /// <summary>The shortcuts, in the order of the Shortcuts screen of the app.</summary>
    public IReadOnlyList<KeyShortcut> Shortcuts { get; }

    /// <summary>The selected row: with <see cref="HasRtssOsd"/>, row 0 is RTSS telemetry and the shortcuts follow.</summary>
    public int SelectedIndex { get; private set; }

    /// <summary>True when the RTSS telemetry row is drawn first (the switch is on).</summary>
    public bool HasRtssOsd { get; private set; }

    /// <summary>True when the RTSS telemetry row can be chosen (RTSS open, the session can undo it).</summary>
    public bool RtssOsdAvailable { get; private set; }

    /// <summary>True when A is on the RTSS telemetry row.</summary>
    public bool OnRtssOsd => HasRtssOsd && SelectedIndex == 0;

    /// <summary>Where the shortcuts start among the rows.</summary>
    public int FirstShortcutRow => HasRtssOsd ? 1 : 0;

    private int RowCount => FirstShortcutRow + Shortcuts.Count;

    /// <summary>Draws the RTSS telemetry row first (I32), greyed out until <see cref="SetRtssOsdAvailable"/>.</summary>
    public void ConfigureRtssOsd()
    {
        HasRtssOsd = true;
        SelectedIndex = Shortcuts.Count > 0 ? 1 : 0;
    }

    /// <summary>Lights the RTSS telemetry row up or greys it out. While nobody moved here yet, the selection
    /// opens on it; a greyed-out row gives the selection to the first shortcut.</summary>
    public void SetRtssOsdAvailable(bool available)
    {
        RtssOsdAvailable = available;
        if (!HasRtssOsd)
        {
            return;
        }

        if (available && !_moved)
        {
            SelectedIndex = 0;
        }
        else if (!available && SelectedIndex == 0 && Shortcuts.Count > 0)
        {
            SelectedIndex = 1;
        }
    }

    /// <summary>What <see cref="ShortcutsRequest.Send"/> asked for; null otherwise.</summary>
    public KeyShortcut? ToSend { get; private set; }

    public ShortcutsRequest Handle(NavInput input)
    {
        ToSend = null;

        switch (input)
        {
            case NavInput.Up:
                _moved = true;
                int lowest = HasRtssOsd && !RtssOsdAvailable && Shortcuts.Count > 0 ? 1 : 0;
                SelectedIndex = Math.Max(lowest, SelectedIndex - 1);
                return ShortcutsRequest.None;
            case NavInput.Down:
                _moved = true;
                SelectedIndex = Math.Max(0, Math.Min(RowCount - 1, SelectedIndex + 1));
                return ShortcutsRequest.None;
            case NavInput.Back:
                return ShortcutsRequest.Back;
            case NavInput.Confirm when OnRtssOsd:
                return RtssOsdAvailable ? ShortcutsRequest.ToggleRtssOsd : ShortcutsRequest.None;
            case NavInput.Confirm when SelectedIndex - FirstShortcutRow is var index && index >= 0 && index < Shortcuts.Count:
                ToSend = Shortcuts[index];
                return ShortcutsRequest.Send;
            default:
                return ShortcutsRequest.None;
        }
    }
}
