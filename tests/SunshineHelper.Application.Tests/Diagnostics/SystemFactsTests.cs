using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public class SystemFactsTests
{
    private static readonly DiagnosticWindow _window = new(new DateTime(2026, 12, 5, 10, 0, 0), new DateTime(2026, 12, 5, 12, 0, 0));

    [Fact]
    public async Task SystemSource_descreve_telas_gpu_controles_driver_e_versoes()
    {
        var facts = new FakeFacts
        {
            MonitorList =
            [
                new MonitorFacts("LG TV", true, 3840, 2160, 119.88, true, true),
                new MonitorFacts(string.Empty, false, 1920, 1080, 60, false, false),
                new MonitorFacts("Old", false, 1280, 720, 60, null, null),
            ],
            GpuList = [new GpuFacts("GPU X", "32.0.101.6000", "11-20-2026")],
            Driver = new DriverFacts(true, "1.22.0.0"),
        };

        var result = await new SystemSource(facts, new FakePads(0, 2), [new ProgramVersion("Sunshine", "2026.1"), new ProgramVersion("RTSS", null)])
            .CollectAsync(_window, CancellationToken.None);

        result.HasLog.ShouldBeFalse();
        result.Environment.ShouldBe(
        [
            "monitor 1 (main): LG TV · 3840x2160 at 119.88 Hz · HDR on",
            "monitor 2: (no name) · 1920x1080 at 60 Hz · HDR not supported",
            "monitor 3: Old · 1280x720 at 60 Hz · HDR unknown",
            "GPU: GPU X · driver 32.0.101 (build 6000) (11-20-2026)",
            "XInput controllers connected now: slots 0, 2",
            "ViGEmBus driver: installed, version 1.22.0 (build 0)",
            "Sunshine version: 2026.1",
            "RTSS version: not found",
        ]);
        result.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public async Task SystemSource_lista_os_programas_relevantes_no_estado()
    {
        var facts = new FakeFacts
        {
            ProcessList = [new ProcessFacts("sunshine", 10, true, false), new ProcessFacts("game", 20, false, true), new ProcessFacts("SunshineHelper", 30, false, false)],
        };

        var result = await new SystemSource(facts, new FakePads(), [], ownProcessId: 30).CollectAsync(_window, CancellationToken.None);

        result.State.ShouldBe(
        [
            "process: sunshine (PID 10) · administrator or system",
            "process: game (PID 20) · normal user · in front",
        ]);
        result.Environment.ShouldContain("XInput controllers connected now: none");
        result.Environment.ShouldContain("ViGEmBus driver: not installed");
        facts.AskedFor.ShouldContain("Playnite.FullscreenApp");
    }

    [Fact]
    public async Task SystemSource_avisa_o_que_nao_conseguiu_ler()
    {
        var facts = new FakeFacts { MonitorList = null, GpuList = null, Driver = null, ProcessList = null };

        var result = await new SystemSource(facts, new FakePads(), []).CollectAsync(_window, CancellationToken.None);

        result.Warnings.ShouldBe(["monitors could not be read", "GPU could not be read", "the ViGEmBus driver could not be read", "processes could not be read"]);
        result.State.ShouldBeEmpty();
    }

    [Fact]
    public void FocusLines_guarda_os_ultimos_resultados_de_foco()
    {
        DiagnosticEntry[] entries =
        [
            Entry("overlay", "opened"),
            .. Enumerable.Range(1, 6).Select(i => Entry("focus", "result " + i)),
            Entry("overlay", "open report: focus=ok; before='game'"),
            Entry("channel", "request received"),
        ];

        var lines = DiagnosticState.FocusLines(entries);

        lines.Count.ShouldBe(DiagnosticState.MaxFocusLines);
        lines[0].ShouldBe("focus 11:00:00: result 3");
        lines[^1].ShouldBe("focus 11:00:00: open report: focus=ok; before='game'");
    }

    private static DiagnosticEntry Entry(string area, string message) =>
        new(new DateTime(2026, 12, 5, 11, 0, 0), "app", EntryLevel.Info, area, message);

    private sealed class FakeFacts : ISystemFactsReader
    {
        public IReadOnlyList<MonitorFacts>? MonitorList { get; init; } = [];

        public IReadOnlyList<GpuFacts>? GpuList { get; init; } = [];

        public DriverFacts? Driver { get; init; } = new(false, null);

        public IReadOnlyList<ProcessFacts>? ProcessList { get; init; } = [];

        public IReadOnlyCollection<string> AskedFor { get; private set; } = [];

        public IReadOnlyList<MonitorFacts>? Monitors() => MonitorList;

        public IReadOnlyList<GpuFacts>? Gpus() => GpuList;

        public DriverFacts? VirtualGamepadDriver() => Driver;

        public IReadOnlyList<ProcessFacts>? Processes(IReadOnlyCollection<string> names)
        {
            AskedFor = names;
            return ProcessList;
        }
    }

    private sealed class FakePads(params int[] connected) : IGamepadReader
    {
        public GamepadSample Read(int index) => new(connected.Contains(index), GamepadButtons.None);
    }
}
