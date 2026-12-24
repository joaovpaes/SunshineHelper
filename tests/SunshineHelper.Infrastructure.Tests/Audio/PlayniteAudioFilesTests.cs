using Shouldly;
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
    public void TheMixerReadsWithoutChangingAnything()
    {
        // Smoke test of the Core Audio calls: on a machine with no Playnite playing, there is no session.
        // It must never throw, whatever the audio devices are.
        var mixer = new WindowsPlayniteMixer();

        Should.NotThrow(() => mixer.Read());
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);
}
