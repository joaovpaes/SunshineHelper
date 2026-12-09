using BenchmarkDotNet.Attributes;
using SunshineHelper.Domain.Diagnostics;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Monitoring;

namespace SunshineHelper.Benchmarks;

/// <summary>
/// The Domain paths that run often: one controller reading (every ~4 ms during a session), one Sunshine log line,
/// and one app log line through the redactor. The names are the keys of benchmarks/baseline.json.
/// </summary>
[MemoryDiagnoser]
public class HotPathBenchmarks
{
    private ComboDetector _detector = null!;
    private string[] _sunshineLines = [];
    private string _appLine = "";
    private long _tick;

    [GlobalSetup]
    public void Setup()
    {
        _detector = new ComboDetector(
        [
            new ComboDefinition("overlay", GamepadButtons.Back | GamepadButtons.Start, TimeSpan.FromMilliseconds(500)),
            new ComboDefinition("close", GamepadButtons.LeftShoulder | GamepadButtons.RightShoulder | GamepadButtons.Start, TimeSpan.FromSeconds(3)),
        ]);
        _sunshineLines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "tv-hdr-session.log"));
        _appLine = "2026-12-09 10:00:00.123 [Info] session: client 192.168.0.10 (mac aa:bb:cc:dd:ee:ff) connected, user joao on PC-JOAO";
    }

    /// <summary>Idle controller: no button down. The common case, so it must not allocate.</summary>
    [Benchmark]
    public ComboTransition ComboStepIdle() =>
        _detector.Step(0, GamepadButtons.None, TimeSpan.FromTicks(++_tick));

    /// <summary>Full hold of the overlay combo, then release: the whole state machine.</summary>
    [Benchmark]
    public void ComboStepHoldAndRelease()
    {
        var t = TimeSpan.FromTicks(++_tick);
        _detector.Step(1, GamepadButtons.Back | GamepadButtons.Start, t);
        _detector.Step(1, GamepadButtons.Back | GamepadButtons.Start, t + TimeSpan.FromMilliseconds(600));
        _detector.Step(1, GamepadButtons.None, t + TimeSpan.FromMilliseconds(700));
    }

    [Benchmark]
    public int ParseSunshineLog()
    {
        int found = 0;
        foreach (string line in _sunshineLines)
        {
            if (SunshineLogLineParser.TryParse(line) is not null)
            {
                found++;
            }
        }

        return found;
    }

    [Benchmark]
    public string RedactLogLine() => LogRedactor.Redact(_appLine);
}
