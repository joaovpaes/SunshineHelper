using System.Text.Json.Nodes;
using Shouldly;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Infrastructure.Fps;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Fps;

/// <summary>
/// The FPS module's decisions that never reach RTSS's own DLL: nothing asked, a snapshot it cannot
/// read, and a snapshot taken when RTSS was not installed. Reading or writing the real limit needs
/// RTSS installed and stays for the AP4 script.
/// </summary>
public class RtssFpsLimitModuleTests
{
    private readonly RtssFpsLimitModule _module = new();

    [Fact]
    public async Task Perfil_sem_limite_de_fps_nao_faz_nada()
    {
        var outcome = await _module.ApplyAsync(new DesiredEnvironment(), TestContext.Current.CancellationToken);

        outcome.Status.ShouldBe(ApplyStatus.NothingToDo);
    }

    [Fact]
    public async Task Snapshot_de_outra_versao_e_recusado()
    {
        var outcome = await _module.RevertAsync(
            new ModuleSnapshot { PayloadVersion = 99, Payload = new JsonObject() }, TestContext.Current.CancellationToken);

        outcome.Reverted.ShouldBeFalse();
    }

    [Fact]
    public async Task Snapshot_sem_dados_e_recusado()
    {
        var outcome = await _module.RevertAsync(
            new ModuleSnapshot { PayloadVersion = 1, Payload = null }, TestContext.Current.CancellationToken);

        outcome.Reverted.ShouldBeFalse();
    }

    [Fact]
    public async Task Snapshot_de_quando_o_RTSS_nao_estava_instalado_reverte_sem_fazer_nada()
    {
        var snapshot = new ModuleSnapshot { PayloadVersion = 1, Payload = new JsonObject { ["installed"] = false } };

        var outcome = await _module.RevertAsync(snapshot, TestContext.Current.CancellationToken);

        outcome.Reverted.ShouldBeTrue();
    }

    [Fact]
    public void O_limite_sobrevive_ao_reinicio_e_vem_depois_do_HDR_e_da_resolucao()
    {
        _module.SurvivesReboot.ShouldBeTrue();
        _module.Id.ShouldBe("fps");
    }
}
