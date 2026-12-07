using System.Text.Json.Nodes;
using Shouldly;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.Display;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Display;

/// <summary>
/// The resolution module and the mode list against the machine's real display. Only paths that
/// change nothing: capture, "apply nothing", and reverting to the mode already in use. Runners
/// without a display skip the ones that need a mode to read.
/// </summary>
public class ScreenModulesTests
{
    private static async Task<ModuleSnapshot?> TryCaptureAsync()
    {
        try
        {
            var snapshot = await new PrimaryDisplayModule().CaptureAsync(TestContext.Current.CancellationToken);
            return snapshot.Payload?["width"]?.GetValue<int>() > 0 ? snapshot : null;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    [Fact]
    public async Task Capturar_guarda_largura_altura_e_taxa_do_modo_atual()
    {
        var snapshot = await TryCaptureAsync();
        Assert.SkipUnless(snapshot is not null, "Sem tela para ler o modo atual.");

        snapshot!.PayloadVersion.ShouldBe(1);
        snapshot.Payload!["height"]!.GetValue<int>().ShouldBeGreaterThan(0);
        snapshot.Payload["refreshRateHz"]!.GetValue<int>().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Reverter_para_o_modo_que_ja_esta_em_uso_nao_muda_nada_e_da_certo()
    {
        var snapshot = await TryCaptureAsync();
        Assert.SkipUnless(snapshot is not null, "Sem tela para ler o modo atual.");

        var outcome = await new PrimaryDisplayModule().RevertAsync(snapshot!, TestContext.Current.CancellationToken);

        outcome.Reverted.ShouldBeTrue();
    }

    [Fact]
    public async Task Perfil_sem_resolucao_nao_faz_nada()
    {
        var outcome = await new PrimaryDisplayModule().ApplyAsync(new DesiredEnvironment(), TestContext.Current.CancellationToken);

        outcome.Status.ShouldBe(ApplyStatus.NothingToDo);
    }

    [Fact]
    public async Task Snapshot_de_outra_versao_ou_sem_dados_e_recusado()
    {
        var module = new PrimaryDisplayModule();

        var wrongVersion = await module.RevertAsync(
            new ModuleSnapshot { PayloadVersion = 99, Payload = new JsonObject() }, TestContext.Current.CancellationToken);
        var noData = await module.RevertAsync(
            new ModuleSnapshot { PayloadVersion = 1, Payload = null }, TestContext.Current.CancellationToken);

        wrongVersion.Reverted.ShouldBeFalse();
        noData.Reverted.ShouldBeFalse();
    }

    [Fact]
    public void A_lista_de_resolucoes_nao_repete_nem_traz_modo_minusculo()
    {
        var list = WindowsScreenResolutions.List();
        Assert.SkipUnless(list.Count > 0, "Sem tela para listar modos.");

        list.Distinct().Count().ShouldBe(list.Count);
        list.ShouldAllBe(r => r.Width >= 800 && r.Height >= 600);
    }
}
