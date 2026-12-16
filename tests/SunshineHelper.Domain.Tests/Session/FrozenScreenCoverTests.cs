using Shouldly;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Domain.Tests.Session;

/// <summary>D-OVERLAY-RESOLUCAO-CONGELADO: a frozen game cannot redraw after the resolution changes,
/// so the overlay covers what is behind it until it closes (João, 2026-12-16, option B).</summary>
public sealed class FrozenScreenCoverTests
{
    private static readonly DesiredEnvironment _qhd = new() { Resolution = new Resolution(2560, 1440), Hdr = false, FpsLimit = 120 };

    [Fact]
    public void Resolucao_nova_com_o_jogo_congelado_cobre()
    {
        FrozenScreenCover.Needed(gameFrozen: true, _qhd, _qhd with { Resolution = new Resolution(3840, 2160) }).ShouldBeTrue();
    }

    [Fact]
    public void Trocar_so_hdr_ou_fps_nao_cobre()
    {
        FrozenScreenCover.Needed(gameFrozen: true, _qhd, _qhd with { Hdr = true, FpsLimit = 60 }).ShouldBeFalse();
    }

    [Fact]
    public void Resolucao_deixada_como_esta_nao_conta_como_troca()
    {
        FrozenScreenCover.Needed(gameFrozen: true, _qhd, _qhd with { Resolution = null }).ShouldBeFalse();
    }

    [Fact]
    public void Jogo_que_roda_se_redesenha_sozinho_e_nao_cobre()
    {
        FrozenScreenCover.Needed(gameFrozen: false, _qhd, _qhd with { Resolution = new Resolution(3840, 2160) }).ShouldBeFalse();
    }

    [Fact]
    public void Sem_resolucao_anterior_cobre_se_a_troca_pede_uma()
    {
        FrozenScreenCover.Needed(gameFrozen: true, before: null, _qhd).ShouldBeTrue();
    }
}
