using Shouldly;
using SunshineHelper.Application.Monitoring;
using SunshineHelper.Application.Settings;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Monitoring;

public class MissingTriggerWatchTests
{
    private const string Trigger = "C:/Apps/SunshineHelper.Trigger.exe";

    private readonly FakeTriggerFiles _files = new();
    private int _warnings;

    [Fact]
    public void Trigger_presente_nao_avisa()
    {
        var watch = NewWatch("C:/Sunshine/config/sunshine.log");

        watch.Check();

        watch.Missing.ShouldBeEmpty();
        _warnings.ShouldBe(0);
    }

    [Fact]
    public void Trigger_sumido_avisa_uma_vez_so()
    {
        var watch = NewWatch("C:/Sunshine/config/sunshine.log");
        _files.Gone = true;

        watch.Check();
        watch.Check();

        watch.Missing.ShouldBe([Trigger]);
        _warnings.ShouldBe(1);
    }

    [Fact]
    public void Trigger_que_volta_e_some_de_novo_avisa_de_novo()
    {
        var watch = NewWatch("C:/Sunshine/config/sunshine.log");
        _files.Gone = true;
        watch.Check();
        _files.Gone = false;
        watch.Check();
        watch.Missing.ShouldBeEmpty();
        _files.Gone = true;

        watch.Check();

        _warnings.ShouldBe(2);
    }

    [Fact]
    public void Arquivo_ilegivel_por_um_momento_nao_repete_o_aviso()
    {
        var watch = NewWatch("C:/Sunshine/config/sunshine.log");
        _files.Gone = true;
        watch.Check();
        _files.Unreadable = true;
        watch.Check();
        _files.Unreadable = false;

        watch.Check();

        _warnings.ShouldBe(1);
    }

    [Fact]
    public void Sem_caminho_do_log_nao_le_nada()
    {
        var watch = NewWatch(logPath: null);
        _files.Gone = true;

        watch.Check();

        _files.Reads.ShouldBe(0);
        _warnings.ShouldBe(0);
    }

    private MissingTriggerWatch NewWatch(string? logPath)
    {
        var settings = new CurrentSettingsHolder(AppSettings.CreateDefault() with { SunshineLogPath = logPath });
        var watch = new MissingTriggerWatch(_files, settings);
        watch.Disappeared += () => _warnings++;
        return watch;
    }

    private sealed class FakeTriggerFiles : ITriggerFiles
    {
        public bool Gone { get; set; }

        public bool Unreadable { get; set; }

        public int Reads { get; private set; }

        public string? ReadText(string path)
        {
            Reads++;
            return Unreadable || !path.EndsWith("apps.json", StringComparison.Ordinal)
                ? null
                : "{\"apps\":[{\"prep-cmd\":[{\"do\":\"" + Trigger + " start\"}]}]}";
        }

        public bool IsGone(string path) => Gone;
    }
}
