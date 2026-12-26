namespace SunshineHelper.Elevated.ElevatedClose;

/// <summary>
/// The rules the <c>elevated-close</c> mode checks on its own before it touches a process
/// (docs/adr/0017-fechar-jogo-de-administrador.md, section 3). It trusts nothing from the caller but the
/// process id and start time, reads no file of the user, and refuses at the first rule that fails.
/// The user's own lists (launcher, protected names, started before the session) are the app's job,
/// before it starts the task (ADR 0016). The <c>focus</c> operation (section 7) has rules of its own:
/// its only possible target is the SunshineHelper app itself, never a game.
/// </summary>
internal static class ElevatedCloseRules
{
    /// <summary>How far up the ancestry walk goes before giving up. Sunshine is two or three levels up
    /// in practice (game, launcher, sunshine.exe).</summary>
    public const int MaxAncestryDepth = 32;

    /// <summary>The executable name the ancestry walk looks for.</summary>
    public const string SunshineName = "sunshine";

    /// <summary>The executable name of the app, the only process <c>focus</c> accepts.</summary>
    public const string AppName = "SunshineHelper";

    /// <summary>Names never closed, compiled in because this mode reads no settings. Must contain every
    /// name of <c>LauncherSettings.ForbiddenNames</c> and <c>CloseGameProtection.ExtraFixedNames</c>;
    /// a test keeps them in step.</summary>
    public static IReadOnlySet<string> ForbiddenNames { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "SunshineHelper",
        "SunshineHelper.Trigger",
        "SunshineHelper.Elevated",
        "sunshine",
        "sunshinesvc",
        "explorer",
        "dwm",
        "csrss",
        "wininit",
        "winlogon",
        "lsass",
        "services",
        "smss",
        "svchost",
        "System",
        "Idle",
        "Registry",
        "fontdrvhost",
        "conhost",
        "ApplicationFrameHost",

        // Not in the app's list, only here: elevated consoles and installers that Sunshine itself may run
        // during a stream (prep commands marked elevated). Ending one midway helps nobody.
        "cmd",
        "powershell",
        "pwsh",
        "WindowsTerminal",
        "OpenConsole",
        "msiexec",
    };

    /// <summary>Checks every rule and, only if all pass, does what <paramref name="request"/> asks. The
    /// same rules hold for every operation: freezing and unfreezing (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md,
    /// section 4) reach exactly the processes that closing and ending already reach, no more. Focus
    /// reaches only the app (<see cref="CheckFocus"/>).</summary>
    public static ElevatedCloseExitCode Run(ElevatedCloseRequest request, IElevatedProcessSystem system)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(system);

        if (request.Operation == ElevatedCloseOperation.SuspendAndFocus)
        {
            return SuspendAndFocus(request, system);
        }

        ElevatedCloseExitCode opening = Open(request, system, out ITargetProcess? opened);
        if (opened is null)
        {
            return opening;
        }

        using ITargetProcess target = opened;
        ElevatedCloseExitCode refusal = request.Operation == ElevatedCloseOperation.Focus
            ? CheckFocus(request, target)
            : Check(request, target, system);
        if (refusal != ElevatedCloseExitCode.Done)
        {
            return refusal;
        }

        bool acted = request.Operation switch
        {
            ElevatedCloseOperation.Kill => target.Kill(),
            ElevatedCloseOperation.Suspend => target.Freeze(),
            ElevatedCloseOperation.Resume => target.Unfreeze(),
            ElevatedCloseOperation.Focus => target.BringTopmostWindowToFront(),
            _ => target.RequestClose(),
        };
        return acted ? ElevatedCloseExitCode.Done : ElevatedCloseExitCode.ActionFailed;
    }

    /// <summary>
    /// <c>suspend-focus</c> (section 8): the rules of <c>suspend</c> for the game and of <c>focus</c> for
    /// the app, both before anything is frozen. The app's window is the one thing looked at after the
    /// freeze: it may still be opening. A game frozen here stays in the app's record, which undoes it.
    /// </summary>
    private static ElevatedCloseExitCode SuspendAndFocus(ElevatedCloseRequest request, IElevatedProcessSystem system)
    {
        ElevatedCloseExitCode opening = Open(request, system, out ITargetProcess? openedGame);
        if (openedGame is null)
        {
            return opening;
        }

        using ITargetProcess game = openedGame;
        ElevatedCloseExitCode refusal = Check(request, game, system);
        if (refusal != ElevatedCloseExitCode.Done)
        {
            return refusal;
        }

        var front = new ElevatedCloseRequest(ElevatedCloseOperation.Focus, request.AppProcessId, request.AppStartTime);
        opening = Open(front, system, out ITargetProcess? openedApp);
        if (openedApp is null)
        {
            return opening;
        }

        using ITargetProcess app = openedApp;
        refusal = CheckApp(front, app);
        if (refusal != ElevatedCloseExitCode.Done)
        {
            return refusal;
        }

        if (!game.Freeze())
        {
            return ElevatedCloseExitCode.ActionFailed;
        }

        return app.WaitForSingleTopmostWindow() && app.BringTopmostWindowToFront()
            ? ElevatedCloseExitCode.Done
            : ElevatedCloseExitCode.FrozenNotInFront;
    }

    /// <summary>Opens the request's process; <paramref name="target"/> is null when it could not be, and
    /// the code says why.</summary>
    private static ElevatedCloseExitCode Open(ElevatedCloseRequest request, IElevatedProcessSystem system, out ITargetProcess? target)
    {
        target = null;
        OpenStatus status = system.Open(request.ProcessId, request.Operation, out ITargetProcess? opened);
        if (status == OpenStatus.NotFound)
        {
            return ElevatedCloseExitCode.NotFound;
        }

        if (status != OpenStatus.Opened || opened is null)
        {
            opened?.Dispose();
            return ElevatedCloseExitCode.NotInspectable;
        }

        target = opened;
        return ElevatedCloseExitCode.Done;
    }

    /// <summary>Whether <paramref name="name"/> is on the fixed list, with or without <c>.exe</c>.</summary>
    public static bool IsForbidden(string name)
    {
        string normalized = NormalizeName(name);
        return normalized.Length == 0 || ForbiddenNames.Contains(normalized);
    }

    /// <summary>Whether <paramref name="name"/> is the app's executable, with or without <c>.exe</c>.</summary>
    public static bool IsTheApp(string name) =>
        string.Equals(NormalizeName(name), AppName, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether a running <c>sunshine.exe</c> that runs as LocalSystem or elevated is among the ancestors
    /// of <paramref name="process"/>. Each parent must have started strictly before its child: Windows
    /// keeps the parent's id after the parent exits, and a newer process holding that id is not the real
    /// parent. A <c>sunshine.exe</c> without those rights (a copy an ordinary program dropped and started)
    /// ends the walk with a refusal. A parent that ended is followed only while Windows still tells who
    /// started it (section 9: Playnite opens itself again after its automatic backup); it has no name left
    /// and never counts as the <c>sunshine.exe</c> itself, which must be running.
    /// </summary>
    public static bool IsStartedBySunshine(ProcessNode process, IElevatedProcessSystem system)
    {
        ArgumentNullException.ThrowIfNull(process);
        ArgumentNullException.ThrowIfNull(system);

        var seen = new HashSet<int> { process.ProcessId };
        ProcessNode child = process;
        for (int depth = 0; depth < MaxAncestryDepth; depth++)
        {
            int parentId = child.ParentProcessId;
            if (parentId <= 0 || !seen.Add(parentId))
            {
                return false;
            }

            ProcessNode? parent = system.Describe(parentId);
            if (parent is null || parent.ProcessId != parentId || parent.StartTime >= child.StartTime)
            {
                return false;
            }

            if (string.Equals(NormalizeName(parent.Name), SunshineName, StringComparison.OrdinalIgnoreCase))
            {
                return parent.RunsAsSystemOrElevated && !parent.Ended;
            }

            child = parent;
        }

        return false;
    }

    private static ElevatedCloseExitCode Check(ElevatedCloseRequest request, ITargetProcess target, IElevatedProcessSystem system)
    {
        ProcessNode node = target.Node;
        if (node.ProcessId != request.ProcessId || node.StartTime != request.StartTime)
        {
            return ElevatedCloseExitCode.NotFound;
        }

        if (IsForbidden(node.Name))
        {
            return ElevatedCloseExitCode.ForbiddenName;
        }

        if (target.IsCritical)
        {
            return ElevatedCloseExitCode.Critical;
        }

        if (!target.IsElevated)
        {
            return ElevatedCloseExitCode.NotElevated;
        }

        if (!target.BelongsToCaller)
        {
            return ElevatedCloseExitCode.OtherUser;
        }

        if (!IsStartedBySunshine(node, system))
        {
            return ElevatedCloseExitCode.NotStartedBySunshine;
        }

        if (!target.HasVisibleWindow)
        {
            return ElevatedCloseExitCode.NoVisibleWindow;
        }

        return ElevatedCloseExitCode.Done;
    }

    /// <summary>
    /// The rules of <c>focus</c> (docs/adr/0017-fechar-jogo-de-administrador.md, section 7). The target
    /// must be the app: named <see cref="AppName"/>, not elevated (the app never runs as administrator),
    /// of the same user and session, with exactly one always-on-top window to bring forward (the
    /// overlay). The app is started by the user, not by Sunshine, so the ancestry rule does not apply;
    /// the most this operation can do is put that one window of the app in front.
    /// </summary>
    private static ElevatedCloseExitCode CheckFocus(ElevatedCloseRequest request, ITargetProcess target)
    {
        ElevatedCloseExitCode refusal = CheckApp(request, target);
        return refusal != ElevatedCloseExitCode.Done ? refusal
            : target.HasSingleTopmostWindow ? ElevatedCloseExitCode.Done
            : ElevatedCloseExitCode.NoVisibleWindow;
    }

    /// <summary>The rules of <c>focus</c> about who the process is, without its window.</summary>
    private static ElevatedCloseExitCode CheckApp(ElevatedCloseRequest request, ITargetProcess target)
    {
        ProcessNode node = target.Node;
        if (node.ProcessId != request.ProcessId || node.StartTime != request.StartTime)
        {
            return ElevatedCloseExitCode.NotFound;
        }

        if (!IsTheApp(node.Name))
        {
            return ElevatedCloseExitCode.NotTheApp;
        }

        if (target.IsCritical)
        {
            return ElevatedCloseExitCode.Critical;
        }

        // An unreadable token answers "not elevated", the permissive side for this rule. It stays
        // safe only because the next rule needs the same token and refuses when it cannot read it:
        // keep both, in this order.
        if (target.IsElevated)
        {
            return ElevatedCloseExitCode.NotTheApp;
        }

        if (!target.BelongsToCaller)
        {
            return ElevatedCloseExitCode.OtherUser;
        }

        return ElevatedCloseExitCode.Done;
    }

    private static string NormalizeName(string? name)
    {
        string trimmed = (name ?? string.Empty).Trim();
        return trimmed.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? trimmed[..^4] : trimmed;
    }
}
