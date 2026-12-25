using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>E25b (addendum E25 of docs/adr/0034-transicoes-sem-windows.md): a black window of the app stays behind
/// everything during the session and goes away at the end.</summary>
public class SessionBackdropModuleTests
{
    private readonly FakeBackdrop _backdrop = new();
    private readonly FakeFlags _flags = new();

    [Fact]
    public async Task Interruptor_desligado_nao_mostra_o_fundo()
    {
        _flags.On = false;
        var module = NewModule();

        var snapshot = await module.CaptureAsync(Token);
        var applied = await module.ApplyAsync(Playnite, Token);

        applied.Status.ShouldBe(ApplyStatus.NothingToDo);
        _backdrop.Shown.ShouldBeFalse();
        (await module.RevertAsync(snapshot, Token)).Reverted.ShouldBeTrue();
        _backdrop.Shows.ShouldBe(0);
    }

    [Fact]
    public async Task Inicio_da_sessao_mostra_o_fundo_e_o_fim_tira()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        _backdrop.Shown.ShouldBeFalse(); // Capture only reads.

        var applied = await module.ApplyAsync(Playnite, Token);
        applied.Status.ShouldBe(ApplyStatus.Changed);
        _backdrop.Shown.ShouldBeTrue();

        var reverted = await module.RevertAsync(snapshot, Token);
        reverted.Reverted.ShouldBeTrue();
        _backdrop.Shown.ShouldBeFalse();
    }

    [Fact]
    public async Task Interruptor_desligado_no_meio_da_sessao_ainda_tira_o_fundo_no_fim()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);

        _flags.On = false;
        await module.RevertAsync(snapshot, Token);

        _backdrop.Shown.ShouldBeFalse();
    }

    [Fact]
    public async Task Restaurar_depois_de_uma_queda_nao_falha_sem_fundo_na_tela()
    {
        // The window goes away with the app: after a crash there is nothing to take down.
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);

        (await module.RevertAsync(snapshot, Token)).Reverted.ShouldBeTrue();
        _backdrop.Shown.ShouldBeFalse();
    }

    [Fact]
    public void Nao_sobrevive_ao_reinicio_e_vem_depois_da_barra()
    {
        var module = NewModule();

        module.SurvivesReboot.ShouldBeFalse();
        module.Order.ShouldBeGreaterThan(8); // After the taskbar (E25a).
        module.Id.ShouldBe("session-backdrop");
    }

    [Fact]
    public async Task Snapshot_de_versao_desconhecida_ainda_tira_o_fundo()
    {
        var module = NewModule();
        await module.ApplyAsync(Playnite, Token);

        var reverted = await module.RevertAsync(new ModuleSnapshot { PayloadVersion = 99 }, Token);

        reverted.Reverted.ShouldBeTrue(); // Nothing in the snapshot is needed to take a window down.
        _backdrop.Shown.ShouldBeFalse();
    }

    [Fact]
    public async Task No_app_Desktop_nao_ha_tela_preta()
    {
        var module = NewModule();

        var snapshot = await module.CaptureAsync(Token);
        var applied = await module.ApplyAsync(new DesiredEnvironment(), Token);

        applied.Status.ShouldBe(ApplyStatus.NothingToDo);
        _backdrop.Shows.ShouldBe(0);
        (await module.RevertAsync(snapshot, Token)).Reverted.ShouldBeTrue();
    }

    private static DesiredEnvironment Playnite => new() { GatedApp = true };

    private SessionBackdropModule NewModule() => new(_backdrop, _flags, NullDiagnosticLog.Instance);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed class FakeFlags : IFeatureFlags
    {
        public bool On { get; set; } = true;

        public bool IsEnabled(string key) => On && key == FeatureCatalog.SessionBackdropKey;
    }

    // CE5 (ADR 0070): the desktop mode takes the window down, and only puts back what this session had put up.
    [Fact]
    public async Task No_modo_desktop_o_fundo_sai_e_volta_no_fim_do_modo()
    {
        var module = NewModule();
        await module.CaptureAsync(Token);
        await module.ApplyAsync(Playnite, Token);

        await module.UncoverAsync(Token);
        _backdrop.Shown.ShouldBeFalse();
        (await module.ApplyAsync(Playnite, Token)).Status.ShouldBe(ApplyStatus.Changed);
        _backdrop.Shown.ShouldBeFalse("a change of resolution in the middle does not bring it back");

        await module.CoverAsync(Token);
        _backdrop.Shown.ShouldBeTrue();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Sem_fundo_ou_com_a_transmissao_acabada_o_fim_do_modo_desktop_nao_o_mostra(bool ended)
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        if (ended)
        {
            await module.ApplyAsync(Playnite, Token);
        }

        await module.UncoverAsync(Token);
        if (ended)
        {
            await module.RevertAsync(snapshot, Token);
        }

        await module.CoverAsync(Token);

        _backdrop.Shown.ShouldBeFalse();
    }

    private sealed class FakeBackdrop : ISessionBackdrop
    {
        public bool Shown { get; private set; }

        public int Shows { get; private set; }

        public Task ShowAsync(CancellationToken cancellationToken)
        {
            Shown = true;
            Shows++;
            return Task.CompletedTask;
        }

        public Task<bool> HideAsync(CancellationToken cancellationToken)
        {
            bool was = Shown;
            Shown = false;
            return Task.FromResult(was);
        }
    }
}
