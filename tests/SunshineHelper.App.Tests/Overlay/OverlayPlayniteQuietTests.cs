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
        new Activation(_calls),
        new Settings(),
        Services.Lines);

    private sealed class Finder : IPlayniteWindowFinder
    {
        public nint MainWindow(IReadOnlyList<string> processNames) => PlayniteWindow;
    }

    private sealed class Activation(ConcurrentQueue<string> calls) : IPlayniteActivation
    {
        public PlaynitePlace Place(nint window) => PlaynitePlace.Behind;

        public bool Activate(nint window)
        {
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
