using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Playnite;

/// <summary>D-OVERLAY-PLAYNITE-ENTRADA: after a change of the screen, Playnite takes the controller behind the open
/// overlay; told it is not active, it ignores it again (proved on AP4, 2026-12-13).</summary>
public class PlayniteOverlayQuietTests
{
    private const nint PlayniteWindow = 0x42;

    private readonly FakeFinder _finder = new();
    private readonly FakeActivation _activation = new();
    private readonly FakeFlags _flags = new();
    private readonly ListDiagnosticLog _log = new();
    private string? _front = "Playnite.FullscreenApp";

    [Fact]
    public void Com_o_overlay_aberto_o_Playnite_e_avisado_de_que_nao_esta_ativo()
    {
        var quiet = NewQuiet();

        quiet.Begin();
        quiet.Quiet("overlay opened");

        _activation.Calls.ShouldBe(["off:" + PlayniteWindow]);
        _finder.AskedFor.ShouldBe(["Playnite.FullscreenApp"]);
    }

    [Fact]
    public void Cada_troca_de_tela_avisa_de_novo()
    {
        var quiet = NewQuiet();
        quiet.Begin();

        quiet.Quiet("overlay opened");
        quiet.Quiet("after the change");
        quiet.Quiet("1 s after the change");

        _activation.Calls.Count.ShouldBe(3);
    }

    [Fact]
    public void Repetir_usa_a_janela_ja_achada_sem_procurar_de_novo()
    {
        var quiet = NewQuiet();
        quiet.Begin();
        quiet.Quiet("overlay opened");

        quiet.Keep();
        quiet.Keep();

        _finder.AskedFor.Count.ShouldBe(1);
        _activation.Calls.ShouldBe(["off:" + PlayniteWindow, "off:" + PlayniteWindow, "off:" + PlayniteWindow]);
        _log.Entries.Count.ShouldBe(1);
    }

    [Fact]
    public void Repetir_antes_de_achar_ou_depois_de_fechar_nao_envia()
    {
        var quiet = NewQuiet();
        quiet.Begin();
        quiet.Keep();
        quiet.Quiet("overlay opened");
        quiet.Release();
        _activation.Calls.Clear();

        quiet.Keep();

        _activation.Calls.ShouldBeEmpty();
    }

    [Fact]
    public void Ao_fechar_sobre_o_Playnite_ele_volta_a_ser_ativo()
    {
        var quiet = NewQuiet();
        quiet.Begin();
        quiet.Quiet("overlay opened");

        quiet.Release();

        _activation.Calls.ShouldBe(["off:" + PlayniteWindow, "on:" + PlayniteWindow]);
    }

    [Fact]
    public void Ao_fechar_sobre_um_jogo_o_Playnite_continua_inativo()
    {
        var quiet = NewQuiet();
        quiet.Begin();
        quiet.Quiet("overlay opened");
        _front = "SomeGame";

        quiet.Release();

        _activation.Calls.ShouldBe(["off:" + PlayniteWindow]);
    }

    [Fact]
    public void Fechar_o_jogo_pelo_overlay_devolve_o_Playnite_a_ativo_quando_ele_volta_a_frente()
    {
        // D-PLAYNITE-PRESO-EM-EXECUCAO: the overlay closes first (a window of this app in front), then the game is
        // closed and Playnite is brought to the front; it must not stay "not active" (stuck on "running").
        var quiet = NewQuiet();
        quiet.Begin();
        quiet.Quiet("overlay opened");
        _front = "SunshineHelper";
        quiet.Release();

        quiet.LauncherReturned();

        _activation.Calls.ShouldBe(["off:" + PlayniteWindow, "on:" + PlayniteWindow]);
    }

    [Fact]
    public void Devolver_o_launcher_so_ativa_uma_vez_e_so_quando_ficou_inativo()
    {
        var quiet = NewQuiet();
        quiet.Begin();
        quiet.Quiet("overlay opened");
        _front = "SunshineHelper";
        quiet.Release();

        quiet.LauncherReturned();
        quiet.LauncherReturned();

        _activation.Calls.Count(c => c.StartsWith("on:", StringComparison.Ordinal)).ShouldBe(1);
    }

    [Fact]
    public void Devolver_o_launcher_sem_ter_silenciado_nao_envia_nada()
    {
        var quiet = NewQuiet();
        quiet.Begin();
        quiet.Release();

        quiet.LauncherReturned();

        _activation.Calls.ShouldBeEmpty();
    }

    [Fact]
    public void Aviso_atrasado_depois_de_fechar_nao_desativa_o_Playnite()
    {
        var quiet = NewQuiet();
        quiet.Begin();
        quiet.Release();

        quiet.Quiet("3 s after the change");

        _activation.Calls.ShouldBeEmpty();
    }

    [Fact]
    public void Fechar_duas_vezes_ativa_uma_vez()
    {
        var quiet = NewQuiet();
        quiet.Begin();
        quiet.Quiet("overlay opened");

        quiet.Release();
        quiet.Release();

        _activation.Calls.Count(c => c.StartsWith("on:", StringComparison.Ordinal)).ShouldBe(1);
    }

    [Fact]
    public void Sem_Playnite_aberto_nada_e_enviado_nem_ao_fechar()
    {
        _finder.Window = 0;
        var quiet = NewQuiet();
        quiet.Begin();

        quiet.Quiet("overlay opened");
        quiet.Release();

        _activation.Calls.ShouldBeEmpty();
    }

    [Fact]
    public void Interruptor_desligado_nao_faz_nada()
    {
        _flags.On = false;
        var quiet = NewQuiet();

        quiet.Begin();
        quiet.Quiet("overlay opened");
        quiet.Release();

        _activation.Calls.ShouldBeEmpty();
        _finder.AskedFor.ShouldBeEmpty();
    }

    [Fact]
    public void Usa_os_nomes_do_launcher_da_configuracao()
    {
        var settings = AppSettings.CreateDefault();
        settings = settings with { Launcher = settings.Launcher with { ProcessNames = ["MyPlaynite"] } };
        _front = "MyPlaynite";
        var quiet = NewQuiet(settings);
        quiet.Begin();

        quiet.Quiet("overlay opened");
        quiet.Release();

        _finder.AskedFor.ShouldBe(["MyPlaynite"]);
        _activation.Calls.ShouldBe(["off:" + PlayniteWindow, "on:" + PlayniteWindow]);
    }

    [Fact]
    public void O_log_traz_o_momento_e_o_codigo_sem_titulo_de_janela()
    {
        var quiet = NewQuiet();
        quiet.Begin();

        quiet.Quiet("after the change");

        _log.Entries.ShouldContain(e => e.Area == "playnite" && e.Message == "after the change: told Playnite it is not active");
        _log.Events.ShouldBe([DiagnosticEvents.PlayniteQuiet]);
    }

    private PlayniteOverlayQuiet NewQuiet(AppSettings? settings = null) => new(
        _finder,
        () => _front is null
            ? ForegroundWindow.Nothing
            : new ForegroundWindow(ForegroundStatus.Found, new ProcessIdentity(7, _front, DateTimeOffset.UnixEpoch), PlayniteWindow),
        _activation,
        new FakeCurrentSettingsProvider(settings ?? AppSettings.CreateDefault()),
        _flags,
        _log);

    private sealed class FakeFinder : IPlayniteWindowFinder
    {
        public nint Window { get; set; } = PlayniteWindow;

        public List<string> AskedFor { get; } = [];

        public nint MainWindow(IReadOnlyList<string> processNames)
        {
            AskedFor.AddRange(processNames);
            return Window;
        }
    }

    private sealed class FakeActivation : IPlayniteActivation
    {
        public List<string> Calls { get; } = [];

        public bool Activate(nint window)
        {
            Calls.Add("on:" + window);
            return true;
        }

        public bool Deactivate(nint window)
        {
            Calls.Add("off:" + window);
            return true;
        }
    }

    private sealed class FakeFlags : IFeatureFlags
    {
        public bool On { get; set; } = true;

        public bool IsEnabled(string key) => On && key == FeatureCatalog.QuietPlayniteKey;
    }
}
