using Shouldly;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Playnite;

/// <summary>E12c: the session asks the Playnite extension for its session options through a file, and the end of the
/// session (or the recovery after a crash) takes the request back.</summary>
public class PlayniteSessionModuleTests
{
    private readonly FakeRequest _request = new();
    private readonly FakeFlags _flags = new() { On = true };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PlayniteSessionModule NewModule() => new(_request, _flags);

    [Fact]
    public async Task Interruptor_desligado_nao_pede_nada()
    {
        _flags.On = false;
        var module = NewModule();

        (await module.ApplyAsync(new DesiredEnvironment(), Token)).Status.ShouldBe(ApplyStatus.NothingToDo);

        _request.Exists.ShouldBeFalse();
    }

    [Fact]
    public async Task Capture_nao_pede_e_Apply_grava_o_pedido()
    {
        var module = NewModule();

        await module.CaptureAsync(Token);
        _request.Exists.ShouldBeFalse();

        (await module.ApplyAsync(new DesiredEnvironment(), Token)).Status.ShouldBe(ApplyStatus.Changed);
        _request.Exists.ShouldBeTrue();
    }

    [Fact]
    public async Task Revert_apaga_o_pedido()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(new DesiredEnvironment(), Token);

        (await module.RevertAsync(snapshot, Token)).Reverted.ShouldBeTrue();

        _request.Exists.ShouldBeFalse();
    }

    [Fact]
    public async Task Revert_apaga_o_pedido_mesmo_com_o_interruptor_desligado()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(new DesiredEnvironment(), Token);
        _flags.On = false;

        await module.RevertAsync(snapshot, Token);

        _request.Exists.ShouldBeFalse();
    }

    [Fact]
    public async Task Pedido_que_nao_grava_falha_o_Apply()
    {
        _request.Broken = true;

        (await NewModule().ApplyAsync(new DesiredEnvironment(), Token)).Status.ShouldBe(ApplyStatus.Failed);
    }

    [Fact]
    public async Task Pedido_que_nao_apaga_falha_o_Revert()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(new DesiredEnvironment(), Token);
        _request.Broken = true;

        (await module.RevertAsync(snapshot, Token)).Reverted.ShouldBeFalse();
    }

    [Fact]
    public async Task Snapshot_de_versao_desconhecida_ainda_apaga_o_pedido()
    {
        var module = NewModule();
        await module.ApplyAsync(new DesiredEnvironment(), Token);

        var reverted = await module.RevertAsync(new ModuleSnapshot { PayloadVersion = 99 }, Token);

        reverted.Reverted.ShouldBeTrue();
        _request.Exists.ShouldBeFalse();
    }

    [Fact]
    public void Modulo_sobrevive_ao_reinicio_e_volta_antes_do_audio()
    {
        var module = NewModule();

        module.Id.ShouldBe("playnite-session");
        module.SurvivesReboot.ShouldBeTrue();
        module.Order.ShouldBeGreaterThan(5);
    }

    [Fact]
    public void Interruptor_vem_ligado_desde_o_PV0()
    {
        FeatureCatalog.PlayniteSessionSettingsKey.ShouldBe("playnite.sessionSettings");
        FeatureCatalog.IsOnByDefault(FeatureCatalog.PlayniteSessionSettingsKey).ShouldBeTrue();
    }

    private sealed class FakeFlags : IFeatureFlags
    {
        public bool On { get; set; }

        public bool IsEnabled(string key) => On && key == FeatureCatalog.PlayniteSessionSettingsKey;
    }

    private sealed class FakeRequest : IPlayniteSessionRequest
    {
        public bool Exists { get; private set; }

        public bool Broken { get; set; }

        public bool Write()
        {
            if (Broken)
            {
                return false;
            }

            Exists = true;
            return true;
        }

        public bool Delete()
        {
            if (Broken)
            {
                return false;
            }

            Exists = false;
            return true;
        }
    }
}
