using Shouldly;
using SunshineHelper.Application.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>I41b (docs/adr/0066-ocultar-o-mouse-na-transmissao.md): the "Mouse" row of the overlay shows or hides the
/// pointer only while the session's snapshot will reload the person's pointers at the end.</summary>
public class SessionCursorTests
{
    private readonly FakeCursor _cursor = new();

    [Fact]
    public void Sem_sessao_que_esconde_o_mouse_a_chave_fica_apagada_e_nao_mexe()
    {
        var cursor = new SessionCursor(_cursor);

        cursor.State.ShouldBeNull();
        cursor.Change(hidden: false).ShouldBeNull();
        _cursor.Calls.ShouldBeEmpty();
    }

    [Fact]
    public void Sessao_que_esconde_o_mouse_comeca_visivel_ate_esconder()
    {
        var cursor = new SessionCursor(_cursor);

        cursor.Arm();
        cursor.State.ShouldBe(false);

        cursor.Hide().ShouldBeTrue();
        cursor.State.ShouldBe(true);
    }

    [Fact]
    public void A_chave_mostra_e_esconde_de_novo()
    {
        var cursor = new SessionCursor(_cursor);
        cursor.Arm();
        cursor.Hide();

        cursor.Change(hidden: false).ShouldBe(false);
        cursor.Change(hidden: true).ShouldBe(true);

        _cursor.Calls.ShouldBe(["hide", "restore", "hide"]);
    }

    [Fact]
    public void Windows_recusou_mostrar_o_mouse_continua_escondido()
    {
        var cursor = new SessionCursor(_cursor);
        cursor.Arm();
        cursor.Hide();
        _cursor.RefuseRestore = true;

        cursor.Change(hidden: false).ShouldBe(true);
    }

    [Fact]
    public void Fim_da_sessao_apaga_a_chave()
    {
        var cursor = new SessionCursor(_cursor);
        cursor.Arm();
        cursor.Hide();

        cursor.Restore();
        cursor.Disarm();

        cursor.State.ShouldBeNull();
        cursor.Change(hidden: true).ShouldBeNull();
        _cursor.Calls.ShouldBe(["hide", "restore"]);
    }

    [Fact]
    public void Emprestado_o_mouse_aparece_e_depois_volta_a_sumir()
    {
        var cursor = new SessionCursor(_cursor);
        cursor.Arm();
        cursor.Hide();

        cursor.Lend().ShouldBeTrue();
        cursor.State.ShouldBe(false);
        cursor.TakeBack().ShouldBeTrue();
        cursor.State.ShouldBe(true);

        _cursor.Calls.ShouldBe(["hide", "restore", "hide"]);
    }

    [Fact]
    public void So_empresta_o_mouse_que_o_app_escondeu()
    {
        var cursor = new SessionCursor(_cursor);
        cursor.Lend().ShouldBeFalse("no session");

        cursor.Arm();
        cursor.Lend().ShouldBeFalse("it already shows");
        cursor.TakeBack().ShouldBeFalse("the person may have shown it");

        _cursor.Calls.ShouldBeEmpty();
    }

    [Fact]
    public void A_escolha_na_linha_Mouse_vale_mais_que_o_emprestimo()
    {
        var cursor = new SessionCursor(_cursor);
        cursor.Arm();
        cursor.Hide();
        cursor.Lend();

        cursor.Change(hidden: false).ShouldBe(false);
        cursor.TakeBack().ShouldBeFalse();

        cursor.State.ShouldBe(false);
    }

    [Fact]
    public void Transmissao_que_acabou_com_o_mouse_emprestado_nao_o_esconde_de_novo()
    {
        var cursor = new SessionCursor(_cursor);
        cursor.Arm();
        cursor.Hide();
        cursor.Lend();
        cursor.Disarm();
        cursor.Restore();

        cursor.TakeBack().ShouldBeFalse();
        cursor.Arm();
        cursor.TakeBack().ShouldBeFalse("a new session starts clean");

        _cursor.Calls.ShouldBe(["hide", "restore", "restore"]);
    }

    internal sealed class FakeCursor : ISystemCursor
    {
        public bool RefuseHide { get; set; }

        public bool RefuseRestore { get; set; }

        public List<string> Calls { get; } = [];

        public bool Hide()
        {
            Calls.Add("hide");
            return !RefuseHide;
        }

        public bool Restore()
        {
            Calls.Add("restore");
            return !RefuseRestore;
        }
    }
}
