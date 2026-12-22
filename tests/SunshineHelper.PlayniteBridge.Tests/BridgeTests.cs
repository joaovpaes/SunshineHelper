using System;
using System.IO;
using Shouldly;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Domain.Features;
using Xunit;

namespace SunshineHelper.PlayniteBridge.Tests;

/// <summary>The extension in C# keeps the PowerShell script's contract (ADR 0035, E12a): the app reads the record
/// unchanged.</summary>
public sealed class BridgeTests : IDisposable
{
    private static readonly DateTime _now = new(2026, 12, 11, 15, 30, 0, DateTimeKind.Utc);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-bridge-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private string GameFile => Path.Combine(_folder, BridgeFiles.GameFileName);

    private string NoticeFile => Path.Combine(_folder, BridgeFiles.NoticeFileName);

    private Bridge NewBridge() => new(new BridgeFiles(_folder), () => _now);

    [Fact]
    public void Game_started_writes_a_record_the_app_reads()
    {
        NewBridge().GameStarted("JR1", 4242, @"C:\Games\JR1", "Steam");

        PlayniteGameRecord? record = PlayniteGameRecord.TryParse(File.ReadAllText(GameFile));

        record.ShouldNotBeNull();
        record.Name.ShouldBe("JR1");
        record.ProcessId.ShouldBe(4242);
        record.InstallDirectory.ShouldBe(@"C:\Games\JR1");
        record.Source.ShouldBe("Steam");
        record.StartedAt.ShouldBe(new DateTimeOffset(_now));
    }

    [Fact]
    public void Quotes_backslashes_and_control_characters_survive_the_round_trip()
    {
        NewBridge().GameStarted("Jogo \"Um\"\t\\ ação", 1, "C:\\Pasta \"x\"", null);

        PlayniteGameRecord? record = PlayniteGameRecord.TryParse(File.ReadAllText(GameFile));

        record.ShouldNotBeNull();
        record.Name.ShouldBe("Jogo \"Um\"\\ ação");
        record.InstallDirectory.ShouldBe("C:\\Pasta \"x\"");
        record.Source.ShouldBe(string.Empty);
    }

    [Fact]
    public void The_file_has_no_byte_order_mark_and_the_cover_schema()
    {
        NewBridge().GameStarted("JR2", -5, null, null);

        byte[] bytes = File.ReadAllBytes(GameFile);
        bytes[0].ShouldBe((byte)'{');
        string text = File.ReadAllText(GameFile);
        text.ShouldStartWith("{\"schemaVersion\":2,");
        text.ShouldContain("\"processId\":0,");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_game_without_a_name_writes_nothing(string? name)
    {
        NewBridge().GameStarted(name, 1, "C:\\x", "Steam");

        File.Exists(GameFile).ShouldBeFalse();
    }

    [Fact]
    public void A_second_game_replaces_the_record_and_leaves_no_temporary_file()
    {
        Bridge bridge = NewBridge();
        bridge.GameStarted("JR1", 1, null, null);
        bridge.GameStarted("JR3", 2, null, null);

        PlayniteGameRecord.TryParse(File.ReadAllText(GameFile))!.Name.ShouldBe("JR3");
        Directory.GetFiles(_folder).Length.ShouldBe(1);
    }

    [Fact]
    public void Game_stopped_deletes_the_record_and_is_quiet_when_there_is_none()
    {
        Bridge bridge = NewBridge();
        bridge.GameStopped();
        bridge.GameStarted("JR4", 1, null, null);
        bridge.GameStopped();

        File.Exists(GameFile).ShouldBeFalse();
    }

    [Fact]
    public void Playnite_started_deletes_only_the_old_music_note()
    {
        Directory.CreateDirectory(_folder);
        string note = Path.Combine(_folder, BridgeFiles.OldMusicNoteName);
        File.WriteAllText(note, "{}");
        File.WriteAllText(GameFile, "{}");

        NewBridge().ApplicationStarted();

        File.Exists(note).ShouldBeFalse();
        File.Exists(GameFile).ShouldBeTrue();
    }

    [Fact]
    public void A_disk_error_is_swallowed()
    {
        Directory.CreateDirectory(_folder);
        Directory.CreateDirectory(GameFile); // a folder where the file should be: every write fails

        Should.NotThrow(() => NewBridge().GameStarted("JR1", 1, null, null));
        new BridgeFiles(_folder).Write(BridgeFiles.GameFileName, "{}").ShouldBeFalse();
    }

    [Fact]
    public void The_start_notice_reports_what_happened_to_it()
    {
        NewBridge().GameStarting(" ", null, null, null).ShouldBe(NoticeOutcome.NoName);
        NewBridge().GameStarting("JR1", null, null, null).ShouldBe(NoticeOutcome.Written);

        File.Delete(NoticeFile);
        Directory.CreateDirectory(NoticeFile); // a folder where the file should be: the write fails
        NewBridge().GameStarting("JR1", null, null, null).ShouldBe(NoticeOutcome.NotWritten);
    }

    [Fact]
    public void The_old_switches_set_to_false_in_the_apps_settings_change_nothing()
    {
        // PV13e (extension 1.6.0): the extension no longer reads settings.json; a file from an older app still
        // carrying the three keys off must not turn anything off.
        Directory.CreateDirectory(_folder);
        File.WriteAllText(
            Path.Combine(_folder, "settings.json"),
            "{\"features\":{\"flags\":{\"playnite.notices\":false,\"playnite.rescueMenu\":false,\"playnite.holdStickCombo\":false}}}");
        Bridge bridge = NewBridge();

        bridge.GameStarting("JR1", @"C:\Games\JR1", "Steam", @"C:\covers\JR1.png").ShouldBe(NoticeOutcome.Written);
        bridge.GameStarted("JR1", 7, null, null, @"C:\covers\JR1.png");

        File.Exists(NoticeFile).ShouldBeTrue();
        File.ReadAllText(GameFile).ShouldStartWith("{\"schemaVersion\":2,");
        bridge.RescueRequested().ShouldBeTrue();
    }

    [Theory]
    [InlineData("starting", PlayniteNoticeKind.Starting)]
    [InlineData("cancelled", PlayniteNoticeKind.Cancelled)]
    [InlineData("stopped", PlayniteNoticeKind.Stopped)]
    public void With_the_switch_on_each_notice_is_written_and_the_app_reads_it(string wire, PlayniteNoticeKind kind)
    {
        Bridge bridge = NewBridge();
        switch (kind)
        {
            case PlayniteNoticeKind.Starting:
                bridge.GameStarting("JR1", @"C:\Games\JR1", "Steam", @"C:\covers\JR1.png");
                break;
            case PlayniteNoticeKind.Cancelled:
                bridge.GameStartupCancelled("JR1", @"C:\Games\JR1", "Steam", @"C:\covers\JR1.png");
                break;
            default:
                bridge.GameStopped("JR1", @"C:\Games\JR1", "Steam");
                break;
        }

        string text = File.ReadAllText(NoticeFile);
        text.ShouldContain("\"event\":\"" + wire + "\"");
        PlayniteNotice? notice = PlayniteNotice.TryParse(text);
        notice.ShouldNotBeNull();
        notice.Kind.ShouldBe(kind);
        notice.Name.ShouldBe("JR1");
        notice.Source.ShouldBe("Steam");
        notice.InstallDirectory.ShouldBe(@"C:\Games\JR1");
        notice.At.ShouldBe(new DateTimeOffset(_now));
        notice.CoverPath.ShouldBe(kind == PlayniteNoticeKind.Stopped ? string.Empty : @"C:\covers\JR1.png");
    }

    [Fact]
    public void With_the_switch_on_the_game_record_carries_the_cover_in_schema_2()
    {
        NewBridge().GameStarted("JR1", 7, @"C:\Games\JR1", "Steam", @"C:\covers\JR1.png");

        string text = File.ReadAllText(GameFile);
        text.ShouldStartWith("{\"schemaVersion\":2,");
        PlayniteGameRecord? record = PlayniteGameRecord.TryParse(text);
        record.ShouldNotBeNull();
        record.ProcessId.ShouldBe(7);
        record.CoverPath.ShouldBe(@"C:\covers\JR1.png");
    }

    [Fact]
    public void A_game_without_a_cover_writes_an_empty_path_and_stopped_still_deletes_the_record()
    {
        Bridge bridge = NewBridge();
        bridge.GameStarted("JR1", 7, null, null, null);
        PlayniteGameRecord.TryParse(File.ReadAllText(GameFile))!.CoverPath.ShouldBe(string.Empty);

        bridge.GameStopped("JR1", null, null);

        File.Exists(GameFile).ShouldBeFalse();
        File.Exists(NoticeFile).ShouldBeTrue();
    }

    [Fact]
    public void A_notice_without_a_name_writes_nothing()
    {
        Bridge bridge = NewBridge();
        bridge.GameStarting(" ", null, null, null);
        bridge.GameStopped(null, null, null);

        File.Exists(NoticeFile).ShouldBeFalse();
    }

    [Fact]
    public void Restore_menu_item_drops_a_request_with_the_time_the_app_checks()
    {
        NewBridge().RescueRequested().ShouldBeTrue();

        using System.Text.Json.JsonDocument doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(_folder, BridgeFiles.RescueFileName)));
        doc.RootElement.GetProperty("schemaVersion").GetInt32().ShouldBe(1);
        DateTimeOffset.Parse(doc.RootElement.GetProperty("at").GetString()!, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal).ShouldBe(new DateTimeOffset(_now));
        File.Exists(Path.Combine(_folder, BridgeFiles.RescueFileName + ".tmp")).ShouldBeFalse();
    }

    [Fact]
    public void The_app_no_longer_ships_the_switches_the_extension_used_to_read()
    {
        // PV13e: with the keys gone from the catalog, a leftover key in settings.json is ignored by the app too.
        foreach (string key in new[] { "playnite.notices", "playnite.rescueMenu", "playnite.holdStickCombo" })
        {
            FeatureCatalog.All.ShouldNotContain(f => f.Key == key);
        }
    }

    [Fact]
    public void The_manifest_is_a_csharp_plugin_with_the_installer_id()
    {
        string manifest = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "extension.yaml"));

        manifest.ShouldContain("Id: " + PlayniteExtensionService.ExtensionId);
        manifest.ShouldContain("Type: GenericPlugin");
        manifest.ShouldContain("Module: SunshineHelper.PlayniteBridge.dll");
    }
}
