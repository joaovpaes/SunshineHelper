using System.Collections.Concurrent;
using Shouldly;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>D-OVERLAY-PLAYNITE-ENTRADA: the overlay tells Playnite it is not active while it is open and active again
/// when it closes over Playnite.</summary>
public sealed class OverlayPlayniteQuietTests : OverlayHostTest
{
    private const nint PlayniteWindow = 4000;

    private readonly ConcurrentQueue<string> _calls = new();

    /// <summary>What happens when Playnite is told it is active again.</summary>
    private Action? _onActivate;

    [Fact]
    public void Abrir_avisa_o_Playnite_e_fechar_devolve_o_controle()
    {
        Start();
        Services.PlayniteQuiet = NewQuiet();

        Host.Open();
        Step();
        SpinWait.SpinUntil(() => !_calls.IsEmpty, TimeSpan.FromSeconds(5)).ShouldBeTrue();
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Step();
        _calls.Count.ShouldBeGreaterThan(1); // Repeated while open.
        _calls.ShouldAllBe(c => c == "off:" + PlayniteWindow);

        Press(GamepadButtons.B);

        Host.IsOpen.ShouldBeFalse();
        _calls.Last().ShouldBe("on:" + PlayniteWindow);
        int afterClose = _calls.Count;
        Clock.Advance(TimeSpan.FromSeconds(1));
        _calls.Count.ShouldBe(afterClose);
    }

    [Fact]
    public void Sem_o_servico_o_overlay_abre_e_fecha_como_antes()
    {
        OpenReady();

        Press(GamepadButtons.B);

        Journal.ShouldBe(["surface:close", "unfreeze:200", "focus:2000"]);
        _calls.ShouldBeEmpty();
    }

    private PlayniteOverlayQuiet NewQuiet(Func<ForegroundWindow>? front = null) => new(
        new Finder(),
        front ?? (() => new ForegroundWindow(ForegroundStatus.Found, new ProcessIdentity(100, "Playnite.FullscreenApp", DateTimeOffset.UnixEpoch), PlayniteWindow)),
        new Activation(_calls, () => _onActivate?.Invoke()),
        new Settings(),
        Services.Lines);

    private sealed class Finder : IPlayniteWindowFinder
    {
        public nint MainWindow(IReadOnlyList<string> processNames) => PlayniteWindow;
    }

    private sealed class Activation(ConcurrentQueue<string> calls, Action onActivate) : IPlayniteActivation
    {
        public PlaynitePlace Place(nint window) => PlaynitePlace.Behind;

        public bool Activate(nint window)
        {
            onActivate();
            calls.Enqueue("on:" + window);
            return true;
        }

        public bool Deactivate(nint window)
        {
            calls.Enqueue("off:" + window);
            return true;
        }
    }

    private sealed class Settings : ICurrentSettingsProvider
    {
        public AppSettings Current { get; } = AppSettings.CreateDefault();
    }

    [Fact]
    public void Closing_the_game_tells_Playnite_it_is_back_in_front()
    {
        // D-PLAYNITE-PRESO-EM-EXECUCAO: with the game in front when the overlay closes, Playnite stays "not active";
        // it must not stay so after the game is gone.
        Start();
        Services.PlayniteQuiet = NewQuiet(() => Env.Foreground);
        Services.Playnite.Record(@"D:\Games\Charlie");
        Services.Playnite.Search.InFolder.Add(new FoundProcess(Game, GameWindow, Elevated: false));
        Env.ClosesPolitely.Add(Game.Id);
        Host.Open();
        Step();
        SpinWait.SpinUntil(() => !_calls.IsEmpty, TimeSpan.FromSeconds(5)).ShouldBeTrue();

        Choose(OverlayItem.CloseGame);
        Press(GamepadButtons.A);

        Host.IsOpen.ShouldBeFalse();
        SpinWait.SpinUntil(() => _calls.Contains("on:" + PlayniteWindow), TimeSpan.FromSeconds(5)).ShouldBeTrue();
    }

    /// <summary>Opens over the game, with the question of "Close the game" on screen.</summary>
    private PlayniteOverlayQuiet AskToCloseTheGame()
    {
        Start();
        PlayniteOverlayQuiet quiet = NewQuiet(() => Env.Foreground);
        Services.PlayniteQuiet = quiet;
        Services.Playnite.Record(@"D:\Games\Charlie");
        Services.Playnite.Search.InFolder.Add(new FoundProcess(Game, GameWindow, Elevated: false));
        Host.Open();
        Step();
        WaitUntilTold(quiet, "overlay opened");
        Choose(OverlayItem.CloseGame);
        return quiet;
    }

    private bool ToldActive => _calls.Contains("on:" + PlayniteWindow);

    [Fact]
    public void Playnite_is_told_only_when_the_game_is_gone_also_by_force()
    {
        PlayniteOverlayQuiet quiet = AskToCloseTheGame();
        Press(GamepadButtons.A);
        Services.CloseGameAlert!.Snapshot().Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        SpinWait.SpinUntil(() => ToldActive, TimeSpan.FromMilliseconds(100)).ShouldBeFalse();

        Services.Lines.Entries.Clear();
        Host.Open();
        Step();
        WaitUntilTold(quiet, "overlay opened");
        Choose(OverlayItem.CloseGame);
        Press(GamepadButtons.A);

        Services.CloseGameAlert.Snapshot().Result.ShouldBe(CloseGameResult.Forced);
        SpinWait.SpinUntil(() => ToldActive, TimeSpan.FromSeconds(5)).ShouldBeTrue();
    }

    [Fact]
    public void A_game_that_leaves_late_tells_Playnite_too_and_not_on_the_thread_of_the_overlay()
    {
        // Finding the window of Playnite reads the list of programs.
        int? thread = null;
        _onActivate = () => thread = Environment.CurrentManagedThreadId;
        AskToCloseTheGame();
        Env.LeavesSlowly.Add(Game.Id);

        // Not a thread of the pool, which could be the same one.
        var overlay = new Thread(() => Press(GamepadButtons.A));
        overlay.Start();
        overlay.Join();

        SpinWait.SpinUntil(() => ToldActive, TimeSpan.FromSeconds(5)).ShouldBeTrue();
        thread.ShouldNotBe(overlay.ManagedThreadId);
    }

    [Fact]
    public void An_error_while_telling_Playnite_goes_to_the_log()
    {
        _onActivate = () => throw new InvalidOperationException("no window");
        AskToCloseTheGame();
        Env.ClosesPolitely.Add(Game.Id);

        Press(GamepadButtons.A);

        SpinWait.SpinUntil(() => Logged("launcher returned failed in the background: InvalidOperationException: no window"), TimeSpan.FromSeconds(5)).ShouldBeTrue();
    }

    [Fact]
    public void While_open_Playnite_is_told_again_every_250_ms_and_from_the_first_frame_of_each_opening()
    {
        Start();
        PlayniteOverlayQuiet quiet = NewQuiet();
        Services.PlayniteQuiet = quiet;
        Host.Open();
        WaitUntilTold(quiet, "overlay opened");
        _calls.Count.ShouldBe(1);

        Step();
        _calls.Count.ShouldBe(2);
        Step();
        Step();
        _calls.Count.ShouldBe(2);
        Clock.Advance(TimeSpan.FromMilliseconds(250));
        Step();
        _calls.Count.ShouldBe(3);

        // Closed and open again before the 250 ms are over: the new opening does not wait for them.
        Host.Close();
        Services.Lines.Entries.Clear();
        _calls.Clear();
        Host.Open();
        WaitUntilTold(quiet, "overlay opened");
        Step();
        _calls.Count.ShouldBe(2);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void While_Playnite_comes_to_the_front_it_is_not_told_it_is_not_active(bool comes)
    {
        // REF4: Windows may switch a moment after the request, and the overlay goes on drawing meanwhile.
        Start(playniteLauncher: true);
        Show(Env.Start(100, "Playnite.FullscreenApp", Game.StartedAt.AddMinutes(-5)), (int)PlayniteWindow);
        PlayniteOverlayQuiet quiet = NewQuiet();
        Services.PlayniteQuiet = quiet;
        Host.Open();
        Step();
        WaitUntilTold(quiet, "overlay opened");
        TaskCompletionSource late = Desktop.LateSwitch = new();
        if (!comes)
        {
            Desktop.Refused.Add(PlayniteWindow);
        }

        Choose(OverlayItem.BackToPlaynite);
        Journal[^1].ShouldBe("focus:4000");
        _calls.Clear();
        Clock.Advance(TimeSpan.FromMilliseconds(250));
        Step();
        _calls.ShouldBeEmpty();

        late.SetResult();
        Step();

        // In front, Playnite gets the controller; refused, it goes on being kept quiet.
        Host.IsOpen.ShouldBe(!comes);
        _calls.ShouldBe([(comes ? "on:" : "off:") + PlayniteWindow]);
    }

    [Fact]
    public void A_change_of_the_screen_tells_Playnite_at_once_and_1_and_3_seconds_after()
    {
        Start();
        PlayniteOverlayQuiet quiet = NewQuiet();
        Services.PlayniteQuiet = quiet;
        Host.Open();
        Step();
        WaitUntilTold(quiet, "overlay opened");
        GoTo(OverlayScreen.Adjust);
        Press(GamepadButtons.DPadRight);

        Press(GamepadButtons.A);
        WaitUntilTold(quiet, "after the change");
        Told("1 s after the change").ShouldBeFalse();

        Clock.Advance(TimeSpan.FromSeconds(1));
        WaitUntilTold(quiet, "1 s after the change");
        Told("3 s after the change").ShouldBeFalse();

        Clock.Advance(TimeSpan.FromSeconds(2));
        WaitUntilTold(quiet, "3 s after the change");
    }

    [Fact]
    public void Playnite_gets_the_controller_back_only_after_it_has_the_front_again()
    {
        Start(exceptGame: true);
        Desktop.Foreground = PlayniteWindow;
        PlayniteOverlayQuiet quiet = NewQuiet(() => new ForegroundWindow(
            ForegroundStatus.Found,
            new ProcessIdentity(100, Desktop.Foreground == PlayniteWindow ? "Playnite.FullscreenApp" : "SunshineHelper", DateTimeOffset.UnixEpoch),
            Desktop.Foreground));
        Services.PlayniteQuiet = quiet;
        Host.Open();
        WaitUntilTold(quiet, "overlay opened");
        Step();

        Press(GamepadButtons.B);

        Host.IsOpen.ShouldBeFalse();
        _calls.Last().ShouldBe("on:" + PlayniteWindow);
    }

    /// <summary>Playnite is told off the test's thread: waits for the line of the log, then for the service to be free
    /// (a request that finds it busy is skipped on purpose). The call that waits does nothing else here.</summary>
    private void WaitUntilTold(PlayniteOverlayQuiet quiet, string moment)
    {
        Task told = Services.Lines.WaitForAsync(DiagnosticLevel.Info, moment + ": told Playnite it is not active");
        SpinWait.SpinUntil(() => told.IsCompleted, TimeSpan.FromSeconds(5)).ShouldBeTrue();
        quiet.LauncherReturned();
    }

    private bool Told(string moment) => Services.Lines.Contains(DiagnosticLevel.Info, moment + ": told Playnite");
}
