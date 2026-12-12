using System;
using System.IO;
using Shouldly;
using SunshineHelper.Application.Playnite;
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
    public void The_file_has_no_byte_order_mark_and_the_script_schema()
    {
        NewBridge().GameStarted("JR2", -5, null, null);

        byte[] bytes = File.ReadAllBytes(GameFile);
        bytes[0].ShouldBe((byte)'{');
        string text = File.ReadAllText(GameFile);
        text.ShouldStartWith("{\"schemaVersion\":1,");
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
    public void The_manifest_is_a_csharp_plugin_with_the_installer_id()
    {
        string manifest = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "extension.yaml"));

        manifest.ShouldContain("Id: " + PlayniteExtensionService.ExtensionId);
        manifest.ShouldContain("Type: GenericPlugin");
        manifest.ShouldContain("Module: SunshineHelper.PlayniteBridge.dll");
    }
}
