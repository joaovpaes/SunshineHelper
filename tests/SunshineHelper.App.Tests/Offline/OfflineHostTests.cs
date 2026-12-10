using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Offline;

/// <summary>
/// E37a (ADR 0048): the app host can be built "offline" for the UI tests. It reads and writes only the folder it is
/// given, starts nothing that listens or watches (no pipe, no log reader, no controller, no audio), and never
/// touches the user's settings.json, snapshot or devices list.
/// </summary>
public sealed class OfflineHostTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-offline-" + Guid.NewGuid().ToString("N"));

    public OfflineHostTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task The_host_starts_with_the_settings_it_was_given_and_no_problems()
    {
        var settings = AppSettings.CreateDefault() with { Language = "pt-BR" };

        await using var host = await AppHost.StartOfflineAsync(settings, _folder);

        host.Settings.Current.Language.ShouldBe("pt-BR");
        host.StartupProblems.ShouldBeEmpty();
        host.LogMonitorRunning.ShouldBeFalse();
    }

    [Fact]
    public async Task With_nothing_in_the_folder_the_panel_says_there_is_no_session()
    {
        await using var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);

        var status = await host.Status.ReadAsync(CancellationToken.None);

        status.Kind.ShouldBe(SessionStatusKind.Idle);
    }

    [Fact]
    public async Task Saving_a_change_writes_inside_the_folder_only()
    {
        await using var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);

        await host.UpdateSettingsAsync(s => s with { Language = "en" }, CancellationToken.None);

        File.Exists(Path.Combine(_folder, "settings.json")).ShouldBeTrue();
        host.Settings.Current.Language.ShouldBe("en");
        host.SettingsFile.ShouldStartWith(_folder);
    }

    [Fact]
    public async Task The_default_paths_are_still_the_users_own()
    {
        // The offline start must not move the app's real paths: they stay under the user's LocalAppData.
        AppHost.SettingsPath.ShouldEndWith(Path.Combine("SunshineHelper", "settings.json"));
        await using var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        host.SettingsFile.ShouldNotBe(AppHost.SettingsPath);
    }

    [Fact]
    public async Task The_offline_log_is_the_one_given()
    {
        var log = new ListDiagnosticLog();

        await using var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder, log);

        log.Entries.ShouldContain(e => e.Area == "app");
    }
}
