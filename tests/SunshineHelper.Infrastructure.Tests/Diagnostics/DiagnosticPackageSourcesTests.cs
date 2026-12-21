using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Infrastructure.Diagnostics;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Diagnostics;

public sealed class DiagnosticPackageSourcesTests : IDisposable
{
    private static readonly DiagnosticWindow _window = new(new DateTime(2026, 12, 5, 10, 0, 0), new DateTime(2026, 12, 5, 12, 0, 0));

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "sunshinehelper-tests-" + Guid.NewGuid().ToString("n"));

    public DiagnosticPackageSourcesTests() => Directory.CreateDirectory(_directory);

    [Fact]
    public async Task AppLogSource_le_o_log_girado_e_o_atual_so_na_janela()
    {
        string log = Write("app.log", "2026-12-05 11:00:00.000 [ERROR] overlay: new\n2026-12-05 13:00:00.000 [INFO] overlay: after\n");
        Write("app.log.1", "2026-12-05 09:00:00.000 [INFO] overlay: before\n2026-12-05 10:30:00.000 [INFO] overlay: old\n");

        var result = await new AppLogSource(log).CollectAsync(_window, CancellationToken.None);

        result.Entries.Select(e => e.Message).ShouldBe(["old", "new"]);
        result.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public async Task AppLogSource_avisa_quando_o_log_nao_existe()
    {
        var result = await new AppLogSource(Path.Combine(_directory, "missing.log")).CollectAsync(_window, CancellationToken.None);

        result.Entries.ShouldBeEmpty();
        result.Warnings.ShouldHaveSingleItem().ShouldContain("app.log");
    }

    [Fact]
    public async Task SunshineSource_le_log_chaves_do_conf_e_apps_sem_tocar_no_estado()
    {
        string log = Write("sunshine.log", "[2026-12-05 10:10:00.000]: Warning: no gamepad\n");
        Write("sunshine.conf", "min_log_level = info\n# gamepad = ds4\ngamepad=x360\nsunshine_name = SECRET-HOST\n");
        Write("apps.json", """{"apps":[{"name":"Desktop","cmd":"","image-path":"x.png"},{"name":"Playnite","cmd":"playnite.exe"}]}""");
        Write("sunshine_state.json", """{"root":{"uniqueid":"STATE-SECRET"}}""");

        var result = await new SunshineSource(log).CollectAsync(_window, CancellationToken.None);

        result.Entries.ShouldHaveSingleItem().Level.ShouldBe(EntryLevel.Warning);
        result.Environment.ShouldContain("sunshine.conf min_log_level = info");
        result.Environment.ShouldContain("sunshine.conf gamepad = x360");
        result.Environment.ShouldContain("sunshine.conf gamepad_driver = (default)");
        result.Environment.ShouldContain("apps.json Desktop · ");
        result.Environment.ShouldContain("apps.json Playnite · playnite.exe");
        string all = string.Join('\n', result.Environment);
        all.ShouldNotContain("SECRET-HOST");
        all.ShouldNotContain("STATE-SECRET");
        all.ShouldNotContain("x.png");
    }

    [Fact]
    public async Task SunshineSource_traz_a_conferencia_do_controle_virtual()
    {
        string log = Write("sunshine.log", string.Empty);
        Write("sunshine.conf", "gamepad = auto\n");

        var result = await new SunshineSource(log, () => false).CollectAsync(_window, CancellationToken.None);

        result.Environment.ShouldContain(
            "virtual controller check: ViGEmBus not installed · gamepad_driver (default) · gamepad auto · problems: DriverMissing, DriverOptionNotViGEm, GamepadNotX360");
    }

    [Fact]
    public async Task SunshineSource_sem_caminho_configurado_so_avisa()
    {
        var result = await new SunshineSource(null).CollectAsync(_window, CancellationToken.None);

        result.Warnings.ShouldHaveSingleItem().ShouldContain("no Sunshine log path");
    }

    [Fact]
    public void AppLines_avisa_json_quebrado()
    {
        List<string> warnings = [];

        SunshineSource.AppLines("{not json", warnings).ShouldBeEmpty();
        warnings.ShouldHaveSingleItem().ShouldContain("not valid JSON");
    }

    [Fact]
    public void Write_grava_com_o_nome_do_adr_e_sem_deixar_temporario()
    {
        string path = DiagnosticPackageFiles.Write(_directory, new DateTimeOffset(2026, 12, 5, 14, 7, 0, TimeSpan.Zero), "text");

        Path.GetFileName(path).ShouldBe("diagnostico-20261205-1407.md");
        File.ReadAllText(path).ShouldBe("text");
        Directory.GetFiles(_directory, "*.tmp").ShouldBeEmpty();
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string Write(string name, string content)
    {
        string path = Path.Combine(_directory, name);
        File.WriteAllText(path, content);
        return path;
    }
}
