using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;

namespace SunshineHelper.Application.Overlay;

/// <summary>What the window must do after a press on the Windows screen.</summary>
public enum WindowsRequest
{
    None,

    /// <summary>Go back to the home screen.</summary>
    Back,

    /// <summary>Close the overlay and put <see cref="WindowsModel.Target"/> in front.</summary>
    BringToFront,

    /// <summary>Ask <see cref="WindowsModel.Target"/> to close (confirmed). Presses are ignored
    /// until <see cref="WindowsModel.ActionFinished"/>.</summary>
    Close,

    /// <summary>End the program of <see cref="WindowsModel.Target"/> (confirmed). Presses are
    /// ignored until <see cref="WindowsModel.ActionFinished"/>.</summary>
    End,
}

/// <summary>
/// The overlay's Windows screen as a state machine (docs/adr/0021-tela-janelas-do-overlay.md):
/// which window is selected, the question before X and Y, and why a button does not work on a
/// window. The list is given again whenever it is read (on opening, after each action, every 2 s),
/// and the selection stays on the same window. Pure, so every press is tested without Windows.
/// </summary>
public sealed class WindowsModel
{
    private IReadOnlyList<DesktopWindow> _windows;

    public WindowsModel(IReadOnlyList<DesktopWindow> windows, WindowRules rules)
    {
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(rules);

        _windows = windows;
        Rules = rules;
    }

    /// <summary>The windows, the one in front first.</summary>
    public IReadOnlyList<DesktopWindow> Windows => _windows;

    /// <summary>The rules the buttons follow now.</summary>
    public WindowRules Rules { get; private set; }

    public int SelectedIndex { get; private set; }

    /// <summary>The selected window, or null when the list is empty.</summary>
    public DesktopWindow? Selected => _windows.Count == 0 ? null : _windows[SelectedIndex];

    /// <summary>The question on screen ("Close ...?" or "End ...?"), or null.</summary>
    public WindowAction? Confirming { get; private set; }

    /// <summary>The question on screen is about ending a program that was open before the stream (CE4).</summary>
    public bool ConfirmsOpenedBefore =>
        Confirming == WindowAction.End && Target is { } target && TagsOf(target).HasFlag(WindowTags.StartedBeforeSession);

    /// <summary>The window the question or the request is about.</summary>
    public DesktopWindow? Target { get; private set; }

    /// <summary>Why the last X or Y did nothing; <see cref="WindowActionBlock.None"/> after a move.</summary>
    public WindowActionBlock Refused { get; private set; }

    /// <summary>The button that was refused, with <see cref="Refused"/>.</summary>
    public WindowAction? RefusedAction { get; private set; }

    /// <summary>True from a confirmed X or Y until <see cref="ActionFinished"/>.</summary>
    public bool IsBusy { get; private set; }

    /// <summary>Whether <paramref name="action"/> works on <paramref name="window"/> now, for the footer.</summary>
    public bool CanDo(WindowAction action, DesktopWindow window) => WindowActionPolicy.Check(action, window, Rules) == WindowActionBlock.None;

    /// <summary>The marks of a line.</summary>
    public WindowTags TagsOf(DesktopWindow window) => WindowActionPolicy.Tags(window, Rules);

    /// <summary>Takes a newer list. The selection stays on the same window when it is still there,
    /// otherwise on the line at the same place. A question about a window that is gone is dropped.</summary>
    public void Update(IReadOnlyList<DesktopWindow> windows, WindowRules rules)
    {
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(rules);

        nint? selected = Selected?.Handle;
        _windows = windows;
        Rules = rules;

        int index = selected is { } handle ? IndexOf(handle) : -1;
        SelectedIndex = index >= 0 ? index : Math.Clamp(SelectedIndex, 0, Math.Max(0, windows.Count - 1));

        if (Confirming is not null && (Target is null || !Contains(Target)))
        {
            Confirming = null;
            Target = null;
        }
    }

    /// <summary>Called by the window when the X or Y it was asked for finished.</summary>
    public void ActionFinished()
    {
        IsBusy = false;
        Target = null;
    }

    public WindowsRequest Handle(NavInput input)
    {
        if (IsBusy)
        {
            return WindowsRequest.None;
        }

        if (Confirming is { } action)
        {
            switch (input)
            {
                case NavInput.Confirm:
                    Confirming = null;
                    IsBusy = true;
                    return action == WindowAction.Close ? WindowsRequest.Close : WindowsRequest.End;
                case NavInput.Back:
                    Confirming = null;
                    Target = null;
                    return WindowsRequest.None;
                default:
                    return WindowsRequest.None;
            }
        }

        switch (input)
        {
            case NavInput.Up:
                Move(-1);
                return WindowsRequest.None;
            case NavInput.Down:
                Move(1);
                return WindowsRequest.None;
            case NavInput.Back:
                return WindowsRequest.Back;
            case NavInput.Confirm when Selected is { } window:
                Target = window;
                return WindowsRequest.BringToFront;
            case NavInput.X:
                Ask(WindowAction.Close);
                return WindowsRequest.None;
            case NavInput.Y:
                Ask(WindowAction.End);
                return WindowsRequest.None;
            default:
                return WindowsRequest.None;
        }
    }

    private void Ask(WindowAction action)
    {
        if (Selected is not { } window)
        {
            return;
        }

        WindowActionBlock block = WindowActionPolicy.Check(action, window, Rules);
        if (block != WindowActionBlock.None)
        {
            Refused = block;
            RefusedAction = action;
            return;
        }

        Refused = WindowActionBlock.None;
        RefusedAction = null;
        Confirming = action;
        Target = window;
    }

    private void Move(int step)
    {
        Refused = WindowActionBlock.None;
        RefusedAction = null;
        if (_windows.Count == 0)
        {
            return;
        }

        SelectedIndex = Math.Clamp(SelectedIndex + step, 0, _windows.Count - 1);
    }

    private int IndexOf(nint handle)
    {
        for (int i = 0; i < _windows.Count; i++)
        {
            if (_windows[i].Handle == handle)
            {
                return i;
            }
        }

        return -1;
    }

    private bool Contains(DesktopWindow target)
    {
        foreach (var window in _windows)
        {
            if (window.Handle == target.Handle && window.Process == target.Process)
            {
                return true;
            }
        }

        return false;
    }
}
