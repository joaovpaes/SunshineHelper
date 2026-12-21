using Shouldly;
using SunshineHelper.Application.Pause;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>PV2 (D-OVERLAY-PAUSA-QUADROS): with <c>overlay.coverGame</c> on, the picture of the screen is taken only when
/// the game was frozen before the overlay shows, right after the freeze, and the window is made with it.</summary>
public sealed class OverlayCoverGameTests : OverlayHostTest
{
    [Fact]
    public void Ligada_tira_a_foto_depois_de_congelar_e_antes_de_abrir()
    {
        Start(freezeFirst: true, coverGame: true);

        Host.Open();

        Journal.ShouldBe(["read:game-front", "freeze:200", "picture", "surface:open:focus", "focus:overlay"]);
        Desktop.Cover.ShouldNotBeNull();
    }

    [Fact]
    public void Desligada_abre_como_hoje()
    {
        Start(freezeFirst: true);

        Host.Open();

        Journal.ShouldNotContain("picture");
        Desktop.Cover.ShouldBeNull();
    }

    [Fact]
    public void Sem_congelar_antes_de_mostrar_nao_tira_foto()
    {
        Start(freezeFirst: false, coverGame: true);

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        Journal.ShouldNotContain("picture");
        Desktop.Cover.ShouldBeNull();
    }

    [Fact]
    public void Pausa_que_falhou_nao_tira_foto()
    {
        // The game still runs behind: a picture would hide it.
        Start(freezeFirst: true, coverGame: true);
        Services.Pauser.FreezeResult = ProcessPauseResult.Failed;

        Host.Open();

        Journal.ShouldNotContain("picture");
        Desktop.Cover.ShouldBeNull();
    }

    [Fact]
    public void Programa_que_nao_se_pausa_nao_tira_foto()
    {
        Start(freezeFirst: true, coverGame: true);
        Env.Focus(Other);
        Desktop.ForegroundProcessId = Other.Id;

        Host.Open();

        Journal.ShouldNotContain("picture");
        Desktop.Cover.ShouldBeNull();
    }

    [Fact]
    public void Foto_recusada_abre_como_hoje_e_avisa_no_log()
    {
        Start(freezeFirst: true, coverGame: true);
        Desktop.PictureWorks = false;

        Host.Open();

        Journal.ShouldBe(["read:game-front", "freeze:200", "picture", "surface:open:focus", "focus:overlay"]);
        Desktop.Cover.ShouldBeNull();
        Logged("could not take the picture of the frozen game").ShouldBeTrue();
    }

    // Over a game that runs as administrator (one run of the task), the window is already on screen, unseen, when the
    // game freezes: the picture goes into it after the answer and before it comes in.
    private void OpenOverAdministrator()
    {
        Env.FocusElevated(Game);
        Host.Open();
        SpinWait.SpinUntil(() => Journal.Contains("surface:reveal"), TimeSpan.FromSeconds(2)).ShouldBeTrue();
    }

    [Fact]
    public void Jogo_de_administrador_recebe_a_foto_depois_de_congelar_e_antes_de_aparecer()
    {
        Start(freezeFirst: true, oneRun: true, coverGame: true);

        OpenOverAdministrator();

        Journal.IndexOf("task:SuspendAndFocus:200:777").ShouldBeLessThan(Journal.IndexOf("picture"));
        Journal.IndexOf("surface:open:hidden").ShouldBeLessThan(Journal.IndexOf("picture"));
        Journal.IndexOf("picture").ShouldBeLessThan(Journal.IndexOf("surface:cover-with"));
        Journal.IndexOf("surface:cover-with").ShouldBeLessThan(Journal.IndexOf("surface:reveal"));
        Desktop.Cover.ShouldBeNull();
    }

    [Fact]
    public void Jogo_de_administrador_com_a_chave_desligada_aparece_como_hoje()
    {
        Start(freezeFirst: true, oneRun: true);

        OpenOverAdministrator();

        Journal.ShouldNotContain("picture");
        Journal.ShouldNotContain("surface:cover-with");
    }

    [Fact]
    public void Jogo_de_administrador_sem_resposta_nao_tira_foto()
    {
        // Past 1.5 s the game may still run behind: a picture would hide it.
        Start(freezeFirst: true, oneRun: true, coverGame: true);
        Services.AdminTask.Hold = new TaskCompletionSource();

        Env.FocusElevated(Game);
        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(1500));

        Journal.ShouldContain("surface:reveal");
        Journal.ShouldNotContain("picture");
    }

    [Fact]
    public void Janela_que_nao_aceita_a_foto_aparece_como_hoje_e_avisa_no_log()
    {
        Start(freezeFirst: true, oneRun: true, coverGame: true);
        Desktop.SurfaceCovers = false;

        OpenOverAdministrator();

        Journal.ShouldContain("surface:cover-with:refused");
        Journal.ShouldContain("surface:reveal");
        Logged("the picture of the frozen game needs the window mixed by Windows").ShouldBeTrue();
    }

    [Fact]
    public void O_tamanho_da_foto_vai_ao_log_nos_dois_caminhos()
    {
        // D-OVERLAY-FOTO-ZOOM: a picture smaller than the screen shows as a zoom; the log tells the size.
        Start(freezeFirst: true, coverGame: true);
        Host.Open();
        Logged("picture of the frozen game: ").ShouldBeTrue();
        Host.Close();
        Clock.Advance(TimeSpan.FromSeconds(1));

        Start(freezeFirst: true, oneRun: true, coverGame: true);
        OpenOverAdministrator();
        Logged("picture of the frozen game: ").ShouldBeTrue();
    }

    [Fact]
    public void O_tempo_da_foto_tem_passo_proprio_no_log()
    {
        Start(freezeFirst: true, coverGame: true);
        Desktop.OnPicture = () => Clock.Advance(TimeSpan.FromMilliseconds(7));

        Host.Open();

        Logged("open steps: prepare-ms=0; freeze-ms=0; picture-ms=7; create-ms=0;").ShouldBeTrue();
    }
}
