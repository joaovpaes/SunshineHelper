using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

/// <summary>I33: the "waiting for the controller" notice at the start of a stream (addendum I33 of
/// docs/adr/0015-overlay-pelo-controle.md).</summary>
public class ControllerWaitNoticeTests
{
    private readonly ScriptedGamepadReader _reader = new();
    private readonly ManualTimeProvider _time = new();
    private readonly FakeFlags _flags = new() { On = true };
    private readonly ListLog _log = new();

    private ControllerWaitNotice Create() => new(_reader, _flags, _time, _log);

    [Fact]
    public void Com_o_interruptor_desligado_nada_aparece_mas_o_log_mede_o_controle()
    {
        _flags.On = false;
        var notice = Create();

        notice.StreamStarted();
        notice.Step(curtainUp: false);
        notice.IsVisible.ShouldBeFalse();
        notice.IsWatching.ShouldBeTrue();

        _time.AdvanceMilliseconds(9_000);
        _reader.Connect(3, GamepadButtons.None);
        notice.Step(curtainUp: false);

        notice.IsVisible.ShouldBeFalse();
        notice.IsWatching.ShouldBeFalse();
        _log.Lines.ShouldContain("controller wait: stream started: watching for a controller (card off)");
        _log.Lines.ShouldContain("controller wait: controller recognized on slot 3, 9000 ms after the stream started; card off");
    }

    [Fact]
    public void O_log_conta_a_cortina_o_cartao_e_o_icone_com_os_tempos()
    {
        var notice = Create();
        notice.StreamStarted();
        notice.Step(curtainUp: true);
        _time.AdvanceMilliseconds(5_000);
        notice.Step(curtainUp: false);
        _time.AdvanceMilliseconds(30_000);
        notice.Step(curtainUp: false);
        _time.AdvanceMilliseconds(2_000);
        _reader.Connect(0, GamepadButtons.None);
        notice.Step(curtainUp: false);

        _log.Lines.ShouldBe(
        [
            "controller wait: stream started: watching for a controller (card on)",
            "controller wait: the curtain is up 0 ms after the stream started: the card waits for it",
            "controller wait: the curtain left 5000 ms after the stream started",
            "controller wait: card shown: no controller 5000 ms after the stream started",
            "controller wait: no controller 30 s after the card showed (35000 ms after the stream started): the card gave way to the disconnected icon",
            "controller wait: controller recognized on slot 0, 37000 ms after the stream started; icon hidden, 32000 ms after the card showed",
        ]);
    }

    [Fact]
    public void O_log_diz_quando_a_transmissao_acaba_sem_controle()
    {
        var notice = Create();
        notice.StreamStarted();
        notice.Step(curtainUp: false);
        _time.AdvanceMilliseconds(12_000);

        notice.StreamEnded();

        _log.Lines[^1].ShouldBe("controller wait: the stream ended 12000 ms after it started with no controller recognized (card on screen)");
    }

    [Fact]
    public void Sem_controle_e_sem_cortina_aparece_no_primeiro_passo()
    {
        var notice = Create();

        notice.StreamStarted();
        notice.Step(curtainUp: false);

        notice.IsVisible.ShouldBeTrue();
        notice.IsWatching.ShouldBeTrue();
        _log.Lines.ShouldContain(l => l.Contains("shown", StringComparison.Ordinal));
    }

    [Fact]
    public void Controle_reconhecido_esconde_o_aviso_para_de_ler_e_diz_quanto_demorou()
    {
        var notice = Create();
        notice.StreamStarted();
        notice.Step(curtainUp: false);

        _time.AdvanceMilliseconds(11_000);
        _reader.Connect(0, GamepadButtons.None);
        notice.Step(curtainUp: false);

        notice.IsVisible.ShouldBeFalse();
        notice.IsWatching.ShouldBeFalse();
        _log.Lines.ShouldContain(l => l.Contains("recognized on slot 0, 11000 ms after the stream started", StringComparison.Ordinal));

        int reads = _reader.Reads;
        notice.Step(curtainUp: false);
        _reader.Reads.ShouldBe(reads);
    }

    [Fact]
    public void Controle_ja_presente_no_comeco_nunca_mostra_o_aviso()
    {
        _reader.Connect(2, GamepadButtons.None);
        var notice = Create();

        notice.StreamStarted();
        notice.Step(curtainUp: false);

        notice.IsVisible.ShouldBeFalse();
        notice.IsWatching.ShouldBeFalse();
    }

    [Fact]
    public void Com_a_cortina_na_tela_espera_e_aparece_quando_ela_sai()
    {
        var notice = Create();
        notice.StreamStarted();

        notice.Step(curtainUp: true);
        notice.IsVisible.ShouldBeFalse();
        notice.IsWatching.ShouldBeTrue();

        _time.AdvanceMilliseconds(8_000);
        notice.Step(curtainUp: false);
        notice.IsVisible.ShouldBeTrue();
    }

    [Fact]
    public void Controle_reconhecido_durante_a_cortina_nunca_mostra_o_aviso()
    {
        var notice = Create();
        notice.StreamStarted();
        notice.Step(curtainUp: true);

        _reader.Connect(0, GamepadButtons.None);
        notice.Step(curtainUp: true);

        notice.IsWatching.ShouldBeFalse();
        notice.Step(curtainUp: false);
        notice.IsVisible.ShouldBeFalse();
    }

    [Fact]
    public void Trinta_segundos_depois_de_aparecer_o_cartao_vira_o_icone_de_controle_desconectado()
    {
        var notice = Create();
        notice.StreamStarted();
        notice.Step(curtainUp: true);
        _time.AdvanceMilliseconds(10_000);
        notice.Step(curtainUp: false);
        notice.Look.ShouldBe(ControllerWaitLook.Card);

        _time.AdvanceMilliseconds(29_000);
        notice.Step(curtainUp: false);
        notice.Look.ShouldBe(ControllerWaitLook.Card);

        _time.AdvanceMilliseconds(1_000);
        notice.Step(curtainUp: false);
        notice.Look.ShouldBe(ControllerWaitLook.Icon);
        notice.IsWatching.ShouldBeTrue();
        _log.Lines.ShouldContain(l => l.Contains("disconnected icon", StringComparison.Ordinal));
    }

    [Fact]
    public void O_icone_fica_ate_o_controle_ser_reconhecido()
    {
        var notice = Create();
        notice.StreamStarted();
        notice.Step(curtainUp: false);
        _time.AdvanceMilliseconds(30_000);
        notice.Step(curtainUp: false);

        _time.AdvanceMilliseconds(600_000);
        notice.Step(curtainUp: false);
        notice.Look.ShouldBe(ControllerWaitLook.Icon);

        _reader.Connect(1, GamepadButtons.None);
        notice.Step(curtainUp: false);
        notice.Look.ShouldBe(ControllerWaitLook.Hidden);
        notice.IsWatching.ShouldBeFalse();
    }

    [Fact]
    public void Fim_da_transmissao_tira_o_icone()
    {
        var notice = Create();
        notice.StreamStarted();
        notice.Step(curtainUp: false);
        _time.AdvanceMilliseconds(30_000);
        notice.Step(curtainUp: false);

        notice.StreamEnded();

        notice.Look.ShouldBe(ControllerWaitLook.Hidden);
        notice.IsWatching.ShouldBeFalse();
    }

    [Fact]
    public void Fim_da_transmissao_esconde_o_aviso()
    {
        var notice = Create();
        notice.StreamStarted();
        notice.Step(curtainUp: false);

        notice.StreamEnded();

        notice.IsVisible.ShouldBeFalse();
        notice.IsWatching.ShouldBeFalse();
    }

    [Fact]
    public void Retomada_arma_o_aviso_de_novo()
    {
        var notice = Create();
        notice.StreamStarted();
        _reader.Connect(0, GamepadButtons.None);
        notice.Step(curtainUp: false);
        notice.StreamEnded();

        _reader.Disconnect(0);
        notice.StreamStarted();
        notice.Step(curtainUp: false);

        notice.IsVisible.ShouldBeTrue();
    }

    [Fact]
    public void Usa_a_chave_do_catalogo_e_um_codigo_de_evento_do_controle()
    {
        var notice = Create();
        notice.StreamStarted();
        notice.Step(curtainUp: false);

        _flags.Asked.ShouldContain(FeatureCatalog.ControllerNoticeKey);
        DiagnosticEvents.ControllerWaitNotice.Id.ShouldBe(2108);
        _log.Events.ShouldContain(DiagnosticEvents.ControllerWaitNotice);
    }

    private sealed class FakeFlags : IFeatureFlags
    {
        public bool On { get; set; }

        public List<string> Asked { get; } = [];

        public bool IsEnabled(string key)
        {
            Asked.Add(key);
            return On;
        }
    }

    private sealed class ListLog : IDiagnosticLog
    {
        public List<string> Lines { get; } = [];

        public List<DiagnosticEvent> Events { get; } = [];

        public void Write(DiagnosticLevel level, string area, string message) => Lines.Add(message);

        public void Write(DiagnosticLevel level, string area, DiagnosticEvent logEvent, string message)
        {
            Events.Add(logEvent);
            Lines.Add(message);
        }
    }
}
