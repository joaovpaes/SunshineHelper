using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Monitoring;
using SunshineHelper.Application.Settings;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Monitoring;

public class VirtualGamepadCheckTests
{
    private const string Good = "gamepad_driver = vigembus\ngamepad = x360";

    private readonly FakeFiles _files = new() { Conf = Good };
    private readonly FakeFacts _facts = new() { Driver = new DriverFacts(true, "1.22.0") };
    private readonly ListLog _log = new();
    private int _notices;

    [Fact]
    public void Tudo_certo_registra_uma_linha_e_nao_avisa()
    {
        var check = NewCheck("C:/Sunshine/config/sunshine.log");

        check.Check();
        check.Check();

        check.Current.IsOk.ShouldBeTrue();
        _log.Events.ShouldBe([DiagnosticEvents.VirtualGamepadOk]);
        _notices.ShouldBe(0);
    }

    [Fact]
    public void Problema_avisa_uma_vez_so_e_o_log_traz_os_valores()
    {
        var check = NewCheck("C:/Sunshine/config/sunshine.log");
        _facts.Driver = new DriverFacts(false, null);

        check.Check();
        check.Check();

        check.Current.Problems.ShouldBe(VirtualGamepadProblems.DriverMissing);
        _notices.ShouldBe(1);
        _log.Events.ShouldBe([DiagnosticEvents.VirtualGamepadProblem]);
        _log.Lines.Single().ShouldContain("ViGEmBus not installed");
    }

    [Fact]
    public void Problema_diferente_avisa_de_novo()
    {
        var check = NewCheck("C:/Sunshine/config/sunshine.log");
        _files.Conf = "gamepad_driver = all\ngamepad = x360";
        check.Check();
        _files.Conf = "gamepad_driver = vigembus\ngamepad = auto";

        check.Check();

        _notices.ShouldBe(2);
    }

    [Fact]
    public void Problema_consertado_registra_que_voltou_ao_normal()
    {
        var check = NewCheck("C:/Sunshine/config/sunshine.log");
        _files.Conf = "gamepad = auto";
        check.Check();
        _files.Conf = Good;

        check.Check();

        _log.Events.ShouldBe([DiagnosticEvents.VirtualGamepadProblem, DiagnosticEvents.VirtualGamepadOk]);
        _notices.ShouldBe(1);
    }

    [Fact]
    public void Leitura_que_falha_por_um_momento_nao_repete_o_aviso()
    {
        var check = NewCheck("C:/Sunshine/config/sunshine.log");
        _files.Conf = "gamepad = auto";
        check.Check();
        _files.Conf = null;
        _facts.Driver = null;
        check.Check();
        _files.Conf = "gamepad = auto";
        _facts.Driver = new DriverFacts(true, "1.22.0");

        check.Check();

        _notices.ShouldBe(1);
        _log.Events.Count.ShouldBe(1);
        check.Current.Problems.ShouldBe(VirtualGamepadProblems.DriverOptionNotViGEm | VirtualGamepadProblems.GamepadNotX360);
    }

    [Fact]
    public void Sem_caminho_do_log_confere_so_o_driver()
    {
        var check = NewCheck(logPath: null);
        _facts.Driver = new DriverFacts(false, null);

        check.Check();

        _files.Reads.ShouldBe(0);
        check.Current.Problems.ShouldBe(VirtualGamepadProblems.DriverMissing);
        _notices.ShouldBe(1);
    }

    [Fact]
    public void Le_a_configuracao_na_pasta_do_log()
    {
        var check = NewCheck("C:/Sunshine/config/sunshine.log");

        check.Check();

        _files.LastPath.ShouldBe(Path.Combine(Path.GetDirectoryName("C:/Sunshine/config/sunshine.log") ?? string.Empty, "sunshine.conf"));
    }

    private VirtualGamepadCheck NewCheck(string? logPath)
    {
        var settings = new CurrentSettingsHolder(AppSettings.CreateDefault() with { SunshineLogPath = logPath });
        var check = new VirtualGamepadCheck(_files, _facts, settings, log: _log);
        check.ProblemFound += () => _notices++;
        return check;
    }

    private sealed class FakeFiles : ITriggerFiles
    {
        public string? Conf { get; set; }

        public int Reads { get; private set; }

        public string? LastPath { get; private set; }

        public string? ReadText(string path)
        {
            Reads++;
            LastPath = path;
            return Conf;
        }

        public bool IsGone(string path) => false;
    }

    private sealed class FakeFacts : ISystemFactsReader
    {
        public DriverFacts? Driver { get; set; }

        public DriverFacts? VirtualGamepadDriver() => Driver;

        public IReadOnlyList<MonitorFacts>? Monitors() => null;

        public IReadOnlyList<GpuFacts>? Gpus() => null;

        public IReadOnlyList<ProcessFacts>? Processes(IReadOnlyCollection<string> names) => null;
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
