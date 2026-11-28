namespace SunshineHelper.Application.Controller;

/// <summary>
/// Sends key presses to whatever window has the focus (the Windows one is in Infrastructure).
/// Kept as an interface so the Shortcuts flow is tested with a fake.
/// </summary>
public interface IKeyboardSender
{
    /// <summary>Presses the keys in the order given (modifiers first) and releases them in the
    /// reverse order. Returns how many of the key events Windows accepted; a full shortcut is two
    /// per key, and fewer means the target ignored it (for example a window running as administrator).</summary>
    int Send(IReadOnlyList<int> virtualKeys);
}
