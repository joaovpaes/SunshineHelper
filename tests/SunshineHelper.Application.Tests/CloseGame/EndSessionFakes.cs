using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Playnite;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>Playnite and the gate, for the tests of <see cref="EndSessionService"/>.</summary>
internal sealed class FakePlaynite : IEndSessionPlaynite
{
    private bool _running = true;

    public void NotRunning() => _running = false;

    public bool Gate { get; set; } = true;

    public bool Closes { get; set; } = true;

    public string? Failure { get; set; }

    public int Asked { get; private set; }

    public bool HearsRelease { get; set; } = true;

    public int Released { get; private set; }

    public bool ReleasedWhileRunning { get; private set; }

    public bool ReleaseGate()
    {
        Released++;
        ReleasedWhileRunning |= _running;
        return HearsRelease;
    }

    public bool GateRunning() => Gate;

    public bool PlayniteRunning() => _running;

    public string? RequestShutdown()
    {
        Asked++;
        _running = !Closes;
        return Failure;
    }
}

/// <summary>Whether Playnite still has a game open.</summary>
internal sealed class FakeSignal : IPlayniteGameReader
{
    public bool Open { get; set; }

    public bool GameIsOpen() => Open;

    /// <summary>Ending the session never asks which game: only whether one is open.</summary>
    public PlayniteGameRecord? GameThatMayBeOpen() => throw new NotSupportedException();

    public IDisposable Watch(Action changed) => throw new NotSupportedException();
}
