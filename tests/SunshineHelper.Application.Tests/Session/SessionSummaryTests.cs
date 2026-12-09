using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Session;

public class SessionSummaryTests
{
    private static CapturedModule Module(string id, ModuleApplyState state) => new()
    {
        ModuleId = id,
        Order = 1,
        SurvivesReboot = false,
        ApplyState = state,
        Snapshot = new ModuleSnapshot { PayloadVersion = 1 },
    };

    private static SessionSnapshot Snapshot(string? device, string? profile, SessionState state, params CapturedModule[] modules) =>
        SessionSnapshot.Create(
            "id1",
            BootIdentity.Unknown,
            new DateTimeOffset(2026, 12, 9, 20, 0, 0, TimeSpan.Zero),
            modules,
            profile,
            device,
            TestProfiles.Request(),
            null) with
        {
            State = state,
        };

    [Fact]
    public void Format_traz_aparelho_perfil_duracao_modulos_e_resultado()
    {
        var snapshot = Snapshot("Sala", "tv-4k", SessionState.Applied, Module("a", ModuleApplyState.Applied), Module("b", ModuleApplyState.Skipped));
        var end = new DateTimeOffset(2026, 12, 9, 20, 5, 12, TimeSpan.Zero);

        string line = SessionSummary.Format(snapshot, end, RestoreStatus.Restored, rebootDetected: false);

        line.ShouldBe("session summary: device=Sala;profile=tv-4k;duration_s=312;applied=ok;modules_applied=1;modules_failed=0;reverted=ok;reboot=no;");
    }

    [Fact]
    public void Format_marca_aplicacao_parcial_e_reversao_incompleta()
    {
        var snapshot = Snapshot("Sala", "tv-4k", SessionState.Applied, Module("a", ModuleApplyState.Applied), Module("b", ModuleApplyState.RolledBack));
        var end = new DateTimeOffset(2026, 12, 9, 20, 0, 1, TimeSpan.Zero);

        string line = SessionSummary.Format(snapshot, end, RestoreStatus.Incomplete, rebootDetected: true);

        line.ShouldContain("applied=partial;modules_applied=1;modules_failed=1;reverted=incomplete;reboot=yes;");
    }

    [Fact]
    public void Format_sem_modulo_aplicado_diz_que_nao_aplicou_e_falha_na_reversao()
    {
        var snapshot = Snapshot(null, null, SessionState.Applying, Module("a", ModuleApplyState.Applying));
        var end = new DateTimeOffset(2026, 12, 9, 19, 0, 0, TimeSpan.Zero);

        string line = SessionSummary.Format(snapshot, end, RestoreStatus.Failed, rebootDetected: false);

        line.ShouldContain("device=-;profile=-;duration_s=0;applied=no;modules_applied=0;modules_failed=0;reverted=failed;");
    }

    [Fact]
    public void Format_tira_separadores_e_quebras_de_linha_dos_nomes()
    {
        var snapshot = Snapshot("Sa;la=1\r\nx", "p;1", SessionState.Applied, Module("a", ModuleApplyState.Applied));

        string line = SessionSummary.Format(snapshot, snapshot.CapturedAt, RestoreStatus.Restored, rebootDetected: false);

        line.ShouldContain("device=Sa_la_1__x;profile=p_1;");
        line.ShouldNotContain("\n");
    }

    [Fact]
    public async Task RestoreAsync_grava_a_linha_de_resumo_com_o_codigo_do_evento()
    {
        var test = new OrchestratorTest();
        var log = new ListDiagnosticLog();
        var orchestrator = new SessionOrchestrator(test.Modules, test.Store, test.Boot, TimeProvider.System, log);
        await orchestrator.ApplyAsync(TestProfiles.FollowClient(), TestProfiles.Request(), TestContext.Current.CancellationToken);

        await orchestrator.RestoreAsync(TestContext.Current.CancellationToken);

        log.Events.ShouldContain(DiagnosticEvents.SessionSummary);
        log.Contains(DiagnosticLevel.Info, "session summary: device=Sala;profile=tv-4k;").ShouldBeTrue();
        log.Contains(DiagnosticLevel.Info, "reverted=ok;").ShouldBeTrue();
    }

    [Fact]
    public async Task RestoreAsync_sem_snapshot_nao_grava_resumo()
    {
        var test = new OrchestratorTest();
        var log = new ListDiagnosticLog();
        var orchestrator = new SessionOrchestrator(test.Modules, test.Store, test.Boot, TimeProvider.System, log);

        await orchestrator.RestoreAsync(TestContext.Current.CancellationToken);

        log.Events.ShouldNotContain(DiagnosticEvents.SessionSummary);
    }
}
