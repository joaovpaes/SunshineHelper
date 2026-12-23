using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Tests.CloseGame;

namespace SunshineHelper.Application.Tests.DesktopWindows;

/// <summary>The desktop of a test: windows whose program is still running in <see cref="FakeGameEnvironment"/>.</summary>
internal sealed class FakeDesktopWindowList(FakeGameEnvironment env) : IDesktopWindowList
{
    public List<DesktopWindow> Windows { get; } = [];

    public int Reads { get; private set; }

    /// <summary>When set, Windows refuses to list the windows.</summary>
    public Exception? Error { get; set; }

    public IReadOnlyList<DesktopWindow> List()
    {
        Reads++;
        if (Error is { } error)
        {
            throw error;
        }

        var result = new List<DesktopWindow>();
        foreach (var window in Windows)
        {
            if (window.Process is null || env.Running.Contains(window.Process))
            {
                result.Add(window);
            }
        }

        return result;
    }
}
