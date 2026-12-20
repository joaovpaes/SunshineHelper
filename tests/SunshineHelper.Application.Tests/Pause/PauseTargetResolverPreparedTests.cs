using Shouldly;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using Xunit;

namespace SunshineHelper.Application.Tests.Pause;

/// <summary>PV2, PR 2 (D-OVERLAY-PRIMEIRA-ABERTURA): the game is found while the overlay combo is held, and the
/// opening only checks that it is still the same program.</summary>
public sealed partial class PauseTargetResolverTests
{
    private const int Found = 555;

    /// <summary>Playnite's record with a process id that no longer runs: the game is found by its folder (the slow
    /// search, ~45 to 57 ms on the test PC).</summary>
    private void GameInFolder(FoundProcess? sameIdNow = null)
    {
        _source.Text = Record();
        FoundProcess game = Game(Found);
        _search.InFolder.Add(game);
        _search.ById[Found] = sameIdNow ?? game;
    }

    [Fact]
    public void Jogo_achado_ao_segurar_o_combo_e_conferido_dispensa_nova_busca()
    {
        GameInFolder();
        _resolver.Prepare(_settings);
        _time.Now += TimeSpan.FromMilliseconds(1500);

        PauseTargetResult? result = _resolver.Resolve(_settings, usePrepared: true);

        result!.Game!.Process.Id.ShouldBe(Found);
        result.Source.ShouldBe(PauseTargetSources.Tree);
        result.Prepared.ShouldBeTrue();
        _search.FolderSearches.ShouldBe(1);
    }

    [Fact]
    public void Jogo_que_fechou_depois_de_achado_busca_de_novo()
    {
        GameInFolder();
        _resolver.Prepare(_settings);
        _search.ById.Remove(Found);
        _search.InFolder.Clear();

        _resolver.Resolve(_settings, usePrepared: true).ShouldBeNull();
        _search.FolderSearches.ShouldBe(2);
    }

    [Fact]
    public void Outro_programa_com_o_mesmo_numero_busca_de_novo()
    {
        GameInFolder();
        _resolver.Prepare(_settings);
        _search.ById[Found] = new FoundProcess(new ProcessIdentity(Found, "Alpha", _startedAt.AddMinutes(5)), 1, Elevated: false);

        PauseTargetResult? result = _resolver.Resolve(_settings, usePrepared: true);

        result!.Prepared.ShouldBeFalse();
        _search.FolderSearches.ShouldBe(2);
    }

    [Fact]
    public void Jogo_sem_janela_agora_busca_de_novo()
    {
        GameInFolder();
        _resolver.Prepare(_settings);
        _search.ById[Found] = Game(Found) with { Window = 0 };

        _resolver.Resolve(_settings, usePrepared: true)!.Prepared.ShouldBeFalse();
        _search.FolderSearches.ShouldBe(2);
    }

    [Fact]
    public void Achado_ha_mais_de_5_segundos_busca_de_novo()
    {
        GameInFolder();
        _resolver.Prepare(_settings);
        _time.Now += TimeSpan.FromMilliseconds(5001);

        _resolver.Resolve(_settings, usePrepared: true)!.Prepared.ShouldBeFalse();
        _search.FolderSearches.ShouldBe(2);
    }

    [Fact]
    public void Registro_do_playnite_mudou_busca_de_novo()
    {
        GameInFolder();
        _resolver.Prepare(_settings);
        _source.Text = Record(processId: 9999);

        _resolver.Resolve(_settings, usePrepared: true)!.Prepared.ShouldBeFalse();
        _search.FolderSearches.ShouldBe(2);
    }

    [Fact]
    public void O_achado_vale_uma_abertura_so()
    {
        GameInFolder();
        _resolver.Prepare(_settings);
        _resolver.Resolve(_settings, usePrepared: true);

        _resolver.Resolve(_settings, usePrepared: true)!.Prepared.ShouldBeFalse();
        _search.FolderSearches.ShouldBe(2);
    }

    [Fact]
    public void Quem_nao_e_a_abertura_nao_gasta_o_achado()
    {
        // The curtain and "Close game" ask too; only the opening of the overlay may use it.
        GameInFolder();
        _resolver.Prepare(_settings);

        _resolver.Resolve(_settings)!.Prepared.ShouldBeFalse();
        _resolver.Resolve(_settings, usePrepared: true)!.Prepared.ShouldBeTrue();
    }

    [Fact]
    public void Soltar_o_combo_antes_da_hora_descarta_o_achado()
    {
        GameInFolder();
        _resolver.Prepare(_settings);
        _resolver.Forget();

        _resolver.Resolve(_settings, usePrepared: true)!.Prepared.ShouldBeFalse();
    }

    [Fact]
    public void Jogo_recusado_nao_fica_guardado()
    {
        // A refusal (ambiguous, protected) is decided again when the overlay opens.
        _source.Text = Record();
        _search.InFolder.Add(Game(Found));
        _search.InFolder.Add(Game(777, "Beta"));
        _resolver.Prepare(_settings);

        _resolver.Resolve(_settings, usePrepared: true)!.Refused!.Result.ShouldBe(PauseResult.AmbiguousTarget);
        _search.FolderSearches.ShouldBe(2);
    }
}
