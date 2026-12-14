using System.Collections.Concurrent;
using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.Display;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Display;

/// <summary>
/// The late readback a few seconds after a resolution change (D-HDR-RES, F-3), against a fake
/// display. D-TELA-CONFERENCIA-ANTIGA: the readback of an older change must never undo a newer
/// request that found the display already in the right mode.
/// </summary>
public class DisplayLateCheckTests
{
    private static readonly TimeSpan _shortDelay = TimeSpan.FromMilliseconds(50);
    private static readonly DisplayMode _native = new(2560, 1440, 180);

    [Fact]
    public async Task Conferencia_tardia_reaplica_quando_o_windows_volta_sozinho_ao_modo_anterior()
    {
        var display = new FakeDisplay(_native);
        var log = new ListLog();
        var module = new PrimaryDisplayModule(log, display, _shortDelay);

        await module.ApplyAsync(Wants(3840, 2160), TestContext.Current.CancellationToken);
        display.Current = _native; // Windows puts the saved mode back after the HDR re-train

        await log.WaitForLateChecksAsync(2);

        display.Changes.ShouldBe(["3840x2160", "3840x2160"]);
        display.Current.Width.ShouldBe(3840);
    }

    [Fact]
    public async Task Conferencia_antiga_nao_desfaz_um_pedido_novo_que_achou_a_tela_no_modo_certo()
    {
        var display = new FakeDisplay(_native);
        var log = new ListLog();
        var module = new PrimaryDisplayModule(log, display, _shortDelay);
        var ct = TestContext.Current.CancellationToken;

        // Xbox profile: 3840x2160, checked again a moment later.
        await module.ApplyAsync(Wants(3840, 2160), ct);

        // Before that check, the Tablet profile: turning HDR off already put the display back
        // to 2560x1440, so the request finds nothing to send.
        display.Current = _native;
        await module.ApplyAsync(Wants(2560, 1440), ct);

        await log.WaitForLateChecksAsync(1);

        display.Changes.ShouldBe(["3840x2160"]);
        display.Current.ShouldBe(_native);
        log.Lines.ShouldNotContain(line => line.Contains("SOMETHING CHANGED IT", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Conferencia_antiga_nao_age_quando_o_hdr_de_uma_troca_nova_ja_mudou_a_tela()
    {
        var display = new FakeDisplay(_native);
        var log = new ListLog();
        var turns = new DisplayChangeTurns();
        var module = new PrimaryDisplayModule(log, display, _shortDelay, turns);

        // Xbox profile: 3840x2160, checked again a moment later.
        await module.ApplyAsync(Wants(3840, 2160), TestContext.Current.CancellationToken);

        // The Tablet profile starts: HDR goes off (the display falls back to its saved mode)
        // and the resolution request is still waiting for the screen to settle when the
        // check wakes up.
        turns.Next();
        display.Current = _native;

        await log.WaitForLateChecksAsync(1);

        display.Changes.ShouldBe(["3840x2160"]);
        display.Current.ShouldBe(_native);
    }

    [Fact]
    public async Task Pedido_novo_da_mesma_resolucao_mantem_a_conferencia_contra_o_windows_desfazer()
    {
        var display = new FakeDisplay(_native);
        var log = new ListLog();
        var module = new PrimaryDisplayModule(log, display, _shortDelay);
        var ct = TestContext.Current.CancellationToken;

        await module.ApplyAsync(Wants(3840, 2160), ct);
        await module.ApplyAsync(Wants(3840, 2160), ct); // only the FPS cap changed
        display.Current = _native; // then Windows puts the saved mode back

        await log.WaitForLateChecksAsync(2);

        display.Changes.ShouldBe(["3840x2160", "3840x2160"]);
        display.Current.Width.ShouldBe(3840);
    }

    [Fact]
    public async Task Conferencia_tardia_nao_mexe_depois_que_a_sessao_devolveu_a_tela()
    {
        var display = new FakeDisplay(_native);
        var log = new ListLog();
        var module = new PrimaryDisplayModule(log, display, _shortDelay);
        var ct = TestContext.Current.CancellationToken;
        var before = await module.CaptureAsync(ct);

        await module.ApplyAsync(Wants(3840, 2160), ct);
        await module.RevertAsync(before, ct);

        await log.WaitForLateChecksAsync(1);

        display.Changes.ShouldBe(["3840x2160", "2560x1440"]);
        display.Current.ShouldBe(_native);
    }

    private static DesiredEnvironment Wants(int width, int height) => new() { Resolution = new Resolution(width, height) };

    private sealed class FakeDisplay(DisplayMode initial) : IDisplayModeAccess
    {
        private readonly Lock _gate = new();
        private DisplayMode _current = initial;

        public ConcurrentQueue<string> Changes { get; } = new();

        public DisplayMode Current
        {
            get { lock (_gate) { return _current; } }
            set { lock (_gate) { _current = value; } }
        }

        public DisplayMode ReadCurrent() => Current;

        public ApplyOutcome Change(int width, int height, int refreshRateHz)
        {
            Changes.Enqueue($"{width}x{height}");
            Current = new DisplayMode(width, height, refreshRateHz);
            return ApplyOutcome.Changed();
        }
    }

    private sealed class ListLog : IDiagnosticLog
    {
        public ConcurrentQueue<string> Lines { get; } = new();

        public void Write(DiagnosticLevel level, string area, string message) => Lines.Enqueue(message);

        /// <summary>Waits until this many late readbacks were logged, then a little longer
        /// so a wrongly scheduled one would have shown up too.</summary>
        public async Task WaitForLateChecksAsync(int count)
        {
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (Lines.Count(line => line.Contains("after the change", StringComparison.Ordinal)) < count)
            {
                DateTime.UtcNow.ShouldBeLessThan(deadline, "the late readback never ran");
                await Task.Delay(10);
            }

            await Task.Delay(_shortDelay * 3);
        }
    }
}
