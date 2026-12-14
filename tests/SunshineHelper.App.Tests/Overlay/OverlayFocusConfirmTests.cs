using Shouldly;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>Q3a: with <c>overlay.freezeFirst</c> on, the app looks again at 100 and 300 ms after the
/// overlay opened and takes the front back if another program (Playnite, say) took it (ADR 0030).</summary>
public sealed class OverlayFocusConfirmTests : OverlayHostTest
{
    private static readonly TimeSpan _first = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan _second = TimeSpan.FromMilliseconds(200);

    [Fact]
    public void Foco_mantido_nao_pede_de_novo()
    {
        OpenFreezeFirst();

        Clock.Advance(_first);
        Clock.Advance(_second);

        Journal.ShouldNotContain("focus:overlay");
        Logged("focus-confirm: 100 ms=ok; 300 ms=ok").ShouldBeTrue();
    }

    [Fact]
    public void Foco_roubado_aos_100_ms_e_retomado()
    {
        OpenFreezeFirst();
        Desktop.Foreground = GameWindow;

        Clock.Advance(_first);

        Journal.ShouldBe(["read:game-front", "focus:overlay"]);
        Desktop.Foreground.ShouldBe((nint)FakeOverlayDesktopHandle);
    }

    [Fact]
    public void Foco_roubado_aos_300_ms_e_retomado()
    {
        OpenFreezeFirst();
        Clock.Advance(_first);

        Desktop.Foreground = GameWindow;
        Clock.Advance(_second);

        Journal.ShouldBe(["read:game-front", "focus:overlay"]);
        Logged("focus-confirm: 100 ms=ok; 300 ms=retaken").ShouldBeTrue();
    }

    [Fact]
    public void Windows_recusa_e_o_log_diz()
    {
        OpenFreezeFirst();
        Desktop.Foreground = GameWindow;
        Desktop.Refused.Add(FakeOverlayDesktopHandle);

        Clock.Advance(_first);
        Clock.Advance(_second);

        Logged("focus-confirm: 100 ms=refused; 300 ms=refused").ShouldBeTrue();
    }

    [Fact]
    public void Sobre_jogo_de_administrador_pede_so_a_tarefa_sem_pedido_proprio()
    {
        // D-OVERLAY-TRAVADA-ABERTURA: the app's own request is always refused there, and trying it holds
        // the drawing thread for ~0.3 s in the middle of the slide in.
        Start(freezeFirst: true);
        Env.FocusElevated(Game);
        Desktop.Refused.Add(FakeOverlayDesktopHandle);
        Host.Open();
        Journal.Clear();

        Clock.Advance(_first);
        Clock.Advance(_second);

        Journal.ShouldNotContain("focus:overlay");
        Journal.ShouldContain("task:Focus:777");
    }

    [Fact]
    public void Desligada_nao_confirma()
    {
        Start(freezeFirst: false);
        Host.Open();
        Journal.Clear();
        Desktop.Foreground = GameWindow;

        Clock.Advance(_first);
        Clock.Advance(_second);

        Journal.ShouldNotContain("focus:overlay");
        Logged("focus-confirm").ShouldBeFalse();
    }

    [Fact]
    public void Sem_pegar_o_foco_nao_confirma()
    {
        Start(takeFocus: false, freezeFirst: true);
        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Journal.Clear();

        Clock.Advance(_first);
        Clock.Advance(_second);

        Logged("focus-confirm").ShouldBeFalse();
    }

    [Fact]
    public void Fechar_antes_do_prazo_cancela_a_confirmacao()
    {
        OpenFreezeFirst();
        Host.Close();
        Journal.Clear();
        Desktop.Foreground = GameWindow;

        Clock.Advance(_first);
        Clock.Advance(_second);

        Journal.ShouldNotContain("focus:overlay");
        Logged("focus-confirm").ShouldBeFalse();
    }

    private const int FakeOverlayDesktopHandle = FakeOverlayDesktop.OverlayHandle;

    /// <summary>Opens with the switch on; the pause takes no time, so the window is up at once.</summary>
    private void OpenFreezeFirst()
    {
        Start(freezeFirst: true);
        Host.Open();
        Journal.Clear();
    }
}
