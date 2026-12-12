using System;
using System.IO;
using Shouldly;
using Xunit;

namespace SunshineHelper.PlayniteBridge.Tests;

/// <summary>E12c: during a stream session the extension sets Playnite's session options (ADR 0034 table) and puts the
/// person's values back at the end, through a backup file, because Playnite saves its settings on exit before telling
/// the extensions (ADR 0035, addendum E12c).</summary>
public sealed class SessionKeeperTests : IDisposable
{
    private static readonly SessionValues _person = new(minimizeAfterGameStartup: true, afterGameClose: 2, shutdownClients: true);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-session-" + Guid.NewGuid().ToString("N"));
    private readonly FakeSettings _settings = new() { Values = _person };

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private string SessionFile => Path.Combine(_folder, BridgeFiles.SessionFileName);

    private string BackupFile => Path.Combine(_folder, BridgeFiles.SessionBackupFileName);

    private SessionKeeper NewKeeper() => new(new BridgeFiles(_folder), _settings);

    private void StartSession()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(SessionFile, "{\"schemaVersion\":1}");
    }

    [Fact]
    public void Without_a_session_nothing_is_read_or_changed()
    {
        NewKeeper().Sync().ShouldBe(SessionSync.None);

        _settings.Writes.ShouldBe(0);
        _settings.Values.ShouldBe(_person);
        File.Exists(BackupFile).ShouldBeFalse();
    }

    [Fact]
    public void A_session_saves_the_persons_values_then_applies_the_session_values()
    {
        StartSession();

        NewKeeper().Sync().ShouldBe(SessionSync.Applied);

        _settings.Values.ShouldBe(SessionValues.ForSession);
        _settings.MusicMuted.ShouldBeTrue();
        SessionBackupJson.TryParse(File.ReadAllText(BackupFile)).ShouldBe(_person);
    }

    [Fact]
    public void Session_values_are_the_adr_table()
    {
        SessionValues.ForSession.MinimizeAfterGameStartup.ShouldBeFalse();
        SessionValues.ForSession.AfterGameClose.ShouldBe(1); // Restore
        SessionValues.ForSession.ShutdownClients.ShouldBeFalse();
    }

    [Fact]
    public void Applying_twice_keeps_the_first_backup()
    {
        StartSession();
        SessionKeeper keeper = NewKeeper();
        keeper.Sync();

        keeper.Sync().ShouldBe(SessionSync.Applied);

        SessionBackupJson.TryParse(File.ReadAllText(BackupFile)).ShouldBe(_person);
        _settings.Writes.ShouldBe(1); // Already in place: not written again.
    }

    [Fact]
    public void Playnite_reopened_in_the_session_keeps_the_original_backup()
    {
        // Playnite saved the session values on exit; the backup from before is the truth.
        StartSession();
        NewKeeper().Sync();
        _settings.Values = SessionValues.ForSession;

        NewKeeper().Sync().ShouldBe(SessionSync.Applied);

        SessionBackupJson.TryParse(File.ReadAllText(BackupFile)).ShouldBe(_person);
    }

    [Fact]
    public void The_end_of_the_session_puts_the_persons_values_back_and_drops_the_backup()
    {
        StartSession();
        SessionKeeper keeper = NewKeeper();
        keeper.Sync();
        File.Delete(SessionFile);

        keeper.Sync().ShouldBe(SessionSync.Reverted);

        _settings.Values.ShouldBe(_person);
        _settings.MusicMuted.ShouldBeFalse();
        File.Exists(BackupFile).ShouldBeFalse();
    }

    [Fact]
    public void Playnite_opened_after_the_session_ended_restores_from_the_backup()
    {
        // Playnite closed during the session (saving the session values) and the app ended the session meanwhile.
        StartSession();
        NewKeeper().Sync();
        File.Delete(SessionFile);
        _settings.Values = SessionValues.ForSession;

        NewKeeper().Sync().ShouldBe(SessionSync.Reverted);

        _settings.Values.ShouldBe(_person);
    }

    [Fact]
    public void A_value_the_person_changed_during_the_session_is_kept()
    {
        StartSession();
        SessionKeeper keeper = NewKeeper();
        keeper.Sync();
        _settings.Values = new SessionValues(minimizeAfterGameStartup: false, afterGameClose: 0, shutdownClients: false);
        File.Delete(SessionFile);

        keeper.Sync();

        _settings.Values.ShouldBe(new SessionValues(minimizeAfterGameStartup: true, afterGameClose: 0, shutdownClients: true));
    }

    [Fact]
    public void Music_muted_by_playnite_for_a_game_is_left_to_playnite_at_the_end()
    {
        StartSession();
        SessionKeeper keeper = NewKeeper();
        keeper.Sync();
        File.Delete(SessionFile);

        keeper.Sync(gameRunning: true);

        _settings.MusicMuted.ShouldBeTrue(); // Playnite unmutes when the game stops.
    }

    [Fact]
    public void Music_the_extension_did_not_mute_is_not_unmuted()
    {
        StartSession();
        NewKeeper().Sync();
        File.Delete(SessionFile);
        _settings.MusicMuted = true; // Playnite reopened: this mute is not the extension's.

        NewKeeper().Sync();

        _settings.MusicMuted.ShouldBeTrue();
    }

    [Fact]
    public void Music_is_muted_again_after_a_game_stops_in_the_session()
    {
        StartSession();
        SessionKeeper keeper = NewKeeper();
        keeper.Sync();
        _settings.MusicMuted = false; // Playnite unmutes on game stop, before telling the extensions.

        keeper.Sync();

        _settings.MusicMuted.ShouldBeTrue();
    }

    [Fact]
    public void Unreadable_settings_change_nothing()
    {
        StartSession();
        _settings.Readable = false;

        NewKeeper().Sync().ShouldBe(SessionSync.Unavailable);

        _settings.Writes.ShouldBe(0);
        _settings.MusicMuted.ShouldBeFalse();
        File.Exists(BackupFile).ShouldBeFalse();
    }

    [Fact]
    public void Without_a_backup_on_disk_nothing_is_changed()
    {
        StartSession();
        Directory.CreateDirectory(BackupFile); // A folder in the way: the backup cannot be written.

        NewKeeper().Sync().ShouldBe(SessionSync.Failed);

        _settings.Writes.ShouldBe(0);
        _settings.MusicMuted.ShouldBeFalse();
    }

    [Fact]
    public void Unreadable_settings_at_the_end_keep_the_backup_for_later()
    {
        StartSession();
        SessionKeeper keeper = NewKeeper();
        keeper.Sync();
        File.Delete(SessionFile);
        _settings.Readable = false;

        keeper.Sync().ShouldBe(SessionSync.Unavailable);

        File.Exists(BackupFile).ShouldBeTrue();
    }

    [Fact]
    public void A_damaged_backup_is_never_applied()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(BackupFile, "{\"schemaVersion\":1,\"afterGameClose\":");

        NewKeeper().Sync().ShouldBe(SessionSync.None);

        _settings.Writes.ShouldBe(0);
        File.Exists(BackupFile).ShouldBeFalse();
    }

    [Theory]
    [InlineData(true, 0, false)]
    [InlineData(false, 3, true)]
    public void The_backup_survives_the_round_trip(bool minimize, int afterClose, bool shutdown)
    {
        SessionValues values = new(minimize, afterClose, shutdown);

        SessionBackupJson.TryParse(SessionBackupJson.Write(values)).ShouldBe(values);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("{\"schemaVersion\":2,\"minimizeAfterGameStartup\":true,\"afterGameClose\":1,\"shutdownClients\":false}")]
    [InlineData("{\"schemaVersion\":1,\"minimizeAfterGameStartup\":true,\"afterGameClose\":9,\"shutdownClients\":false}")]
    public void Unknown_backups_are_rejected(string text) => SessionBackupJson.TryParse(text).ShouldBeNull();

    private sealed class FakeSettings : IPlayniteSessionSettings
    {
        public SessionValues Values { get; set; }

        public bool Readable { get; set; } = true;

        public int Writes { get; private set; }

        public bool MusicMuted { get; set; }

        public bool TryRead(out SessionValues values)
        {
            values = Values;
            return Readable;
        }

        public bool TryWrite(SessionValues values)
        {
            if (!Readable)
            {
                return false;
            }

            Values = values;
            Writes++;
            return true;
        }
    }
}
