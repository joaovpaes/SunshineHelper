using System.Text;
using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Infrastructure.Diagnostics;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Diagnostics;

/// <summary>
/// Acceptance of ADR 0038: in the three Q0 scenarios (common game, administrator game,
/// Playnite only) the package built from files on disk has the sources, its summary points at
/// the injected error, no fake sensitive data survives and it stays under the size limit.
/// </summary>
public sealed class DiagnosticPackageScenarioTests : IDisposable
{
    private static readonly DateTime _start = new(2026, 12, 5, 10, 0, 0);
    private static readonly DiagnosticWindow _window = new(_start, _start.AddHours(2));

    private static readonly string[] _secrets =
        ["192.168.1.77", "00:11:22:33:44:55", "AABBCCDDEEFF00112233", "0123456789ABCDEF", "fakeuser", "DESKTOP-FAKE01", "someone@example.com", "76561198000000001"];

    private const string Sensitive =
        "2026-12-05 10:00:01.000 [INFO] channel: client 192.168.1.77 mac 00:11:22:33:44:55 rikey=AABBCCDDEEFF00112233 uniqueid=0123456789ABCDEF\n"
        + "2026-12-05 10:00:02.000 [INFO] app: C:\\Users\\fakeuser\\AppData on DESKTOP-FAKE01 for someone@example.com\n";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "sunshinehelper-tests-" + Guid.NewGuid().ToString("n"));

    public DiagnosticPackageScenarioTests() => Directory.CreateDirectory(_directory);

    [Theory]
    [InlineData("jogo comum", "app", "2026-12-05 10:05:00.000 [ERROR] display: could not apply the profile resolution\n", "could not apply the profile resolution")]
    [InlineData("administrador", "app", "2026-12-05 10:05:00.000 [ERROR] pause: access denied suspending the game\n", "access denied suspending the game")]
    [InlineData("só Playnite", "playnite", "05-12 10:05:00.000|ERROR|Games:Failed to start the library\n", "Failed to start the library")]
    public async Task Pacote_aponta_o_erro_do_cenario_sem_vazar_dados(string scenario, string failingSource, string errorLine, string expected)
    {
        bool inPlaynite = failingSource == "playnite";
        string appLog = Write("app.log", Sensitive + (inPlaynite ? string.Empty : errorLine));
        string sunshineLog = Write("sunshine.log", "[2026-12-05 10:00:03.000]: Info: CLIENT CONNECTED from 192.168.1.77\n");
        Write("sunshine.conf", "min_log_level = info\n");
        Write("apps.json", """{"apps":[{"name":"Desktop","cmd":"C:\\Users\\fakeuser\\prep.exe"}]}""");
        Write(
            "playnite.log",
            "05-12 10:00:04.000|INFO |App:started\n"
            + "05-12 10:00:04.500|INFO |SteamLibrary#SteamLibrary:Returning Steam user ID: 76561198000000001\n"
            + (inPlaynite ? errorLine : string.Empty));
        Write("extensions.log", string.Empty);

        var collector = new DiagnosticPackageCollector(
        [
            new AppLogSource(appLog),
            new StateSource(Path.Combine(_directory, "current-session.json"), Path.Combine(_directory, "paused.json")),
            new SunshineSource(sunshineLog),
            new PlayniteSource(_directory, []),
        ]);
        var sources = await collector.CollectAsync(_window, CancellationToken.None);

        string text = DiagnosticPackageBuilder.Build(new DiagnosticPackageInput
        {
            GeneratedAt = new DateTimeOffset(_window.To, TimeSpan.FromHours(-3)),
            AppVersion = "0.0.0-test",
            OsVersion = "10.0.26300",
            Window = _window,
            Reason = scenario,
            Sources = sources,
            MachineName = "DESKTOP-FAKE01",
            UserName = "fakeuser",
        });

        string summary = text[text.IndexOf("## 1 ", StringComparison.Ordinal)..text.IndexOf("## 2 ", StringComparison.Ordinal)];
        summary.ShouldContain(expected);
        summary.ShouldContain("- app: ");
        summary.ShouldContain("- sunshine: 1 lines");
        summary.ShouldContain("- playnite: ");
        foreach (string secret in _secrets)
        {
            text.ShouldNotContain(secret, Case.Insensitive);
        }

        Encoding.UTF8.GetByteCount(text).ShouldBeLessThanOrEqualTo(DiagnosticPackageBuilder.MaxBytes);
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string Write(string name, string content)
    {
        string path = Path.Combine(_directory, name);
        File.WriteAllText(path, content);
        return path;
    }
}
