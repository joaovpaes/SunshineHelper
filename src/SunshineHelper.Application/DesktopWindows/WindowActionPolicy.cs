using SunshineHelper.Application.CloseGame;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.DesktopWindows;

/// <summary>What the Windows screen can do with a window.</summary>
public enum WindowAction
{
    /// <summary>A: put the window in front (the overlay closes).</summary>
    BringToFront,

    /// <summary>X: ask the window to close, like clicking its X.</summary>
    Close,

    /// <summary>Y: end the program.</summary>
    End,
}

/// <summary>Why an action is not allowed on a window.</summary>
public enum WindowActionBlock
{
    /// <summary>Allowed.</summary>
    None,

    /// <summary>The process could not be identified.</summary>
    Unknown,

    /// <summary>Windows, Sunshine, this app or a host of store apps.</summary>
    Fixed,

    /// <summary>The launcher: closing it can end the stream.</summary>
    Launcher,

    /// <summary>On the user's list of names to protect (End only; Close is allowed).</summary>
    Protected,

    /// <summary>It was already running before the stream began (End only). With <c>overlay.endOpenedBefore</c> on,
    /// only when the folder of its file could not be read.</summary>
    StartedBeforeSession,

    /// <summary>No stream is on, so nothing counts as "opened during the stream" (End only, and
    /// Close for a program that runs as administrator).</summary>
    NoSession,

    /// <summary>A program that runs as administrator and was not opened during the stream: the
    /// scheduled task only takes what Sunshine started, so it is closed on the PC.</summary>
    ElevatedOutsideStream,

    /// <summary>A program of Windows itself that was open before the stream (End only).</summary>
    WindowsProgram,

    /// <summary>It was open before the stream and started Sunshine, Playnite or this app, which can go down with it (End only,
    /// found when acting).</summary>
    HoldsStream,
}

/// <summary>What is on a line of the Windows screen besides the title.</summary>
[Flags]
public enum WindowTags
{
    None = 0,
    Elevated = 1,
    Minimized = 2,
    Launcher = 4,
    Protected = 8,
    StartedBeforeSession = 16,
    Unknown = 32,
}

/// <summary>What the rules need to know besides the window.</summary>
/// <param name="Settings">The settings in use.</param>
/// <param name="SessionStartedAt">When the stream began; null when no stream is on.</param>
public sealed record WindowRules(AppSettings Settings, DateTimeOffset? SessionStartedAt);

/// <summary>
/// Which button works on which window (docs/adr/0021-tela-janelas-do-overlay.md, section 2).
/// A works on every window. X works on every window but the fixed list and the launcher,
/// including programs opened before the stream and the user's protected list, because the
/// program decides (it may ask to save). Y follows the rules of the close-game combo
/// (<see cref="CloseGameProtection.Check"/>) and, with <c>overlay.endOpenedBefore</c> on, also takes a program opened
/// before the stream (CE4, addendum 9). Only this screen does: there the person picks the program by name. Pure.
/// </summary>
public static class WindowActionPolicy
{
    public static WindowActionBlock Check(WindowAction action, DesktopWindow window, WindowRules rules)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(rules);

        if (action == WindowAction.BringToFront)
        {
            return WindowActionBlock.None;
        }

        if (window.Process is not { } process)
        {
            return WindowActionBlock.Unknown;
        }

        var byName = CloseGameProtection.CheckName(process.Name, rules.Settings);
        if (byName == CloseGameProtectionReason.Fixed)
        {
            return WindowActionBlock.Fixed;
        }

        if (byName == CloseGameProtectionReason.Launcher)
        {
            return WindowActionBlock.Launcher;
        }

        if (action == WindowAction.Close)
        {
            if (!window.Elevated)
            {
                return WindowActionBlock.None;
            }

            if (rules.SessionStartedAt is not { } since)
            {
                return WindowActionBlock.NoSession;
            }

            return StartedBefore(process.StartedAt, since) ? WindowActionBlock.ElevatedOutsideStream : WindowActionBlock.None;
        }

        if (rules.SessionStartedAt is not { } sessionStartedAt)
        {
            return byName == CloseGameProtectionReason.UserList ? WindowActionBlock.Protected : WindowActionBlock.NoSession;
        }

        return CloseGameProtection.Check(process, sessionStartedAt, rules.Settings) switch
        {
            CloseGameProtectionReason.None => WindowActionBlock.None,
            CloseGameProtectionReason.UserList => WindowActionBlock.Protected,
            CloseGameProtectionReason.StartedBeforeSession => CheckOpenedBefore(window, rules.Settings),
            CloseGameProtectionReason.Launcher => WindowActionBlock.Launcher,
            _ => WindowActionBlock.Fixed,
        };
    }

    /// <summary>Y on a program that was open before the stream (CE4).</summary>
    private static WindowActionBlock CheckOpenedBefore(DesktopWindow window, AppSettings settings)
    {
        if (!settings.Features.IsEnabled(FeatureCatalog.EndOpenedBeforeKey))
        {
            return WindowActionBlock.StartedBeforeSession;
        }

        if (window.Elevated)
        {
            return WindowActionBlock.ElevatedOutsideStream;
        }

        return window.InWindowsFolder switch
        {
            false => WindowActionBlock.None,
            true => WindowActionBlock.WindowsProgram,
            null => WindowActionBlock.StartedBeforeSession,
        };
    }

    /// <summary>The marks of a line: administrator, minimized, launcher, protected, opened before
    /// the stream, unknown program.</summary>
    public static WindowTags Tags(DesktopWindow window, WindowRules rules)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(rules);

        var tags = WindowTags.None;
        if (window.Elevated)
        {
            tags |= WindowTags.Elevated;
        }

        if (window.Minimized)
        {
            tags |= WindowTags.Minimized;
        }

        if (window.Process is not { } process)
        {
            return tags | WindowTags.Unknown;
        }

        switch (CloseGameProtection.CheckName(process.Name, rules.Settings))
        {
            case CloseGameProtectionReason.Launcher:
                tags |= WindowTags.Launcher;
                break;
            case CloseGameProtectionReason.Fixed or CloseGameProtectionReason.UserList:
                tags |= WindowTags.Protected;
                break;
            default:
                break;
        }

        if (rules.SessionStartedAt is { } since && StartedBefore(process.StartedAt, since))
        {
            tags |= WindowTags.StartedBeforeSession;
        }

        return tags;
    }

    private static bool StartedBefore(DateTimeOffset startedAt, DateTimeOffset sessionStartedAt) =>
        startedAt < sessionStartedAt - CloseGameProtection.StartTolerance;
}
