using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

public class CloseGameProtectionTests
{
    private static readonly DateTimeOffset _start = new(2026, 11, 27, 20, 0, 0, TimeSpan.Zero);

    private static readonly AppSettings _settings = AppSettings.CreateDefault() with
    {
        Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp.exe"] },
        Controller = new ControllerSettings { CloseGame = new CloseGameSettings { ProtectedNames = ["obs64"] } },
    };

    [Theory]
    [InlineData("playnite.fullscreenapp", CloseGameProtectionReason.Launcher)]
    [InlineData("Playnite.FullscreenApp.EXE", CloseGameProtectionReason.Launcher)]
    [InlineData("OBS64.exe", CloseGameProtectionReason.UserList)]
    [InlineData("csrss", CloseGameProtectionReason.Fixed)]
    [InlineData("applicationframehost.exe", CloseGameProtectionReason.Fixed)]
    [InlineData("", CloseGameProtectionReason.Fixed)]
    [InlineData("Charlie", CloseGameProtectionReason.None)]
    public void CheckName_compara_sem_exe_e_sem_maiusculas(string name, CloseGameProtectionReason expected)
    {
        CloseGameProtection.CheckName(name, _settings).ShouldBe(expected);
    }

    [Theory]
    [InlineData("Playnite.DesktopApp")]
    [InlineData("playnite.desktopapp.exe")]
    public void O_modo_janela_do_playnite_e_launcher_mesmo_sem_estar_na_lista(string name)
    {
        AppSettings withoutLaunchers = AppSettings.CreateDefault();

        CloseGameProtection.CheckName(name, withoutLaunchers).ShouldBe(CloseGameProtectionReason.Launcher);
    }

    [Fact]
    public void Inicio_um_segundo_antes_da_sessao_ainda_vale()
    {
        var almost = new ProcessIdentity(1, "Charlie", _start.AddMilliseconds(-900));
        var before = new ProcessIdentity(2, "Charlie", _start.AddSeconds(-2));

        CloseGameProtection.Check(almost, _start, _settings).ShouldBe(CloseGameProtectionReason.None);
        CloseGameProtection.Check(before, _start, _settings).ShouldBe(CloseGameProtectionReason.StartedBeforeSession);
    }

    [Fact]
    public void O_interruptor_da_aba_Janelas_nao_solta_o_combo_nem_o_Fechar_o_jogo()
    {
        AppSettings on = _settings with { Features = new FeatureSettings().With(FeatureCatalog.EndOpenedBeforeKey, true) };

        CloseGameProtection.Check(new ProcessIdentity(2, "chrome", _start.AddHours(-1)), _start, on).ShouldBe(CloseGameProtectionReason.StartedBeforeSession);
    }

    [Theory]
    [InlineData("sunshine", true)]
    [InlineData("sunshinesvc.exe", true)]
    [InlineData("SunshineHelper", true)]
    [InlineData("SunshineHelper.LaunchWait", true)]
    [InlineData("Playnite.FullscreenApp", true)]
    [InlineData("Playnite.DesktopApp", true)]
    [InlineData("conhost", false)]
    [InlineData("obs64", false)]
    [InlineData("Charlie", false)]
    [InlineData("", false)]
    public void Quem_a_transmissao_precisa_ter_aberto(string name, bool expected)
    {
        CloseGameProtection.StreamNeeds(name, _settings).ShouldBe(expected);
    }

    [Fact]
    public void Nome_protegido_ganha_de_horario()
    {
        var launcher = new ProcessIdentity(1, "Playnite.FullscreenApp", _start.AddMinutes(1));

        CloseGameProtection.Check(launcher, _start, _settings).ShouldBe(CloseGameProtectionReason.Launcher);
    }

    [Fact]
    public void Argumentos_nulos_sao_recusados()
    {
        Should.Throw<ArgumentNullException>(() => CloseGameProtection.Check(null!, _start, _settings));
        Should.Throw<ArgumentNullException>(() => CloseGameProtection.CheckName(null!, _settings));
        Should.Throw<ArgumentNullException>(() => CloseGameProtection.CheckName("x", null!));
    }
}
