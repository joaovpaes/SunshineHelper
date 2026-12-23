using System.Collections.Concurrent;
using Shouldly;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Domain.Gamepad;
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
}
