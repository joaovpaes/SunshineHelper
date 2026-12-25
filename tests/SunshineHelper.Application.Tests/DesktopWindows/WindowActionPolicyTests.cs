using Shouldly;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.DesktopWindows;

/// <summary>Which button works on which window (docs/adr/0021-tela-janelas-do-overlay.md, section 2).</summary>
public class WindowActionPolicyTests
{
    private static readonly DateTimeOffset _start = new(2026, 11, 27, 20, 0, 0, TimeSpan.Zero);

    private static readonly AppSettings _settings = AppSettings.CreateDefault() with
    {
        Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
        Controller = new ControllerSettings { CloseGame = new CloseGameSettings { ProtectedNames = ["Discord"] } },
    };

    private static readonly WindowRules _stream = new(_settings, _start);
    private static readonly WindowRules _noStream = new(_settings, null);

    /// <summary>With <c>overlay.endOpenedBefore</c> on (CE4), as it comes, and off.</summary>
    private static readonly WindowRules _endsOpenedBefore = Switched(true);
    private static readonly WindowRules _keepsOpenedBefore = Switched(false);

    private static WindowRules Switched(bool on) =>
        _stream with { Settings = _settings with { Features = new FeatureSettings().With(FeatureCatalog.EndOpenedBeforeKey, on) } };

    private static DesktopWindow Window(string name, int minutesAfterStart = 5, bool elevated = false, bool minimized = false) =>
        new(10, "Título", new ProcessIdentity(1, name, _start.AddMinutes(minutesAfterStart)), elevated, minimized);

    private static readonly DesktopWindow _unknown = new(10, "?", null, false, false);

    [Fact]
    public void A_vale_para_qualquer_janela()
    {
        WindowActionPolicy.Check(WindowAction.BringToFront, _unknown, _stream).ShouldBe(WindowActionBlock.None);
        WindowActionPolicy.Check(WindowAction.BringToFront, Window("ApplicationFrameHost"), _stream).ShouldBe(WindowActionBlock.None);
        WindowActionPolicy.Check(WindowAction.BringToFront, Window("Playnite.FullscreenApp"), _noStream).ShouldBe(WindowActionBlock.None);
    }

    [Theory]
    [InlineData(WindowAction.Close)]
    [InlineData(WindowAction.End)]
    public void Programa_desconhecido_so_aceita_A(WindowAction action)
    {
        WindowActionPolicy.Check(action, _unknown, _stream).ShouldBe(WindowActionBlock.Unknown);
    }

    [Theory]
    [InlineData(WindowAction.Close)]
    [InlineData(WindowAction.End)]
    public void Lista_fixa_e_launcher_nunca_fecham(WindowAction action)
    {
        WindowActionPolicy.Check(action, Window("ApplicationFrameHost"), _stream).ShouldBe(WindowActionBlock.Fixed);
        WindowActionPolicy.Check(action, Window("Playnite.FullscreenApp"), _stream).ShouldBe(WindowActionBlock.Launcher);
        WindowActionPolicy.Check(action, Window("playnite.fullscreenapp.exe"), _noStream).ShouldBe(WindowActionBlock.Launcher);
    }

    [Fact]
    public void Sem_o_interruptor_o_programa_aberto_antes_fecha_mas_nao_finaliza()
    {
        var chrome = Window("chrome", minutesAfterStart: -30) with { InWindowsFolder = false };

        WindowActionPolicy.Check(WindowAction.Close, chrome, _keepsOpenedBefore).ShouldBe(WindowActionBlock.None);
        WindowActionPolicy.Check(WindowAction.End, chrome, _keepsOpenedBefore).ShouldBe(WindowActionBlock.StartedBeforeSession);
    }

    [Fact]
    public void Com_o_interruptor_o_programa_aberto_antes_tambem_e_finalizado()
    {
        var chrome = Window("chrome", minutesAfterStart: -30) with { InWindowsFolder = false };

        WindowActionPolicy.Check(WindowAction.End, chrome, _endsOpenedBefore).ShouldBe(WindowActionBlock.None);
        WindowActionPolicy.Check(WindowAction.Close, chrome, _endsOpenedBefore).ShouldBe(WindowActionBlock.None);
        WindowActionPolicy.Check(WindowAction.End, chrome, _stream).ShouldBe(WindowActionBlock.None, "it comes on (PV0)");
    }

    [Fact]
    public void Programa_do_Windows_ou_sem_pasta_conhecida_aberto_antes_nao_e_finalizado()
    {
        var windows = Window("TextInputHost", minutesAfterStart: -30) with { InWindowsFolder = true };
        var unreadable = Window("chrome", minutesAfterStart: -30);

        WindowActionPolicy.Check(WindowAction.End, windows, _endsOpenedBefore).ShouldBe(WindowActionBlock.WindowsProgram);
        WindowActionPolicy.Check(WindowAction.Close, windows, _endsOpenedBefore).ShouldBe(WindowActionBlock.None);
        WindowActionPolicy.Check(WindowAction.End, unreadable, _endsOpenedBefore).ShouldBe(WindowActionBlock.StartedBeforeSession);
        WindowActionPolicy.Check(WindowAction.End, Window("notepad") with { InWindowsFolder = true }, _endsOpenedBefore)
            .ShouldBe(WindowActionBlock.None, "opened during the stream: as before");
    }

    [Fact]
    public void Com_o_interruptor_as_outras_protecoes_continuam()
    {
        WindowActionBlock End(string name, bool elevated = false) => WindowActionPolicy.Check(
            WindowAction.End, Window(name, minutesAfterStart: -30, elevated: elevated) with { InWindowsFolder = false }, _endsOpenedBefore);

        End("sunshine").ShouldBe(WindowActionBlock.Fixed);
        End("SunshineHelper").ShouldBe(WindowActionBlock.Fixed);
        End("Playnite.FullscreenApp").ShouldBe(WindowActionBlock.Launcher);
        End("Playnite.DesktopApp").ShouldBe(WindowActionBlock.Launcher);
        End("Discord").ShouldBe(WindowActionBlock.Protected);
        End("tool", elevated: true).ShouldBe(WindowActionBlock.ElevatedOutsideStream);
        WindowActionPolicy.Check(WindowAction.End, Window("chrome", -30) with { InWindowsFolder = false }, _endsOpenedBefore with { SessionStartedAt = null })
            .ShouldBe(WindowActionBlock.NoSession);
    }

    [Fact]
    public void Protegido_pelo_usuario_fecha_mas_nao_finaliza()
    {
        var discord = Window("Discord");

        WindowActionPolicy.Check(WindowAction.Close, discord, _stream).ShouldBe(WindowActionBlock.None);
        WindowActionPolicy.Check(WindowAction.End, discord, _stream).ShouldBe(WindowActionBlock.Protected);
        WindowActionPolicy.Check(WindowAction.End, discord, _noStream).ShouldBe(WindowActionBlock.Protected);
    }

    [Fact]
    public void Jogo_aberto_na_transmissao_fecha_e_finaliza()
    {
        var game = Window("Charlie");

        WindowActionPolicy.Check(WindowAction.Close, game, _stream).ShouldBe(WindowActionBlock.None);
        WindowActionPolicy.Check(WindowAction.End, game, _stream).ShouldBe(WindowActionBlock.None);
    }

    [Fact]
    public void Sem_transmissao_nada_e_finalizado()
    {
        WindowActionPolicy.Check(WindowAction.End, Window("Charlie"), _noStream).ShouldBe(WindowActionBlock.NoSession);
        WindowActionPolicy.Check(WindowAction.Close, Window("Charlie"), _noStream).ShouldBe(WindowActionBlock.None);
    }

    [Fact]
    public void Administrador_so_fecha_o_que_foi_aberto_na_transmissao()
    {
        WindowActionPolicy.Check(WindowAction.Close, Window("game", elevated: true), _stream).ShouldBe(WindowActionBlock.None);
        WindowActionPolicy.Check(WindowAction.Close, Window("tool", -30, elevated: true), _stream).ShouldBe(WindowActionBlock.ElevatedOutsideStream);
        WindowActionPolicy.Check(WindowAction.Close, Window("game", elevated: true), _noStream).ShouldBe(WindowActionBlock.NoSession);
        WindowActionPolicy.Check(WindowAction.End, Window("game", elevated: true), _stream).ShouldBe(WindowActionBlock.None);
    }

    [Fact]
    public void Etiquetas_de_cada_linha()
    {
        WindowActionPolicy.Tags(Window("Charlie"), _stream).ShouldBe(WindowTags.None);
        WindowActionPolicy.Tags(Window("game", elevated: true, minimized: true), _stream).ShouldBe(WindowTags.Elevated | WindowTags.Minimized);
        WindowActionPolicy.Tags(Window("Playnite.FullscreenApp", -30), _stream).ShouldBe(WindowTags.Launcher | WindowTags.StartedBeforeSession);
        WindowActionPolicy.Tags(Window("Discord"), _stream).ShouldBe(WindowTags.Protected);
        WindowActionPolicy.Tags(Window("ApplicationFrameHost"), _stream).ShouldBe(WindowTags.Protected);
        WindowActionPolicy.Tags(Window("chrome", -30), _noStream).ShouldBe(WindowTags.None);
        WindowActionPolicy.Tags(_unknown, _stream).ShouldBe(WindowTags.Unknown);
    }

    [Fact]
    public void Argumentos_nulos_sao_recusados()
    {
        Should.Throw<ArgumentNullException>(() => WindowActionPolicy.Check(WindowAction.Close, null!, _stream));
        Should.Throw<ArgumentNullException>(() => WindowActionPolicy.Check(WindowAction.Close, _unknown, null!));
        Should.Throw<ArgumentNullException>(() => WindowActionPolicy.Tags(null!, _stream));
        Should.Throw<ArgumentNullException>(() => WindowActionPolicy.Tags(_unknown, null!));
    }
}
