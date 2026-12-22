using Shouldly;
using SunshineHelper.Application.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Session;

/// <summary>PV10 (I29): what did not work at the start of the stream comes back in plain words, like the warnings of a
/// mid-session change, so the overlay can tell the person.</summary>
public class SessionOrchestratorStartNoticeTests
{
    [Fact]
    public async Task Um_modulo_que_falha_no_comeco_vira_aviso_com_o_motivo()
    {
        var test = new OrchestratorTest();
        var why = new UserNotice(UserNotice.FpsNoRtss);
        test.Modules[1].ApplyFails = "RTSS not found";
        test.Modules[1].ApplyFailsNotice = why;

        var result = await test.Orchestrator.ApplyAsync(TestProfiles.FollowClient(), TestProfiles.Request(), TestContext.Current.CancellationToken);

        result.Status.ShouldBe(SessionApplyStatus.Applied);
        Keys(result).ShouldBe(["Notice.NotChanged:b", "Notice.Fps.NoRtss:"]);
    }

    [Fact]
    public async Task Sem_motivo_conhecido_o_aviso_diz_so_o_que_nao_mudou()
    {
        var test = new OrchestratorTest();
        test.Modules[0].ApplyFails = "no";

        var result = await test.Orchestrator.ApplyAsync(TestProfiles.FollowClient(), TestProfiles.Request(), TestContext.Current.CancellationToken);

        Keys(result).ShouldBe(["Notice.NotChanged:a"]);
    }

    [Fact]
    public async Task Desfeito_com_ressalva_pede_para_conferir()
    {
        var test = new OrchestratorTest();
        test.Modules[2].ApplyFails = "no";
        test.Modules[2].RevertWarns = "partly";

        var result = await test.Orchestrator.ApplyAsync(TestProfiles.FollowClient(), TestProfiles.Request(), TestContext.Current.CancellationToken);

        Keys(result).ShouldBe(["Notice.NotChanged:c", "Notice.PartlyRestored:c"]);
    }

    [Fact]
    public async Task Tudo_certo_nao_tem_aviso()
    {
        var test = new OrchestratorTest();

        var result = await test.Orchestrator.ApplyAsync(TestProfiles.FollowClient(), TestProfiles.Request(), TestContext.Current.CancellationToken);

        result.Notices.ShouldBeEmpty();
    }

    [Fact]
    public async Task Perfil_que_nao_entra_avisa_que_o_PC_ficou_como_estava()
    {
        var test = new OrchestratorTest();
        test.Modules[1].CaptureThrows = new InvalidOperationException("cannot read");

        var result = await test.Orchestrator.ApplyAsync(TestProfiles.FollowClient(), TestProfiles.Request(), TestContext.Current.CancellationToken);

        result.Status.ShouldBe(SessionApplyStatus.Failed);
        Keys(result).ShouldBe(["Notice.StartFailed:"]);
    }

    [Fact]
    public async Task Perfil_que_nao_entra_e_nao_volta_avisa_que_o_app_tenta_de_novo()
    {
        var test = new OrchestratorTest();
        test.Modules[0].ApplyFails = "no";
        test.Modules[0].RevertFails = "stuck";

        var result = await test.Orchestrator.ApplyAsync(TestProfiles.FollowClient(), TestProfiles.Request(), TestContext.Current.CancellationToken);

        result.Status.ShouldBe(SessionApplyStatus.Failed);
        result.EnvironmentRestored.ShouldBeFalse();
        Keys(result).ShouldBe(["Notice.StartFailedNotRestored:"]);
    }

    private static string[] Keys(SessionApplyResult result) =>
        [.. result.Notices.Select(notice => notice.Key + ":" + notice.ModuleId)];
}
