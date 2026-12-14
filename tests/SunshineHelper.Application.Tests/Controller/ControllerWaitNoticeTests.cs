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
    public void Com_o_interruptor_desligado_nada_aparece_nem_le_o_controle()
    {
        _flags.On = false;
        var notice = Create();

        notice.StreamStarted();
        notice.Step(curtainUp: false);

        notice.IsWatching.ShouldBeFalse();
        notice.IsVisible.ShouldBeFalse();
        _reader.Reads.ShouldBe(0);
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
        _log.Lines.ShouldContain(l => l.Contains("recognized 11000 ms after the stream started", StringComparison.Ordinal));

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
    public void Some_sozinho_um_minuto_depois_de_aparecer()
    {
        var notice = Create();
        notice.StreamStarted();
        notice.Step(curtainUp: true);
        _time.AdvanceMilliseconds(10_000);
        notice.Step(curtainUp: false);

        _time.AdvanceMilliseconds(59_000);
        notice.Step(curtainUp: false);
        notice.IsVisible.ShouldBeTrue();

        _time.AdvanceMilliseconds(1_000);
        notice.Step(curtainUp: false);
        notice.IsVisible.ShouldBeFalse();
        notice.IsWatching.ShouldBeFalse();
        _log.Lines.ShouldContain(l => l.Contains("no controller", StringComparison.Ordinal) && l.Contains("hidden", StringComparison.Ordinal));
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
