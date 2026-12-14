using Shouldly;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Session;

/// <summary>Changing the environment in the middle of a session
/// (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md): the state captured before the
/// stream stays the only way back, whatever is changed along the way.</summary>
public class SessionOrchestratorChangeTests
{
    private const string Second = "applied-2";

    [Fact]
    public async Task Troca_aplica_o_novo_ambiente_sem_capturar_de_novo()
    {
        var test = await StartedAsync();
        SetApplyValue(test, Second);

        var result = await ChangeAsync(test);

        result.Status.ShouldBe(SessionChangeStatus.Changed);
        result.Problems.ShouldBeEmpty();
        test.Environment.ShouldBe("applied-2,applied-2,applied-2");
        test.StepsOf("capture").ShouldBe("a:capture,b:capture,c:capture");
        OnDisk(test).Active!.ProfileId.ShouldBe("outro");
        OnDisk(test).Active!.Adjusted.ShouldBeTrue();
    }

    [Fact]
    public async Task Fim_da_sessao_depois_de_duas_trocas_volta_ao_estado_de_antes()
    {
        var test = await StartedAsync();
        SetApplyValue(test, Second);
        await ChangeAsync(test);
        SetApplyValue(test, "applied-3");
        await ChangeAsync(test);

        var restore = await test.Orchestrator.RestoreAsync(TestContext.Current.CancellationToken);

        restore.Status.ShouldBe(RestoreStatus.Restored);
        test.Environment.ShouldBe("original,original,original");
        test.Store.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Deixar_como_esta_volta_o_modulo_ao_estado_de_antes_da_transmissao()
    {
        var test = await StartedAsync();
        SetApplyValue(test, Second);
        test.Modules[1].ApplyDoesNothing = true;

        var result = await ChangeAsync(test);

        result.Status.ShouldBe(SessionChangeStatus.Changed);
        result.Problems.ShouldBeEmpty();
        test.Environment.ShouldBe("applied-2,original,applied-2");
        StateOf(test, "b").ShouldBe(ModuleApplyState.Skipped);

        await test.Orchestrator.RestoreAsync(TestContext.Current.CancellationToken);

        // b went back during the change and is not reverted a second time at the end.
        test.StepsOf("revert").ShouldBe("b:revert,c:revert,a:revert");
        test.Environment.ShouldBe("original,original,original");
    }

    [Fact]
    public async Task Modulo_que_nunca_mudou_e_continua_sem_mudanca_nao_e_revertido()
    {
        var test = new OrchestratorTest();
        test.Modules[1].ApplyDoesNothing = true;
        await StartAsync(test);

        await ChangeAsync(test);

        test.StepsOf("revert").ShouldBeEmpty();
        StateOf(test, "b").ShouldBe(ModuleApplyState.Skipped);
    }

    [Fact]
    public async Task Modulo_sem_mudanca_no_comeco_pode_mudar_no_meio_e_volta_no_fim()
    {
        var test = new OrchestratorTest();
        test.Modules[1].ApplyDoesNothing = true;
        await StartAsync(test);
        test.Modules[1].ApplyDoesNothing = false;
        SetApplyValue(test, Second);

        await ChangeAsync(test);

        test.Environment.ShouldBe("applied-2,applied-2,applied-2");
        StateOf(test, "b").ShouldBe(ModuleApplyState.Applied);

        await test.Orchestrator.RestoreAsync(TestContext.Current.CancellationToken);

        test.Environment.ShouldBe("original,original,original");
    }

    [Fact]
    public async Task Falha_de_um_modulo_volta_so_ele_e_a_sessao_segue()
    {
        var test = await StartedAsync();
        SetApplyValue(test, Second);
        test.Modules[1].ApplyFails = "Sem permissão.";

        var result = await ChangeAsync(test);

        result.Status.ShouldBe(SessionChangeStatus.Changed);
        result.Problems.ShouldHaveSingleItem().ShouldContain("'b' não foi aplicado");
        test.Environment.ShouldBe("applied-2,original,applied-2");
        StateOf(test, "b").ShouldBe(ModuleApplyState.RolledBack);
        test.Store.Content.ShouldNotBeNull();
    }

    [Fact]
    public async Task Falha_de_um_modulo_avisa_o_que_nao_mudou_e_o_motivo_sem_o_detalhe_tecnico()
    {
        var test = await StartedAsync();
        SetApplyValue(test, Second);
        var why = new UserNotice(UserNotice.DisplayUnsupported, null, "2000", "1200");
        test.Modules[1].ApplyFails = "DISP_CHANGE_BADMODE";
        test.Modules[1].ApplyFailsNotice = why;

        var result = await ChangeAsync(test);

        result.Notices.ShouldBe([new UserNotice(UserNotice.NotChanged, "b"), why], ignoreOrder: false, comparer: NoticeComparer.Instance);
    }

    [Fact]
    public void Aviso_junta_o_nome_do_modulo_e_os_valores_no_idioma_escolhido()
    {
        var texts = new Dictionary<string, string>
        {
            [UserNotice.NotChanged] = "Não mudou {0}.",
            ["Notice.Module.display"] = "a resolução",
            [UserNotice.DisplayUnsupported] = "O driver não aceita {0} x {1}.",
        };

        string text = UserNotice.Join(
            [new UserNotice(UserNotice.NotChanged, "display"), new UserNotice(UserNotice.DisplayUnsupported, null, "2000", "1200")],
            key => texts[key]);

        text.ShouldBe("Não mudou a resolução. O driver não aceita 2000 x 1200.");
    }

    private sealed class NoticeComparer : IEqualityComparer<UserNotice>
    {
        public static NoticeComparer Instance { get; } = new();

        public bool Equals(UserNotice? x, UserNotice? y) =>
            x?.Key == y?.Key && x?.ModuleId == y?.ModuleId && x!.Args.SequenceEqual(y!.Args);

        public int GetHashCode(UserNotice obj) => obj.Key.GetHashCode(StringComparison.Ordinal);
    }

    [Fact]
    public async Task Modulo_que_lanca_excecao_conta_como_falha()
    {
        var test = await StartedAsync();
        test.Modules[2].ApplyThrows = new InvalidOperationException("quebrou");

        var result = await ChangeAsync(test);

        result.Problems.ShouldHaveSingleItem().ShouldContain("quebrou");
        StateOf(test, "c").ShouldBe(ModuleApplyState.RolledBack);
        test.Modules[2].Value.ShouldBe(FakeEnvironmentModule.Original);
    }

    [Fact]
    public async Task Falha_que_nao_se_desfaz_nao_derruba_a_sessao_e_volta_no_fim()
    {
        var test = await StartedAsync();
        SetApplyValue(test, Second);
        test.Modules[1].ApplyFails = "Driver recusou.";
        test.Modules[1].ApplyFailsHalfway = true;
        test.Modules[1].RevertFails = "Ainda recusando.";

        var result = await ChangeAsync(test);

        result.Status.ShouldBe(SessionChangeStatus.Changed);
        result.Problems.ShouldHaveSingleItem().ShouldContain("volta no fim da sessão");
        test.Environment.ShouldBe("applied-2,half-applied,applied-2");
        StateOf(test, "b").ShouldBe(ModuleApplyState.Failed);

        test.Modules[1].RevertFails = null;
        var restore = await test.Orchestrator.RestoreAsync(TestContext.Current.CancellationToken);

        restore.Status.ShouldBe(RestoreStatus.Restored);
        test.Environment.ShouldBe("original,original,original");
    }

    [Fact]
    public async Task Deixar_como_esta_que_nao_volta_fica_marcado_para_o_fim()
    {
        var test = await StartedAsync();
        test.Modules[0].ApplyDoesNothing = true;
        test.Modules[0].RevertFails = "Não deu.";

        var result = await ChangeAsync(test);

        result.Problems.ShouldHaveSingleItem().ShouldContain("não voltou ao valor de antes");
        StateOf(test, "a").ShouldBe(ModuleApplyState.Failed);
        test.Modules[0].Value.ShouldBe(FakeEnvironmentModule.Applied);
    }

    [Fact]
    public async Task Aviso_ao_voltar_um_modulo_aparece_nos_problemas()
    {
        var test = await StartedAsync();
        test.Modules[0].ApplyDoesNothing = true;
        test.Modules[0].RevertWarns = "Voltou devagar.";

        var result = await ChangeAsync(test);

        result.Problems.ShouldHaveSingleItem().ShouldContain("Voltou devagar.");
        StateOf(test, "a").ShouldBe(ModuleApplyState.Skipped);
    }

    [Fact]
    public async Task Aviso_ao_desfazer_uma_falha_aparece_nos_problemas()
    {
        var test = await StartedAsync();
        test.Modules[0].ApplyFails = "Sem permissão.";
        test.Modules[0].RevertWarns = "Voltou devagar.";

        var result = await ChangeAsync(test);

        result.Problems.Count.ShouldBe(2);
        result.Problems[1].ShouldContain("Voltou devagar.");
    }

    [Fact]
    public async Task Sem_sessao_a_troca_e_recusada_sem_mexer_em_nada()
    {
        var test = new OrchestratorTest();

        var result = await ChangeAsync(test);

        result.Status.ShouldBe(SessionChangeStatus.Refused);
        result.ErrorMessage.ShouldNotBeNull();
        test.StepsOf("apply").ShouldBeEmpty();
    }

    [Fact]
    public async Task Outra_sessao_no_disco_recusa_a_troca()
    {
        var test = await StartedAsync();
        SetApplyValue(test, Second);

        var result = await ChangeAsync(test, expectedSessionId: "outra-sessao");

        result.Status.ShouldBe(SessionChangeStatus.Refused);
        test.Environment.ShouldBe("applied,applied,applied");
    }

    [Fact]
    public async Task A_mesma_sessao_no_disco_aceita_a_troca()
    {
        var test = await StartedAsync();
        SetApplyValue(test, Second);

        var result = await ChangeAsync(test, expectedSessionId: OnDisk(test).SessionId);

        result.Status.ShouldBe(SessionChangeStatus.Changed);
        test.Environment.ShouldBe("applied-2,applied-2,applied-2");
    }

    [Theory]
    [InlineData(SessionState.Applying)]
    [InlineData(SessionState.Reverting)]
    [InlineData(SessionState.RevertFailed)]
    public async Task Sessao_que_nao_esta_aplicada_recusa_a_troca(SessionState state)
    {
        var test = await StartedAsync();
        test.Store.Content = SessionSnapshotSerializer.Serialize(OnDisk(test).WithState(state));

        var result = await ChangeAsync(test);

        result.Status.ShouldBe(SessionChangeStatus.Refused);
        test.StepsOf("apply").ShouldBe("a:apply,b:apply,c:apply");
    }

    [Fact]
    public async Task Snapshot_ilegivel_recusa_a_troca()
    {
        var test = await StartedAsync();
        test.Store.Content = "{ não é json";

        var result = await ChangeAsync(test);

        result.Status.ShouldBe(SessionChangeStatus.Refused);
    }

    [Fact]
    public async Task Snapshot_que_nao_grava_recusa_a_troca_sem_mexer_em_nada()
    {
        var test = await StartedAsync();
        SetApplyValue(test, Second);
        test.Store.FailWriteAfter = test.Store.WriteCount;

        var result = await ChangeAsync(test);

        result.Status.ShouldBe(SessionChangeStatus.Refused);
        test.Environment.ShouldBe("applied,applied,applied");
        test.StepsOf("apply").ShouldBe("a:apply,b:apply,c:apply");
    }

    [Fact]
    public async Task Snapshot_que_para_de_gravar_no_meio_para_a_troca_ali()
    {
        var test = await StartedAsync();
        SetApplyValue(test, Second);

        // a: marked and settled; b: the mark fails, and every write after it.
        test.Store.FailWriteAfter = test.Store.WriteCount + 2;

        var result = await ChangeAsync(test);

        result.Status.ShouldBe(SessionChangeStatus.Changed);
        result.Problems.Count.ShouldBe(2);
        result.Problems[0].ShouldContain("parou antes de 'b'");
        test.Environment.ShouldBe("applied-2,applied,applied");
        OnDisk(test).Active!.ProfileId.ShouldBe("tv-4k");
    }

    [Fact]
    public async Task Queda_no_meio_da_troca_volta_ao_estado_de_antes_da_transmissao()
    {
        var test = await StartedAsync();
        SetApplyValue(test, Second);
        test.Modules[1].ApplyHangs = true;

        // The app "dies" inside b: the call never comes back.
        _ = ChangeAsync(test);

        StateOf(test, "a").ShouldBe(ModuleApplyState.Applied);
        StateOf(test, "b").ShouldBe(ModuleApplyState.Applying);

        var nextStart = new SessionOrchestrator(test.Modules, test.Store, test.Boot, TimeProvider.System);
        var restore = await nextStart.RestoreAsync(TestContext.Current.CancellationToken);

        restore.Status.ShouldBe(RestoreStatus.Restored);
        test.Environment.ShouldBe("original,original,original");
    }

    [Fact]
    public async Task Modulo_deixado_de_fora_nao_roda_na_troca()
    {
        var test = await StartedAsync();
        SetApplyValue(test, Second);

        await test.Orchestrator.ChangeAsync(
            Active(),
            new HashSet<string>(StringComparer.Ordinal) { "c" },
            cancellationToken: TestContext.Current.CancellationToken);

        test.Environment.ShouldBe("applied-2,applied-2,applied");
        test.StepsOf("apply").ShouldBe("a:apply,b:apply,c:apply,a:apply,b:apply");
    }

    [Fact]
    public async Task Troca_interrompida_pelo_fechamento_do_app_para_no_modulo_seguinte()
    {
        var test = await StartedAsync();
        SetApplyValue(test, Second);
        using var closing = new CancellationTokenSource();
        test.Modules[0].WhileApplying = closing.Cancel;

        var result = await test.Orchestrator.ChangeAsync(Active(), Leave(), cancellationToken: closing.Token);

        result.Problems.ShouldHaveSingleItem().ShouldContain("interrompida");
        test.Environment.ShouldBe("applied-2,applied,applied");
        OnDisk(test).Active!.ProfileId.ShouldBe("tv-4k");
    }

    [Fact]
    public async Task Snapshot_sem_os_campos_novos_ainda_aceita_a_troca()
    {
        var test = await StartedAsync();
        test.Store.Content = SessionSnapshotSerializer.Serialize(OnDisk(test) with { Client = null, Active = null });
        SetApplyValue(test, Second);

        var result = await ChangeAsync(test);

        result.Status.ShouldBe(SessionChangeStatus.Changed);
        OnDisk(test).Active!.ProfileId.ShouldBe("outro");
    }

    [Fact]
    public async Task Comeco_da_sessao_grava_o_pedido_do_aparelho_e_o_ambiente_em_uso()
    {
        var test = await StartedAsync();

        var snapshot = OnDisk(test);

        snapshot.Client!.Width.ShouldBe(3840);
        snapshot.Client.Fps.ShouldBe(60);
        snapshot.Active!.ProfileId.ShouldBe("tv-4k");
        snapshot.Active.Adjusted.ShouldBeFalse();
        snapshot.Active.Environment.Resolution.ShouldBe(new Resolution(3840, 2160));
    }

    private static async Task<OrchestratorTest> StartedAsync()
    {
        var test = new OrchestratorTest();
        await StartAsync(test);
        return test;
    }

    private static Task<SessionApplyResult> StartAsync(OrchestratorTest test) =>
        test.Orchestrator.ApplyAsync(TestProfiles.FollowClient(), TestProfiles.Request(), TestContext.Current.CancellationToken);

    private static Task<SessionChangeResult> ChangeAsync(OrchestratorTest test, string? expectedSessionId = null) =>
        test.Orchestrator.ChangeAsync(Active(), Leave(), expectedSessionId, TestContext.Current.CancellationToken);

    private static ActiveEnvironment Active() => new()
    {
        ProfileId = "outro",
        Adjusted = true,
        Environment = new DesiredEnvironment { FpsLimit = 30 },
    };

    private static HashSet<string> Leave() => new(StringComparer.Ordinal);

    private static void SetApplyValue(OrchestratorTest test, string value)
    {
        foreach (var module in test.Modules)
        {
            module.ApplyValue = value;
        }
    }

    private static SessionSnapshot OnDisk(OrchestratorTest test) =>
        SessionSnapshotSerializer.Deserialize(test.Store.Content!);

    private static ModuleApplyState StateOf(OrchestratorTest test, string moduleId) =>
        OnDisk(test).Modules.First(entry => entry.ModuleId == moduleId).ApplyState;
}
