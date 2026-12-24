using System.Security.AccessControl;
using System.Security.Principal;
using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Infrastructure.Launcher;
using SunshineHelper.Infrastructure.Playnite;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Playnite;

/// <summary>The file the Playnite extension leaves on the disk, and the two questions the app asks of it
/// (docs/adr/0069-um-so-dono-do-estado-da-sessao.md, rule 5).</summary>
public sealed class FilePlayniteGameReaderTests : IDisposable
{
    private const string Delta =
        """{"schemaVersion":2,"name":"Delta","processId":200,"installDirectory":"C:\\Games\\Delta","startedAt":"2026-12-23T14:51:00Z","source":"Steam"}""";

    private static readonly DateTimeOffset _written = new(2026, 12, 23, 14, 51, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset _before = _written.AddMinutes(-10);
    private static readonly DateTimeOffset _after = _written.AddMinutes(5);
    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(10);

    private readonly string _folder = Directory.CreateTempSubdirectory("sh-game-").FullName;
    private readonly ListLog _log = new();

    private string GameFile => Path.Combine(_folder, PlayniteGameRecord.FileName);

    [Fact]
    public void Without_a_file_there_is_no_game()
    {
        FilePlayniteGameReader reader = WithPlayniteSince(_before);

        reader.GameIsOpen().ShouldBeFalse();
        reader.GameThatMayBeOpen().ShouldBeNull();
    }

    [Fact]
    public void Without_the_folder_there_is_no_game_either()
    {
        var reader = new FilePlayniteGameReader(_log, Path.Combine(_folder, "none", PlayniteGameRecord.FileName), () => [_before]);

        reader.GameIsOpen().ShouldBeFalse();
        reader.GameThatMayBeOpen().ShouldBeNull();
        Directory.Exists(Path.Combine(_folder, "none")).ShouldBeFalse("asking makes no folder");
    }

    [Fact]
    public void A_game_open_in_the_Playnite_that_runs_is_the_answer_to_both()
    {
        LeaveFile(Delta);
        FilePlayniteGameReader reader = WithPlayniteSince(_before);

        reader.GameIsOpen().ShouldBeTrue();
        reader.GameThatMayBeOpen().ShouldBe(new PlayniteGameRecord("Delta", 200, @"C:\Games\Delta", _written, "Steam"));
        _log.Lines.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_file_left_behind_is_no_open_game_and_still_says_which_one_may_be(bool anotherPlaynite)
    {
        // "Quit" in Moonlight: Sunshine can bring Playnite down before the app chooses the game (ADR 0016, addendum 9).
        LeaveFile(Delta);
        FilePlayniteGameReader reader = anotherPlaynite ? WithPlayniteSince(_after) : WithPlayniteSince();

        reader.GameIsOpen().ShouldBeFalse();
        reader.GameThatMayBeOpen().ShouldNotBeNull().Name.ShouldBe("Delta");
    }

    [Fact]
    public void A_game_whose_Playnite_goes_away_stops_counting_as_open_and_that_is_told()
    {
        LeaveFile(Delta);
        List<DateTimeOffset> playnites = [_before];
        var reader = new FilePlayniteGameReader(_log, GameFile, () => playnites);
        reader.GameIsOpen().ShouldBeTrue();
        _log.Lines.ShouldBeEmpty();

        playnites.Clear();

        reader.GameIsOpen().ShouldBeFalse();
        _log.Lines.Count.ShouldBe(1);
    }

    [Fact]
    public void Which_game_it_may_be_does_not_take_a_walk_through_the_programs()
    {
        LeaveFile(Delta);
        var reader = new FilePlayniteGameReader(_log, GameFile, () => throw new NotSupportedException("the process list"));

        reader.GameThatMayBeOpen().ShouldNotBeNull().Name.ShouldBe("Delta");
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ broken")]
    [InlineData("""{"schemaVersion":3,"name":"Delta"}""")]
    [InlineData("""{"schemaVersion":2,"processId":200}""")]
    public void A_file_nobody_understands_is_an_open_game_that_nobody_knows(string text)
    {
        LeaveFile(text);
        FilePlayniteGameReader reader = WithPlayniteSince(_before);

        reader.GameIsOpen().ShouldBeTrue();
        reader.GameThatMayBeOpen().ShouldBeNull();
    }

    [Theory]
    [InlineData(PlayniteGameRecord.MaxBytes, true)]
    [InlineData(PlayniteGameRecord.MaxBytes + 1, false)]
    public void A_file_bigger_than_the_extension_writes_says_nothing(int bytes, bool understood)
    {
        LeaveFile(Delta.PadRight(bytes));

        (WithPlayniteSince(_before).GameThatMayBeOpen() is not null).ShouldBe(understood);
    }

    [Fact]
    public void A_huge_file_is_not_brought_into_memory()
    {
        using (FileStream huge = File.Create(GameFile))
        {
            huge.SetLength(20_000_000);
        }

        FilePlayniteGameReader reader = WithPlayniteSince(_before);
        long before = GC.GetAllocatedBytesForCurrentThread();
        reader.GameThatMayBeOpen().ShouldBeNull();

        (GC.GetAllocatedBytesForCurrentThread() - before).ShouldBeLessThan(1_000_000);
    }

    [Fact]
    public void A_file_locked_by_another_program_does_not_say_which_game_and_does_not_fail()
    {
        LeaveFile(Delta);
        FilePlayniteGameReader reader = WithPlayniteSince(_before);

        using (new FileStream(GameFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            reader.GameIsOpen().ShouldBeTrue();
            reader.GameThatMayBeOpen().ShouldBeNull();
        }

        reader.GameThatMayBeOpen().ShouldNotBeNull();
    }

    [Fact]
    public void A_file_this_user_may_not_read_does_not_say_which_game_and_does_not_fail()
    {
        LeaveFile(Delta);
        var file = new FileInfo(GameFile);
        FileSecurity security = file.GetAccessControl();
        security.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.ReadData, AccessControlType.Deny));
        file.SetAccessControl(security);
        FilePlayniteGameReader reader = WithPlayniteSince(_before);

        reader.GameIsOpen().ShouldBeTrue();
        reader.GameThatMayBeOpen().ShouldBeNull();
    }

    [Theory]
    [InlineData(FileAccess.Write, FileOptions.None)]
    [InlineData(FileAccess.Read, FileOptions.DeleteOnClose)]
    public void Reading_fits_in_with_the_extension_that_writes_or_deletes(FileAccess access, FileOptions options)
    {
        // Windows would refuse one of the two if the app did not allow the other to write and to delete meanwhile.
        LeaveFile(Delta);
        using var extension = new FileStream(GameFile, FileMode.Open, access, FileShare.ReadWrite | FileShare.Delete, 1, options);

        WithPlayniteSince(_before).GameThatMayBeOpen().ShouldNotBeNull();
    }

    [Fact]
    public void Asking_changes_nothing_on_the_disk()
    {
        LeaveFile(Delta);
        FilePlayniteGameReader reader = WithPlayniteSince();

        reader.GameIsOpen();
        reader.GameThatMayBeOpen();

        File.ReadAllText(GameFile).ShouldBe(Delta);
        File.GetLastWriteTimeUtc(GameFile).ShouldBe(_written.UtcDateTime);
        Directory.GetFileSystemEntries(_folder).ShouldBe([GameFile]);
    }

    [Fact]
    public void Each_file_left_behind_is_told_once()
    {
        const string line = "Info audio#5006 playnite-game.json is left over from a Playnite that is no longer running: no game counted as open";
        LeaveFile(Delta);
        FilePlayniteGameReader reader = WithPlayniteSince(_after);

        reader.GameIsOpen();
        reader.GameIsOpen();
        reader.GameThatMayBeOpen();
        _log.Lines.ShouldBe([line]);

        File.SetLastWriteTimeUtc(GameFile, _written.AddMinutes(1).UtcDateTime);
        reader.GameIsOpen();
        reader.GameIsOpen();
        _log.Lines.ShouldBe([line, line]);
    }

    [Fact]
    public async Task A_file_left_behind_is_told_once_when_many_ask_at_the_same_moment()
    {
        // One reader for the whole app: the music, the controller, the curtain and the overlay ask from their own threads.
        const int asking = 8;
        const int files = 200;
        LeaveFile(Delta);
        int file = 0;
        using var everyoneLooked = new Barrier(asking, _ => File.SetLastWriteTimeUtc(GameFile, _written.AddMinutes(++file).UtcDateTime));
        var reader = new FilePlayniteGameReader(_log, GameFile, () =>
            everyoneLooked.SignalAndWait(_patience) ? [] : throw new TimeoutException("someone did not look at the file"));

        await Task.WhenAll(Enumerable.Range(0, asking).Select(_ => Task.Factory.StartNew(
            () =>
            {
                for (int i = 0; i < files; i++)
                {
                    reader.GameIsOpen();
                }
            },
            TestContext.Current.CancellationToken,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default)));

        _log.Lines.Count.ShouldBe(files);
    }

    [Fact]
    public async Task The_way_the_extension_writes_is_heard_each_time()
    {
        // BridgeFiles, in the extension: a temporary file moved into place, replaced by the one of the next game, deleted at the end.
        string temporary = GameFile + ".tmp";
        FilePlayniteGameReader reader = WithPlayniteSince(_before);
        using var seen = new SemaphoreSlim(0);
        using IDisposable watch = reader.Watch(() => seen.Release());

        await File.WriteAllTextAsync(temporary, Delta, TestContext.Current.CancellationToken);
        File.Move(temporary, GameFile);
        await HeardAsync(seen);
        reader.GameThatMayBeOpen().ShouldNotBeNull().Name.ShouldBe("Delta");

        await File.WriteAllTextAsync(temporary, Delta.Replace("Delta", "Echo", StringComparison.Ordinal), TestContext.Current.CancellationToken);
        File.Replace(temporary, GameFile, destinationBackupFileName: null);
        await HeardAsync(seen);
        reader.GameThatMayBeOpen().ShouldNotBeNull().Name.ShouldBe("Echo");

        File.Delete(GameFile);
        await HeardAsync(seen);
        reader.GameIsOpen().ShouldBeFalse();
    }

    [Fact]
    public async Task Brought_from_elsewhere_or_written_in_place_it_is_heard_too()
    {
        // Windows tells each of these in its own way: "created" and "changed".
        string elsewhere = Path.Combine(Directory.CreateDirectory(Path.Combine(_folder, "elsewhere")).FullName, "file");
        await File.WriteAllTextAsync(elsewhere, Delta, TestContext.Current.CancellationToken);
        using var seen = new SemaphoreSlim(0);
        using IDisposable watch = WithPlayniteSince(_before).Watch(() => seen.Release());

        File.Move(elsewhere, GameFile);
        await HeardAsync(seen);

        await File.AppendAllTextAsync(GameFile, " ", TestContext.Current.CancellationToken);
        await HeardAsync(seen);
    }

    [Fact]
    public async Task Whoever_watches_hears_on_its_own()
    {
        FilePlayniteGameReader reader = WithPlayniteSince(_before);
        using var music = new SemaphoreSlim(0);
        using var controller = new SemaphoreSlim(0);
        using var gone = new SemaphoreSlim(0);
        using IDisposable first = reader.Watch(() => music.Release());
        using IDisposable second = reader.Watch(() => controller.Release());
        reader.Watch(() => gone.Release()).Dispose();

        LeaveFile(Delta);

        (await music.WaitAsync(_patience, TestContext.Current.CancellationToken)).ShouldBeTrue();
        (await controller.WaitAsync(_patience, TestContext.Current.CancellationToken)).ShouldBeTrue();
        gone.CurrentCount.ShouldBe(0);
    }

    [Fact]
    public async Task The_other_files_of_the_folder_are_not_heard()
    {
        // The settings, the snapshot and the log live beside it, and the log is written all the time (P13).
        using var seen = new SemaphoreSlim(0);
        using IDisposable watch = WithPlayniteSince(_before).Watch(() => seen.Release());

        await File.WriteAllTextAsync(Path.Combine(_folder, "app.log"), "a line", TestContext.Current.CancellationToken);

        (await seen.WaitAsync(TimeSpan.FromMilliseconds(300), TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact]
    public async Task Watching_makes_the_folder_of_a_new_PC()
    {
        string folder = Path.Combine(_folder, "new");
        string file = Path.Combine(folder, PlayniteGameRecord.FileName);
        using var seen = new SemaphoreSlim(0);
        using IDisposable watch = new FilePlayniteGameReader(_log, file, () => [_before]).Watch(() => seen.Release());

        await File.WriteAllTextAsync(file, Delta, TestContext.Current.CancellationToken);

        (await seen.WaitAsync(_patience, TestContext.Current.CancellationToken)).ShouldBeTrue();
    }

    [Fact]
    public void By_default_it_is_the_file_the_extension_writes_and_the_gate_reads()
    {
        string expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SunshineHelper", "playnite-game.json");

        FilePlayniteGameReader.DefaultPath().ShouldBe(expected);
        WindowsPlayniteRestartProbe.DefaultGameRecordPath.ShouldBe(expected);
    }

    [Fact]
    public async Task TheSignalFollowsTheGameFileByEvent()
    {
        string file = Path.Combine(_folder, "playnite-game.json");
        // Playnite opened before the game file was written: the file counts.
        var signal = new FilePlayniteGameReader(_log, file, () => [DateTimeOffset.UtcNow.AddHours(-1)]);
        using var seen = new SemaphoreSlim(0);
        using IDisposable watch = signal.Watch(() => seen.Release());

        signal.GameIsOpen().ShouldBeFalse();
        await File.WriteAllTextAsync(file, "{}", TestContext.Current.CancellationToken);
        (await seen.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).ShouldBeTrue();
        signal.GameIsOpen().ShouldBeTrue();

        while (seen.CurrentCount > 0)
        {
            await seen.WaitAsync(TestContext.Current.CancellationToken);
        }

        File.Delete(file);
        (await seen.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).ShouldBeTrue();
        signal.GameIsOpen().ShouldBeFalse();
    }

    [Fact]
    public void TheRealPlayniteLookupNeverThrows()
    {
        Should.NotThrow(() => FilePlayniteGameReader.RunningPlayniteStartTimes());
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private void LeaveFile(string text)
    {
        File.WriteAllText(GameFile, text);
        File.SetLastWriteTimeUtc(GameFile, _written.UtcDateTime);
    }

    /// <summary>Waits for a notice, and then for the others of the same change: Windows can send several.</summary>
    private static async Task HeardAsync(SemaphoreSlim seen)
    {
        (await seen.WaitAsync(_patience, TestContext.Current.CancellationToken)).ShouldBeTrue();
        while (await seen.WaitAsync(TimeSpan.FromMilliseconds(100), TestContext.Current.CancellationToken))
        {
        }
    }

    /// <summary>The reader, with the hour each Playnite that runs was opened.</summary>
    private FilePlayniteGameReader WithPlayniteSince(params DateTimeOffset[] openedAt) => new(_log, GameFile, () => openedAt);

    private sealed class ListLog : IDiagnosticLog
    {
        private readonly Lock _gate = new();

        public List<string> Lines { get; } = [];

        public void Write(DiagnosticLevel level, string area, string message) => throw new NotSupportedException("a line without its code");

        public void Write(DiagnosticLevel level, string area, DiagnosticEvent logEvent, string message)
        {
            lock (_gate)
            {
                Lines.Add($"{level} {area}#{logEvent.Id} {message}");
            }
        }
    }
}
