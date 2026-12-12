using Microsoft.Win32;
using Shouldly;
using SunshineHelper.Domain.Transitions;
using SunshineHelper.Infrastructure.Launcher;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Launcher;

/// <summary>E24b: the registry reading, on throwaway keys that stand in for HKCU and HKLM.</summary>
public sealed class WindowsLauncherProgramsTests : IDisposable
{
    private readonly string _keyPath = @"Software\SunshineHelperTests\" + Guid.NewGuid().ToString("n");
    private readonly string _folder = Directory.CreateTempSubdirectory("sh-launchers-").FullName;
    private readonly RegistryKey _root;

    public WindowsLauncherProgramsTests() => _root = Registry.CurrentUser.CreateSubKey(_keyPath);

    public void Dispose()
    {
        _root.Dispose();
        Registry.CurrentUser.DeleteSubKeyTree(_keyPath, throwOnMissingSubKey: false);
        Directory.Delete(_folder, recursive: true);
    }

    private WindowsLauncherPrograms NewPrograms() => new(_root, _root);

    private void Set(string subKey, string name, object value)
    {
        using RegistryKey key = _root.CreateSubKey(subKey);
        key.SetValue(name, value);
    }

    [Fact]
    public void Acha_o_Steam_pelo_registro_com_barras_normais()
    {
        string exe = Path.Combine(_folder, "steam.exe");
        File.WriteAllText(exe, string.Empty);
        Set(@"Software\Valve\Steam", "SteamExe", exe.Replace('\\', '/'));

        NewPrograms().PathOf(CurtainLauncher.Steam).ShouldBe(exe);
    }

    [Fact]
    public void Chave_que_aponta_para_arquivo_ausente_nao_conta_como_instalado()
    {
        Set(@"Software\Valve\Steam", "SteamExe", Path.Combine(_folder, "steam.exe"));

        NewPrograms().PathOf(CurtainLauncher.Steam).ShouldBeNull();
        NewPrograms().PathOf(CurtainLauncher.Ea).ShouldBeNull();
        NewPrograms().PathOf(CurtainLauncher.Gog).ShouldBeNull();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(440, true)]
    public void Jogo_da_Steam_rodando_vem_do_RunningAppID(int appId, bool running)
    {
        Set(@"Software\Valve\Steam", "RunningAppID", appId);

        NewPrograms().IsGameRunning(CurtainLauncher.Steam).ShouldBe(running);
    }
}
