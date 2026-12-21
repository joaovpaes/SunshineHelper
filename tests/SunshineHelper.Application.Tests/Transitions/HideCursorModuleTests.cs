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
    private readonly FakeCursor _cursor = new();
    private readonly FakeFlags _flags = new();

    [Fact]
    public async Task Interruptor_desligado_nao_mexe_no_mouse()
    {
        _flags.On = false;
        var module = NewModule();

        var snapshot = await module.CaptureAsync(Token);
        var applied = await module.ApplyAsync(new DesiredEnvironment(), Token);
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

        var applied = await module.ApplyAsync(new DesiredEnvironment(), Token);

        applied.Status.ShouldBe(ApplyStatus.Changed);
        _cursor.Calls.ShouldBe(["hide"]);
    }

    [Fact]
    public async Task Fim_da_sessao_recarrega_os_ponteiros_da_pessoa()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(new DesiredEnvironment(), Token);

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

        var applied = await module.ApplyAsync(new DesiredEnvironment(), Token);

        applied.Status.ShouldBe(ApplyStatus.Failed);
        applied.ErrorMessage.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Windows_recusou_devolver_vira_falha_com_motivo()
    {
        _cursor.RefuseRestore = true;
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(new DesiredEnvironment(), Token);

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

    private HideCursorModule NewModule() => new(_cursor, _flags, NullDiagnosticLog.Instance);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed class FakeFlags : IFeatureFlags
    {
        public bool On { get; set; } = true;

        public bool IsEnabled(string key) => On && key == FeatureCatalog.HideCursorKey;
    }

    private sealed class FakeCursor : ISystemCursor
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
