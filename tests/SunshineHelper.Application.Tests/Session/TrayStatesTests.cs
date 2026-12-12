using Shouldly;
using SunshineHelper.Application.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Session;

public class TrayStatesTests
{
    [Fact]
    public void Sem_sessao_e_sem_aviso_e_normal() =>
        TrayStates.From(new SessionStatus(SessionStatusKind.Idle), false).ShouldBe(TrayState.Normal);

    [Fact]
    public void Sessao_ativa_e_transmitindo() =>
        TrayStates.From(new SessionStatus(SessionStatusKind.Active), false).ShouldBe(TrayState.Streaming);

    [Fact]
    public void Aviso_na_tela_inicial_e_atencao_mesmo_sem_sessao() =>
        TrayStates.From(new SessionStatus(SessionStatusKind.Idle), true).ShouldBe(TrayState.Attention);

    [Fact]
    public void Modulo_nao_aplicado_na_sessao_e_atencao() =>
        TrayStates.From(new SessionStatus(SessionStatusKind.Active) { NotAppliedModules = ["fps"] }, false)
            .ShouldBe(TrayState.Attention);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Falha_ao_restaurar_e_erro_e_vence_o_aviso(bool warnings) =>
        TrayStates.From(new SessionStatus(SessionStatusKind.NeedsAttention), warnings).ShouldBe(TrayState.Error);
}
