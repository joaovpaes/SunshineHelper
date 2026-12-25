using System.Text.Json.Nodes;
using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>E25a (addendum E25 of docs/adr/0034-transicoes-sem-windows.md): the taskbar hides by itself during the
/// session and comes back as it was.</summary>
public class HideTaskbarModuleTests
{
    private readonly FakeTaskbar _taskbar = new();
    private readonly FakeFlags _flags = new();

    [Fact]
    public async Task Interruptor_desligado_nao_muda_a_barra()
    {
        _flags.On = false;
        var module = NewModule();

        var snapshot = await module.CaptureAsync(Token);
        var applied = await module.ApplyAsync(Playnite, Token);

        applied.Status.ShouldBe(ApplyStatus.NothingToDo);
        _taskbar.Sets.ShouldBeEmpty();
        (await module.RevertAsync(snapshot, Token)).Reverted.ShouldBeTrue();
        _taskbar.Sets.ShouldBeEmpty();
    }

    [Fact]
    public async Task Capture_so_le_e_Apply_liga_o_ocultar_automatico()
    {
        var module = NewModule();

        var snapshot = await module.CaptureAsync(Token);
        _taskbar.Sets.ShouldBeEmpty();
        snapshot.Payload!["autoHide"]!.GetValue<bool>().ShouldBeFalse();

        var applied = await module.ApplyAsync(Playnite, Token);

        applied.Status.ShouldBe(ApplyStatus.Changed);
        _taskbar.AutoHide.ShouldBe(true);
    }

    [Fact]
    public async Task Fim_da_sessao_devolve_a_barra_visivel()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);

        var reverted = await module.RevertAsync(snapshot, Token);

        reverted.Reverted.ShouldBeTrue();
        _taskbar.AutoHide.ShouldBe(false);
        _taskbar.Sets.ShouldBe([true, false]);
    }

    [Fact]
    public async Task Barra_que_ja_se_ocultava_nao_e_tocada_nem_no_fim()
    {
        _taskbar.AutoHide = true;
        var module = NewModule();

        var snapshot = await module.CaptureAsync(Token);
        var applied = await module.ApplyAsync(Playnite, Token);
        await module.RevertAsync(snapshot, Token);

        applied.Status.ShouldBe(ApplyStatus.NothingToDo);
        _taskbar.Sets.ShouldBeEmpty();
        _taskbar.AutoHide.ShouldBe(true);
    }

    [Fact]
    public async Task Pessoa_que_desligou_no_meio_da_sessao_e_respeitada()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);
        _taskbar.AutoHide = false;

        var reverted = await module.RevertAsync(snapshot, Token);

        reverted.Reverted.ShouldBeTrue();
        _taskbar.Sets.ShouldBe([true]);
    }

    [Fact]
    public async Task Depois_de_uma_queda_o_snapshot_gravado_devolve_a_barra()
    {
        // A new instance, as after a crash: only the saved snapshot is known.
        var saved = new ModuleSnapshot { PayloadVersion = 1, Payload = new JsonObject { ["autoHide"] = false } };
        _taskbar.AutoHide = true;

        var reverted = await NewModule().RevertAsync(saved, Token);

        reverted.Reverted.ShouldBeTrue();
        _taskbar.AutoHide.ShouldBe(false);
    }

    [Fact]
    public async Task Windows_recusou_ocultar_vira_falha_com_motivo()
    {
        _taskbar.Refuse = true;
        var module = NewModule();
        await module.CaptureAsync(Token);

        var applied = await module.ApplyAsync(Playnite, Token);

        applied.Status.ShouldBe(ApplyStatus.Failed);
        applied.ErrorMessage.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Sem_barra_para_ler_nao_muda_nada()
    {
        _taskbar.AutoHide = null;
        var module = NewModule();

        var snapshot = await module.CaptureAsync(Token);
        var applied = await module.ApplyAsync(Playnite, Token);
        var reverted = await module.RevertAsync(snapshot, Token);

        applied.Status.ShouldBe(ApplyStatus.NothingToDo);
        reverted.Reverted.ShouldBeTrue();
        _taskbar.Sets.ShouldBeEmpty();
    }

    [Fact]
    public async Task Snapshot_de_versao_desconhecida_e_recusado_sem_mexer()
    {
        _taskbar.AutoHide = true;
        var saved = new ModuleSnapshot { PayloadVersion = 99, Payload = new JsonObject { ["autoHide"] = false } };

        var reverted = await NewModule().RevertAsync(saved, Token);

        reverted.Reverted.ShouldBeFalse();
        _taskbar.Sets.ShouldBeEmpty();
    }

    [Fact]
    public void Barra_oculta_continua_depois_de_reiniciar_o_PC()
    {
        NewModule().SurvivesReboot.ShouldBeTrue();
    }

    [Fact]
    public async Task No_app_Desktop_a_barra_fica_como_estava()
    {
        var module = NewModule();

        var snapshot = await module.CaptureAsync(Token);
        var applied = await module.ApplyAsync(new DesiredEnvironment(), Token);
        var reverted = await module.RevertAsync(snapshot, Token);

        applied.Status.ShouldBe(ApplyStatus.NothingToDo);
        reverted.Reverted.ShouldBeTrue();
        _taskbar.Sets.ShouldBeEmpty();
        _taskbar.AutoHide.ShouldBe(false);
    }

    // CE5 (ADR 0070): the desktop mode shows the taskbar this session hid, also through a change in the middle.
    [Fact]
    public async Task No_modo_desktop_a_barra_aparece_e_volta_a_sumir_no_fim_do_modo()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);

        await module.UncoverAsync(Token);
        _taskbar.AutoHide.ShouldBe(false);
        (await module.ApplyAsync(Playnite, Token)).Status.ShouldBe(ApplyStatus.Changed);
        _taskbar.AutoHide.ShouldBe(false);

        await module.CoverAsync(Token);
        _taskbar.AutoHide.ShouldBe(true);

        await module.RevertAsync(snapshot, Token);
        _taskbar.AutoHide.ShouldBe(false);
    }

    // P2: the stream ends in the desktop mode, the PC goes back to what it was, and only then the mode is over.
    [Fact]
    public async Task Fim_da_transmissao_no_modo_desktop_deixa_a_barra_a_mostra()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);
        await module.UncoverAsync(Token);

        (await module.RevertAsync(snapshot, Token)).Reverted.ShouldBeTrue();
        await module.CoverAsync(Token);

        _taskbar.AutoHide.ShouldBe(false);
        _taskbar.Sets.ShouldBe([true, false]);
    }

    [Fact]
    public async Task Barra_que_a_pessoa_ja_escondia_continua_escondida_no_modo_desktop()
    {
        _taskbar.AutoHide = true;
        var module = NewModule();
        await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);

        await module.UncoverAsync(Token);
        await module.CoverAsync(Token);

        _taskbar.Sets.ShouldBeEmpty();
    }

    // D-BARRA-TROCA-NO-MEIO: every other change of resolution, HDR or FPS in the overlay showed the taskbar again.
    [Fact]
    public async Task Trocas_no_meio_da_sessao_mantem_a_barra_oculta_ate_o_fim()
    {
        var orchestrator = new SessionOrchestrator([NewModule()], new FakeSessionSnapshotStore(), new FakeBootIdentityProvider(), TimeProvider.System);
        await orchestrator.ApplyAsync(TestProfiles.FollowClient(), new ClientRequest { Name = "Sala", GatedApp = true }, null, Token);

        for (int fps = 30; fps <= 90; fps += 30)
        {
            var change = new ActiveEnvironment { ProfileId = "sala", Environment = new DesiredEnvironment { FpsLimit = fps } };
            (await orchestrator.ChangeAsync(change, new HashSet<string>(StringComparer.Ordinal), cancellationToken: Token)).Status.ShouldBe(SessionChangeStatus.Changed);
            _taskbar.AutoHide.ShouldBe(true);
        }

        await orchestrator.RestoreAsync(Token);

        _taskbar.Sets.ShouldBe([true, false], "hidden once, shown once");
    }

    [Fact]
    public async Task Barra_que_nao_responde_durante_a_troca_ainda_volta_no_fim()
    {
        var orchestrator = new SessionOrchestrator([NewModule()], new FakeSessionSnapshotStore(), new FakeBootIdentityProvider(), TimeProvider.System);
        await orchestrator.ApplyAsync(TestProfiles.FollowClient(), new ClientRequest { Name = "Sala", GatedApp = true }, null, Token);

        _taskbar.AutoHide = null; // Explorer is restarting.
        var change = new ActiveEnvironment { ProfileId = "sala", Environment = new DesiredEnvironment { FpsLimit = 60 } };
        await orchestrator.ChangeAsync(change, new HashSet<string>(StringComparer.Ordinal), cancellationToken: Token);
        _taskbar.AutoHide = true;

        await orchestrator.RestoreAsync(Token);

        _taskbar.AutoHide.ShouldBe(false);
    }

    [Fact]
    public async Task Interruptor_desligado_no_meio_da_sessao_devolve_a_barra_na_troca_seguinte()
    {
        var module = NewModule();
        await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);

        _flags.On = false;

        (await module.ApplyAsync(Playnite, Token)).Status.ShouldBe(ApplyStatus.NothingToDo, "the session puts it back");
    }

    [Fact]
    public async Task Barra_que_a_pessoa_passou_a_ocultar_entre_duas_sessoes_e_dela()
    {
        var module = NewModule();
        var first = await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);
        await module.RevertAsync(first, Token);
        _taskbar.AutoHide = true;
        _taskbar.Sets.Clear();

        var second = await module.CaptureAsync(Token);
        (await module.ApplyAsync(Playnite, Token)).Status.ShouldBe(ApplyStatus.NothingToDo);
        await module.RevertAsync(second, Token);

        _taskbar.Sets.ShouldBeEmpty();
    }

    private static DesiredEnvironment Playnite => new() { GatedApp = true };

    private HideTaskbarModule NewModule() => new(_taskbar, _flags, NullDiagnosticLog.Instance);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed class FakeFlags : IFeatureFlags
    {
        public bool On { get; set; } = true;

        public bool IsEnabled(string key) => On && key == FeatureCatalog.HideTaskbarKey;
    }

    private sealed class FakeTaskbar : ITaskbar
    {
        public bool? AutoHide { get; set; } = false;

        public bool Refuse { get; set; }

        public List<bool> Sets { get; } = [];

        public bool? IsAutoHide() => AutoHide;

        public bool SetAutoHide(bool hide)
        {
            Sets.Add(hide);
            if (Refuse)
            {
                return false;
            }

            AutoHide = hide;
            return true;
        }
    }
}
