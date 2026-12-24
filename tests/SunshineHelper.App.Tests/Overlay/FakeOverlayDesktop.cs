using System.Globalization;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Tests.CloseGame;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The screen of a test: which window is in front, what Windows answers to a request for
/// the focus, and the overlay window. Every action goes to the shared journal.</summary>
internal sealed class FakeOverlayDesktop(List<string> journal, FakeGameEnvironment env) : IOverlayDesktop
{
    public const int OverlayHandle = 9000;

    public nint Foreground { get; set; }

    public int ForegroundProcessId { get; set; }

    /// <summary>Windows Windows refuses to bring to the front.</summary>
    public HashSet<nint> Refused { get; } = [];

    /// <summary>How Windows gave the focus, when it gives it.</summary>
    public FocusOutcome Answer { get; set; } = FocusOutcome.Direct;

    /// <summary>What happens while Windows answers a request for the focus (a slow answer moves the clock).</summary>
    public Action? OnFocus { get; set; }

    /// <summary>What happens while the unlock key is sent.</summary>
    public Action? OnUnlock { get; set; }

    public FakeOverlaySurface? Surface { get; private set; }

    public nint GetForeground() => Foreground;

    public int GetForegroundProcessId() => ForegroundProcessId;

    /// <summary>Set by a test: Windows takes the next request and shows its answer only when this ends (REF4).</summary>
    public TaskCompletionSource? LateSwitch { get; set; }

    public async Task<FocusOutcome> RequestFocusAsync(nint window)
    {
        journal.Add("focus:" + Name(window));
        OnFocus?.Invoke();
        if (LateSwitch is { } late)
        {
            LateSwitch = null;
            await late.Task;
        }

        if (Refused.Contains(window))
        {
            return FocusOutcome.Refused;
        }

        Foreground = window;
        return Answer;
    }

    /// <summary>Set by a test to hold the answer of <see cref="FocusAsync"/> until it ends.</summary>
    public TaskCompletionSource? SlowFocus { get; set; }

    public async Task<FocusOutcome> FocusAsync(nint window)
    {
        if (SlowFocus is { } slow)
        {
            journal.Add("focus-async:asked");
            await slow.Task;
        }

        return await RequestFocusAsync(window);
    }

    public void UnlockFocus()
    {
        journal.Add("unlock-key");
        OnUnlock?.Invoke();
    }

    /// <summary>Windows that are minimized.</summary>
    public HashSet<nint> Minimized { get; } = [];

    public bool Restore(nint window)
    {
        journal.Add("restore:" + Name(window));
        return Minimized.Remove(window);
    }

    /// <summary>What the screen is in; a test changes it as the change of the session would.</summary>
    public Resolution Screen { get; set; } = new(3840, 2160);

    public Resolution? CurrentResolution() => Screen;

    public IReadOnlyList<Resolution> ScreenResolutions() => [new Resolution(1920, 1080), new Resolution(3840, 2160)];

    /// <summary>When set, the name of a program cannot be read.</summary>
    public Exception? NameError { get; set; }

    public string ProgramName(int processId) => NameError is { } error ? throw error : env.Running.Find(process => process.Id == processId)?.Name ?? "-";

    /// <summary>The key itself, so a test reads which text the host asked for.</summary>
    /// <summary>Templates a test wants filled; any other key reads as itself.</summary>
    public Dictionary<string, string> Texts { get; } = [];

    public string Text(string key) => Texts.GetValueOrDefault(key, key);

    /// <summary>When set, the window cannot be made.</summary>
    public Exception? SurfaceError { get; set; }

    public IOverlaySurface CreateSurface(Func<string?, string> displayName, ScreenPicture? cover)
    {
        if (SurfaceError is { } error)
        {
            throw error;
        }

        Cover = cover;
        Surface = new FakeOverlaySurface(journal) { CoverWorks = SurfaceCovers, ShowsPicture = cover is not null };
        return Surface;
    }

    /// <summary>The picture the last window was made with.</summary>
    public ScreenPicture? Cover { get; private set; }

    /// <summary>False: a window already on screen cannot take the picture (mixed by WPF).</summary>
    public bool SurfaceCovers { get; set; } = true;

    /// <summary>False: Windows refuses the picture.</summary>
    public bool PictureWorks { get; set; } = true;

    /// <summary>What happens while the picture is taken (a slow one moves the clock).</summary>
    public Action? OnPicture { get; set; }

    public ScreenPicture? TakeScreenPicture()
    {
        journal.Add("picture");
        OnPicture?.Invoke();
        return PictureWorks ? new ScreenPicture(new object(), Screen.Width, Screen.Height) : null;
    }

    /// <summary>What making a package answers; without it, it fails.</summary>
    public Func<Task<CreatedPackage>> Package { get; set; } = () => throw new NotSupportedException();

    public Task<CreatedPackage> CreatePackageAsync() => Package();

    private static string Name(nint window) =>
        window == OverlayHandle ? "overlay" : window.ToString(CultureInfo.InvariantCulture);
}

internal sealed class FakeOverlaySurface(List<string> journal) : IOverlaySurface
{
    public nint Handle => FakeOverlayDesktop.OverlayHandle;

    public OverlayModel? Model { get; private set; }

    public OverlayView? View { get; private set; }

    public void Open(bool takeFocus) => journal.Add(takeFocus ? "surface:open:focus" : "surface:open:nofocus");

    public void OpenHidden() => journal.Add("surface:open:hidden");

    public void OpenOffScreen() => journal.Add("surface:open:offscreen");

    public void Reveal() => journal.Add("surface:reveal");

    public void Render(OverlayModel model, OverlayView view)
    {
        Model = model;
        View = view;
    }

    /// <summary>The window has the picture of the frozen game, from the start or taken later.</summary>
    public bool ShowsPicture { get; set; }

    public bool CoverBehind()
    {
        journal.Add("surface:cover");
        return ShowsPicture;
    }

    public bool CoverWorks { get; init; } = true;

    public bool CoverWith(ScreenPicture picture)
    {
        journal.Add(CoverWorks ? "surface:cover-with" : "surface:cover-with:refused");
        ShowsPicture |= CoverWorks;
        return CoverWorks;
    }

    public void Close() => journal.Add("surface:close");

    /// <summary>The way out, kept going until the test ends it; null when it is over at once.</summary>
    public TaskCompletionSource? WayOut { get; set; }

    public Task WaitUntilGoneAsync() => WayOut?.Task ?? Task.CompletedTask;
}
