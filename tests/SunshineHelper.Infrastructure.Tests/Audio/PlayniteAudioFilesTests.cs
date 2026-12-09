using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Infrastructure.Audio;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Audio;

public sealed class PlayniteAudioFilesTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("sh-audio-").FullName;

    [Fact]
    public void TheNoteIsWrittenSeenAndDeleted()
    {
        var note = new FilePlayniteMuteNote(Path.Combine(_folder, "sub", "note.json"));

        note.Exists().ShouldBeFalse();
        note.Write();
        note.Exists().ShouldBeTrue();
        File.ReadAllText(Path.Combine(_folder, "sub", "note.json")).ShouldContain("\"schemaVersion\":1");
        note.Delete();
        note.Exists().ShouldBeFalse();
        note.Delete(); // Nothing there: no error.
    }

    [Fact]
    public async Task TheSignalFollowsTheGameFileByEvent()
    {
        string file = Path.Combine(_folder, "playnite-game.json");
        // Playnite opened before the game file was written: the file counts.
        var signal = new FilePlayniteGameSignal(file, () => [DateTimeOffset.UtcNow.AddHours(-1)]);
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
    public void AFileLeftByAPlayniteThatIsGoneMeansNoGameAndIsLoggedOnce()
    {
        // F-9 (D-MUDO-ARQUIVO-VELHO): the Playnite running now opened after the file was written.
        string file = Path.Combine(_folder, "playnite-game.json");
        File.WriteAllText(file, "{}");
        File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(-30));
        var log = new ListLog();
        var signal = new FilePlayniteGameSignal(file, () => [DateTimeOffset.UtcNow.AddMinutes(-1)], log);

        signal.GameIsOpen().ShouldBeFalse();
        signal.GameIsOpen().ShouldBeFalse();

        log.Lines.Count.ShouldBe(1);
        log.Lines[0].ShouldContain("left over");
        File.Exists(file).ShouldBeTrue(); // Read-only: the app never deletes the extension's file.
    }

    [Fact]
    public void AFileWithNoPlayniteRunningMeansNoGame()
    {
        string file = Path.Combine(_folder, "playnite-game.json");
        File.WriteAllText(file, "{}");

        new FilePlayniteGameSignal(file, () => []).GameIsOpen().ShouldBeFalse();
    }

    [Fact]
    public void TheRealPlayniteLookupNeverThrows()
    {
        Should.NotThrow(() => FilePlayniteGameSignal.RunningPlayniteStartTimes());
    }

    [Fact]
    public void TheMixerReadsWithoutChangingAnything()
    {
        // Smoke test of the Core Audio calls: on a machine with no Playnite playing, there is no session.
        // It must never throw, whatever the audio devices are.
        var mixer = new WindowsPlayniteMixer();

        Should.NotThrow(() => mixer.Read());
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private sealed class ListLog : IDiagnosticLog
    {
        public List<string> Lines { get; } = [];

        public void Write(DiagnosticLevel level, string area, string message) => Lines.Add(message);
    }
}
