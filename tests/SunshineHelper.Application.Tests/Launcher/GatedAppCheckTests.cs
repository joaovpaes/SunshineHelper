using Shouldly;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Monitoring;
using SunshineHelper.Application.Settings;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Launcher;

/// <summary>PV14: the apps.json read sits next to the Sunshine log the person pointed the app at.</summary>
public class GatedAppCheckTests
{
    private const string Apps = """{ "apps": [ { "name": "Playnite", "cmd": "C:\\SH\\SunshineHelper.LaunchWait.exe" } ] }""";

    private readonly FakeFiles _files = new() { Apps = Apps };

    [Fact]
    public void Le_o_apps_json_da_pasta_do_log_do_Sunshine()
    {
        NewCheck("C:/Sunshine/config/sunshine.log").OpensThroughGate("Playnite").ShouldBeTrue();

        _files.LastPath.ShouldBe(Path.Combine(Path.GetDirectoryName("C:/Sunshine/config/sunshine.log")!, "apps.json"));
    }

    [Fact]
    public void Sem_o_caminho_do_log_nao_le_nada()
    {
        NewCheck(null).OpensThroughGate("Playnite").ShouldBeFalse();

        _files.Reads.ShouldBe(0);
    }

    [Fact]
    public void Sem_nome_do_app_nao_le_nada()
    {
        NewCheck("C:/Sunshine/config/sunshine.log").OpensThroughGate(null).ShouldBeFalse();

        _files.Reads.ShouldBe(0);
    }

    [Fact]
    public void Arquivo_que_nao_abre_nao_conta()
    {
        _files.Apps = null;

        NewCheck("C:/Sunshine/config/sunshine.log").OpensThroughGate("Playnite").ShouldBeFalse();
    }

    private GatedAppCheck NewCheck(string? logPath) =>
        new(_files, new CurrentSettingsHolder(AppSettings.CreateDefault() with { SunshineLogPath = logPath }));

    private sealed class FakeFiles : ITriggerFiles
    {
        public string? Apps { get; set; }

        public int Reads { get; private set; }

        public string? LastPath { get; private set; }

        public string? ReadText(string path)
        {
            Reads++;
            LastPath = path;
            return Apps;
        }

        public bool IsGone(string path) => false;
    }
}
