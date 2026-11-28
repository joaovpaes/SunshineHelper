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
}

/// <summary>
/// The overlay's Shortcuts screen as a state machine (docs/adr/0015-overlay-pelo-controle.md,
/// PR H): which shortcut is selected, and what A asks for. B goes back. Pure, so every press is
/// tested without a window.
/// </summary>
public sealed class ShortcutsModel
{
    public ShortcutsModel(IReadOnlyList<KeyShortcut> shortcuts)
    {
        ArgumentNullException.ThrowIfNull(shortcuts);

        Shortcuts = shortcuts;
    }

    /// <summary>The shortcuts, in the order of the Shortcuts screen of the app.</summary>
    public IReadOnlyList<KeyShortcut> Shortcuts { get; }

    public int SelectedIndex { get; private set; }

    /// <summary>What <see cref="ShortcutsRequest.Send"/> asked for; null otherwise.</summary>
    public KeyShortcut? ToSend { get; private set; }

    public ShortcutsRequest Handle(NavInput input)
    {
        ToSend = null;

        switch (input)
        {
            case NavInput.Up:
                SelectedIndex = Math.Max(0, SelectedIndex - 1);
                return ShortcutsRequest.None;
            case NavInput.Down:
                SelectedIndex = Math.Max(0, Math.Min(Shortcuts.Count - 1, SelectedIndex + 1));
                return ShortcutsRequest.None;
            case NavInput.Back:
                return ShortcutsRequest.Back;
            case NavInput.Confirm when Shortcuts.Count > 0:
                ToSend = Shortcuts[SelectedIndex];
                return ShortcutsRequest.Send;
            default:
                return ShortcutsRequest.None;
        }
    }
}
