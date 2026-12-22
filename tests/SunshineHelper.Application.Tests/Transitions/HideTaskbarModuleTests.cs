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
