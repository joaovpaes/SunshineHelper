using System.Text.Json.Nodes;
using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>I41 (docs/adr/0066-ocultar-o-mouse-na-transmissao.md): the mouse pointer is hidden during the session and
/// Windows reloads the person's pointers at the end.</summary>
public class HideCursorModuleTests
{
    private readonly SessionCursorTests.FakeCursor _cursor = new();
    private readonly FakeFlags _flags = new();
    private readonly SessionCursor _session;

    public HideCursorModuleTests()
    {
        _session = new SessionCursor(_cursor);
    }

    [Fact]
    public async Task Interruptor_desligado_nao_mexe_no_mouse()
    {
        _flags.On = false;
        var module = NewModule();

        var snapshot = await module.CaptureAsync(Token);
        var applied = await module.ApplyAsync(Playnite, Token);
        var reverted = await module.RevertAsync(snapshot, Token);

        applied.Status.ShouldBe(ApplyStatus.NothingToDo);
        reverted.Reverted.ShouldBeTrue();
        _cursor.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Capture_so_le_e_Apply_esconde_o_mouse()
    {
        var module = NewModule();

        var snapshot = await module.CaptureAsync(Token);
        _cursor.Calls.ShouldBeEmpty();
        snapshot.Payload!["hide"]!.GetValue<bool>().ShouldBeTrue();

        var applied = await module.ApplyAsync(Playnite, Token);

        applied.Status.ShouldBe(ApplyStatus.Changed);
        _cursor.Calls.ShouldBe(["hide"]);
    }

    [Fact]
    public async Task Fim_da_sessao_recarrega_os_ponteiros_da_pessoa()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);

        var reverted = await module.RevertAsync(snapshot, Token);

        reverted.Reverted.ShouldBeTrue();
        _cursor.Calls.ShouldBe(["hide", "restore"]);
    }

    [Fact]
    public async Task Depois_de_uma_queda_o_snapshot_gravado_devolve_o_mouse_mesmo_com_o_interruptor_desligado()
    {
        // A new instance, as after a crash; the person turned the switch off meanwhile.
        _flags.On = false;
        var saved = new ModuleSnapshot { PayloadVersion = 1, Payload = new JsonObject { ["hide"] = true } };

        var reverted = await NewModule().RevertAsync(saved, Token);

        reverted.Reverted.ShouldBeTrue();
        _cursor.Calls.ShouldBe(["restore"]);
    }

    [Fact]
    public async Task Windows_recusou_esconder_vira_falha_com_motivo()
    {
        _cursor.RefuseHide = true;
        var module = NewModule();
        await module.CaptureAsync(Token);

        var applied = await module.ApplyAsync(Playnite, Token);

        applied.Status.ShouldBe(ApplyStatus.Failed);
        applied.ErrorMessage.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Windows_recusou_devolver_vira_falha_com_motivo()
    {
        _cursor.RefuseRestore = true;
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);

        var reverted = await module.RevertAsync(snapshot, Token);

        reverted.Reverted.ShouldBeFalse();
    }

    [Fact]
    public async Task Snapshot_de_versao_desconhecida_e_recusado_sem_mexer()
    {
        var saved = new ModuleSnapshot { PayloadVersion = 99, Payload = new JsonObject { ["hide"] = true } };

        var reverted = await NewModule().RevertAsync(saved, Token);

        reverted.Reverted.ShouldBeFalse();
        _cursor.Calls.ShouldBeEmpty();
    }

    [Fact]
    public void Windows_devolve_o_mouse_sozinho_ao_reiniciar()
    {
        NewModule().SurvivesReboot.ShouldBeFalse();
    }

    [Fact]
    public async Task A_chave_do_overlay_vale_so_entre_o_comeco_e_o_fim_da_sessao()
    {
        var module = NewModule();
        _session.State.ShouldBeNull();

        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);
        _session.State.ShouldBe(true);

        await module.RevertAsync(snapshot, Token);
        _session.State.ShouldBeNull();
    }

    [Fact]
    public async Task Com_o_interruptor_desligado_a_chave_do_overlay_fica_apagada()
    {
        _flags.On = false;
        var module = NewModule();

        await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);

        _session.State.ShouldBeNull();
    }

    [Fact]
    public async Task No_app_Desktop_o_mouse_fica_e_a_chave_do_overlay_fica_apagada()
    {
        var module = NewModule();

        var snapshot = await module.CaptureAsync(Token);
        var applied = await module.ApplyAsync(new DesiredEnvironment(), Token);

        applied.Status.ShouldBe(ApplyStatus.NothingToDo);
        _cursor.Calls.ShouldBeEmpty();
        _session.State.ShouldBeNull();
        (await module.RevertAsync(snapshot, Token)).Reverted.ShouldBeTrue();
    }

    [Fact]
    public async Task Interruptor_ligado_no_meio_da_sessao_nao_esconde_sem_o_snapshot_saber()
    {
        _flags.On = false;
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);

        _flags.On = true;
        var applied = await module.ApplyAsync(Playnite, Token);

        applied.Status.ShouldBe(ApplyStatus.NothingToDo);
        _cursor.Calls.ShouldBeEmpty();
        snapshot.Payload!["hide"]!.GetValue<bool>().ShouldBeFalse();
    }

    [Fact]
    public async Task Depois_do_fim_uma_troca_atrasada_nao_esconde_mais()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.RevertAsync(snapshot, Token);

        var applied = await module.ApplyAsync(Playnite, Token);

        applied.Status.ShouldBe(ApplyStatus.NothingToDo);
        _cursor.Calls.ShouldBe(["restore"]);
    }

    // D-MOUSE-ESCONDE-DE-NOVO: a change of resolution, HDR, FPS or profile in the overlay applies every module again.
    [Fact]
    public async Task Mouse_que_a_pessoa_mostrou_continua_a_mostra_depois_de_uma_troca()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);
        _session.Change(hidden: false);

        var changed = await module.ApplyAsync(Playnite, Token);

        changed.Status.ShouldBe(ApplyStatus.Changed, "the end still reloads the pointers");
        _session.State.ShouldBe(false);
        (await module.RevertAsync(snapshot, Token)).Reverted.ShouldBeTrue();
        _cursor.Calls.ShouldBe(["hide", "restore", "restore"]);
    }

    [Fact]
    public async Task Mouse_emprestado_para_a_janela_do_launcher_atravessa_a_troca_e_depois_some()
    {
        var module = NewModule();
        await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);
        _session.Lend();

        await module.ApplyAsync(Playnite, Token);

        _session.State.ShouldBe(false);
        _session.TakeBack().ShouldBeTrue();
        _session.State.ShouldBe(true);
    }

    [Fact]
    public async Task Mouse_escondido_e_escondido_outra_vez_na_troca()
    {
        var module = NewModule();
        await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);

        await module.ApplyAsync(Playnite, Token); // Windows may load the pointers again when the screen changes.

        _cursor.Calls.ShouldBe(["hide", "hide"]);
    }

    private static DesiredEnvironment Playnite => new() { GatedApp = true };

    private HideCursorModule NewModule() => new(_session, _flags, NullDiagnosticLog.Instance);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed class FakeFlags : IFeatureFlags
    {
        public bool On { get; set; } = true;

        public bool IsEnabled(string key) => On && key == FeatureCatalog.HideCursorKey;
    }

}
