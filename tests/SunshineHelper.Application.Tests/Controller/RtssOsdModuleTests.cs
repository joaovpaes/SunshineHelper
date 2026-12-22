using System.Text.Json.Nodes;
using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

/// <summary>I32 (addendum I32 of docs/adr/0015-overlay-pelo-controle.md): RTSS's statistics, changed from the overlay,
/// go back as they were when the stream ends (P2).</summary>
public sealed class RtssOsdModuleTests
{
    private readonly FakeOsd _osd = new();

    [Fact]
    public async Task Snapshot_sem_nada_gravado_nao_devolve_nada()
    {
        // A snapshot of a build with the old switch off: nothing written down.
        var module = NewModule();
        var snapshot = new ModuleSnapshot { PayloadVersion = 1, Payload = null };
        _osd.Visible = false; // The person's own hotkey during the stream.
        var reverted = await module.RevertAsync(snapshot, Token);

        reverted.Reverted.ShouldBeTrue();
        _osd.Sets.ShouldBeEmpty();
        _osd.Visible.ShouldBe(false);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Capture_so_le_e_a_transmissao_comeca_com_as_estatisticas_escondidas(bool before)
    {
        _osd.Visible = before;
        var module = NewModule();

        var snapshot = await module.CaptureAsync(Token);
        _osd.Sets.ShouldBeEmpty();
        var applied = await module.ApplyAsync(new DesiredEnvironment(), Token);

        snapshot.Payload!["visible"]!.GetValue<bool>().ShouldBe(before);
        applied.Status.ShouldBe(ApplyStatus.Changed); // Or the orchestrator would never revert it.
        _osd.Visible.ShouldBe(false);
    }

    [Fact]
    public async Task Troca_no_meio_da_transmissao_nao_esconde_o_que_o_overlay_ligou()
    {
        var module = NewModule();
        await module.CaptureAsync(Token);
        await module.ApplyAsync(new DesiredEnvironment(), Token);
        _osd.Change(true); // A on the overlay's row.

        await module.ApplyAsync(new DesiredEnvironment(), Token); // A profile change applies every module again.

        _osd.Visible.ShouldBe(true);
    }

    [Fact]
    public async Task Sem_Rtss_nao_ha_o_que_fazer()
    {
        _osd.Visible = null;

        var applied = await NewModule().ApplyAsync(new DesiredEnvironment(), Token);

        applied.Status.ShouldBe(ApplyStatus.NothingToDo);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Fim_da_sessao_devolve_as_estatisticas_como_estavam(bool before)
    {
        _osd.Visible = before;
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        _osd.Change(!before); // A on the overlay's row.

        var reverted = await module.RevertAsync(snapshot, Token);

        reverted.Reverted.ShouldBeTrue();
        _osd.Visible.ShouldBe(before);
        _osd.Sets.ShouldBe([!before, before]);
    }

    [Fact]
    public async Task Ja_como_estava_nao_mexe()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);

        await module.RevertAsync(snapshot, Token);

        _osd.Sets.ShouldBeEmpty();
    }

    [Fact]
    public async Task Rtss_fechado_no_comeco_nao_grava_nada()
    {
        _osd.Visible = null;
        var module = NewModule();

        var snapshot = await module.CaptureAsync(Token);
        _osd.Visible = false;
        await module.RevertAsync(snapshot, Token);

        snapshot.Payload.ShouldBeNull();
        _osd.Sets.ShouldBeEmpty();
    }

    [Fact]
    public async Task Rtss_fechado_no_fim_nao_e_falha()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        _osd.Visible = null;

        var reverted = await module.RevertAsync(snapshot, Token);

        reverted.Reverted.ShouldBeTrue();
        _osd.Sets.ShouldBeEmpty();
    }

    [Fact]
    public async Task Rtss_que_recusa_vira_aviso_sem_prender_a_sessao()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        _osd.Visible = false;
        _osd.Refuse = true;

        var reverted = await module.RevertAsync(snapshot, Token);

        reverted.Reverted.ShouldBeTrue();
        reverted.ErrorMessage.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Depois_de_uma_queda_o_snapshot_gravado_devolve_as_estatisticas()
    {
        var saved = new ModuleSnapshot { PayloadVersion = 1, Payload = new JsonObject { ["visible"] = true } };
        _osd.Visible = false;

        var reverted = await NewModule().RevertAsync(saved, Token);

        reverted.Reverted.ShouldBeTrue();
        _osd.Visible.ShouldBe(true);
    }

    [Fact]
    public async Task Snapshot_de_versao_desconhecida_e_recusado_sem_mexer()
    {
        var saved = new ModuleSnapshot { PayloadVersion = 99, Payload = new JsonObject { ["visible"] = true } };
        _osd.Visible = false;

        var reverted = await NewModule().RevertAsync(saved, Token);

        reverted.Reverted.ShouldBeFalse();
        _osd.Sets.ShouldBeEmpty();
    }

    [Fact]
    public async Task Sessao_inteira_devolve_o_que_o_overlay_mudou()
    {
        // D-RTSS-OSD-DEVOLVE: a module answering "nothing to do" is never reverted by the orchestrator.
        var orchestrator = new SessionOrchestrator(
            [NewModule()], new FakeSessionSnapshotStore(), new FakeBootIdentityProvider(), TimeProvider.System);
        await orchestrator.ApplyAsync(TestProfiles.FollowClient(), TestProfiles.Request(), Token);
        _osd.Visible.ShouldBe(false); // The stream starts without them.

        await orchestrator.RestoreAsync(Token);

        _osd.Visible.ShouldBe(true);
    }

    private RtssOsdModule NewModule() => new(_osd, NullDiagnosticLog.Instance);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed class FakeOsd : IRtssOsd
    {
        public bool? Visible { get; set; } = true;

        public bool Refuse { get; set; }

        public List<bool> Sets { get; } = [];

        public bool? Read() => Visible;

        public bool? Change(bool visible)
        {
            Sets.Add(visible);
            if (!Refuse && Visible is not null)
            {
                Visible = visible;
            }

            return Visible;
        }
    }
}
