using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Infrastructure.Diagnostics;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Diagnostics;

public sealed class PlayniteAndStateSourceTests : IDisposable
{
    private static readonly DiagnosticWindow _window = new(new DateTime(2026, 12, 5, 10, 0, 0), new DateTime(2026, 12, 5, 12, 0, 0));

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "sunshinehelper-tests-" + Guid.NewGuid().ToString("n"));

    public PlayniteAndStateSourceTests() => Directory.CreateDirectory(_directory);

    [Fact]
    public async Task PlayniteSource_junta_os_dois_logs_sem_debug_e_com_a_primeira_linha_do_erro()
    {
        Write("playnite.log", "05-12 11:00:00.000|ERROR|Games:Failed to start\nSystem.IO.IOException: locked\n   at X()\n05-12 11:00:01.000|DEBUG|A:noise\n");
        Write("extensions.log", "05-12 10:30:00.000|INFO |Bridge:ready\n05-12 09:00:00.000|INFO |Bridge:old\n");

        var result = await new PlayniteSource(_directory, []).CollectAsync(_window, CancellationToken.None);

        result.Entries.Select(e => e.Message).ShouldBe(["ready", "Failed to start | System.IO.IOException: locked"]);
        result.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public async Task PlayniteSource_resume_modo_temas_e_extensoes_sem_o_resto_do_config()
    {
        Write("playnite.log", string.Empty);
        Write("extensions.log", string.Empty);
        Write("config.json", """{"StartInFullscreen":true,"Theme":"Nova_X_0a95b7a3-00e4-412d-b301-f2fa3f98dfad","Secret":"HIDDEN"}""");
        Write("fullscreenConfig.json", """{"Theme":"Solaris_b6e50d04-24ae-4ecd-bd3a-080367930992"}""");
        Directory.CreateDirectory(Path.Combine(_directory, "Extensions", "x"));
        Write(Path.Combine("Extensions", "x", "extension.yaml"), "Id: x\nName: Bridge\nVersion: 1.2\n");

        var result = await new PlayniteSource(_directory, []).CollectAsync(_window, CancellationToken.None);

        result.Environment.ShouldContain("playnite starts in fullscreen: yes · desktop theme: Nova_X · fullscreen theme: Solaris");
        result.Environment.ShouldContain("playnite extensions (1): Bridge 1.2");
        string.Join('\n', result.Environment).ShouldNotContain("HIDDEN");
    }

    [Fact]
    public async Task PlayniteSource_sem_pasta_so_avisa()
    {
        var result = await new PlayniteSource(null, []).CollectAsync(_window, CancellationToken.None);

        result.Warnings.ShouldHaveSingleItem().ShouldContain("Playnite folder");
    }

    [Fact]
    public async Task StateSource_le_os_dois_arquivos_de_estado()
    {
        Write("paused.json", """{"processId":7,"name":"game","startedAt":"2026-12-05T10:00:00+00:00","pausedAt":"2026-12-05T10:05:00+00:00"}""");

        var result = await new StateSource(Path.Combine(_directory, "current-session.json"), Path.Combine(_directory, "paused.json"))
            .CollectAsync(_window, CancellationToken.None);

        result.HasLog.ShouldBeFalse();
        result.State.ShouldContain(line => line.Contains("nothing pending"));
        result.State.ShouldContain(line => line.Contains("PID 7"));
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private void Write(string name, string content) => File.WriteAllText(Path.Combine(_directory, name), content);
}
