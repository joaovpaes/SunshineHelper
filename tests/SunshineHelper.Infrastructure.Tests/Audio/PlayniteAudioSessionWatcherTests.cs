using Shouldly;
using SunshineHelper.Infrastructure.Audio;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Audio;

public class PlayniteAudioSessionWatcherTests
{
    [Fact]
    public async Task StartAndDisposeNeverThrowEvenWithoutSound()
    {
        var watcher = new PlayniteAudioSessionWatcher(() => { });

        int watched = await watcher.StartAsync();

        watched.ShouldBeGreaterThanOrEqualTo(0); // 0 on a machine without sound (CI runner).
        Should.NotThrow(watcher.Dispose);
        Should.NotThrow(watcher.Dispose); // Twice: the app may close it from two paths.
    }
}
