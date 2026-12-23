using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.Launcher;

/// <summary>
/// Which store the program in front belongs to (E24d). The name is enough for most; a name that games also use
/// ("Launcher", Rockstar's) counts only when the program runs from the store's folder, so a game is never taken for a
/// store. The curtain asks at every reading: the last answer is kept, and the folder is read once per program.
/// </summary>
public sealed class LauncherIdentifier(ILauncherPrograms programs)
{
    private (ProcessIdentity Process, CurtainLauncher? Launcher)? _last;

    public CurtainLauncher? Of(ProcessIdentity process)
    {
        ArgumentNullException.ThrowIfNull(process);

        if (KnownLaunchers.Of(process.Name) is { } known)
        {
            return known;
        }

        if (KnownLaunchers.CandidateOf(process.Name) is not { } candidate)
        {
            return null;
        }

        if (_last is not { } last || last.Process != process)
        {
            last = (process, programs.Owns(candidate, process.Id) ? candidate : null);
            _last = last;
        }

        return last.Launcher;
    }
}
