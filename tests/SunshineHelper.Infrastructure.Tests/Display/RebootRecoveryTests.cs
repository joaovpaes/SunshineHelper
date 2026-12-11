using Shouldly;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Infrastructure.Display;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Display;

/// <summary>What the real display modules ask of recovery after the PC restarted in the
/// middle of a session (docs/historico/r1a-estudo-queda-de-energia.md): Windows keeps the HDR
/// switch across a reboot, but not the temporary resolution.</summary>
public class RebootRecoveryTests
{
    private static readonly DateTimeOffset _capturedAt = new(2026, 12, 1, 21, 49, 0, TimeSpan.Zero);

    [Fact]
    public void Apos_reinicio_o_hdr_e_desfeito_e_a_resolucao_nao()
    {
        var snapshot = Snapshot(Captured(new HdrModule()), Captured(new PrimaryDisplayModule()));
        var rebooted = new BootIdentity { Id = "boot-2", UptimeMs = 60_000 };

        var plan = RecoveryDecider.Decide(snapshot, rebooted, _capturedAt.AddHours(9));

        plan.RebootDetected.ShouldBeTrue();
        plan.ModulesToRevert.Select(module => module.ModuleId).ShouldBe([new HdrModule().Id]);
        plan.ModulesLeftAlone.Select(module => module.ModuleId).ShouldBe([new PrimaryDisplayModule().Id]);
    }

    private static CapturedModule Captured(IEnvironmentModule module) => new()
    {
        ModuleId = module.Id,
        Order = module.Order,
        SurvivesReboot = module.SurvivesReboot,
        ApplyState = ModuleApplyState.Applied,
        Snapshot = new ModuleSnapshot { PayloadVersion = 1 },
    };

    private static SessionSnapshot Snapshot(params CapturedModule[] modules) => new()
    {
        SchemaVersion = SnapshotSchema.CurrentVersion,
        SessionId = "sessao-1",
        Boot = new BootIdentity { Id = "boot-1", UptimeMs = 3_600_000 },
        CapturedAt = _capturedAt,
        State = SessionState.Applied,
        ProfileId = "tv-4k",
        ClientName = "Sala",
        Modules = modules,
    };
}
