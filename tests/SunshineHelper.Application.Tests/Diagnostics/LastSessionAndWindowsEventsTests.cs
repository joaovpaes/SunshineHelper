using Shouldly;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public class LastSessionAndWindowsEventsTests
{
    private static readonly DateTime _now = new(2026, 12, 5, 20, 0, 0);
    private static readonly DiagnosticWindow _window = new(_now.AddHours(-2), _now);

    private static DiagnosticEntry App(string line) => DiagnosticLogParsers.ParseAppLine(line).ShouldNotBeNull();

    [Fact]
    public void Find_pega_a_ultima_sessao_e_o_fim_dela()
    {
        DiagnosticEntry[] entries =
        [
            App("2026-12-05 10:00:00.000 [INFO] channel: request received: op 'session-start', reason '-', client -"),
            App("2026-12-05 14:00:00.000 [INFO] channel: request received: op 'session-start', reason '-', client -"),
            App("2026-12-05 15:00:00.000 [INFO] channel: request answered: op 'session-end', ok True, state 'reverted'"),
            App("2026-12-05 16:00:00.000 [INFO] channel: request answered: op 'session-end', ok True, state 'nothing-to-do'"),
        ];

        LastSessionWindow.Find(entries).ShouldBe(new SessionSpan(new DateTime(2026, 12, 5, 14, 0, 0), new DateTime(2026, 12, 5, 15, 0, 0)));
        LastSessionWindow.Find(entries.Take(2)).ShouldNotBeNull().End.ShouldBeNull();
    }

    [Fact]
    public void Find_sem_session_end_conta_a_restauracao_depois_do_inicio()
    {
        DiagnosticEntry[] entries =
        [
            App("2026-12-01 21:49:11.000 [INFO] channel: request received: op 'session-start', reason '-', client -"),
            App("2026-12-01 21:49:11.100 [INFO] orchestrator: restore start: 1 module(s) to revert, reboot detected: False, leaving: []"),
            App("2026-12-01 21:49:12.000 [INFO] channel: request answered: op 'session-start', ok True, state 'applied'"),
            App("2026-12-02 06:20:57.000 [INFO] orchestrator: restore start: 1 module(s) to revert, reboot detected: True, leaving: []"),
        ];

        LastSessionWindow.Find(entries).ShouldNotBeNull().End.ShouldBe(new DateTime(2026, 12, 2, 6, 20, 57));
    }

    [Fact]
    public void Find_sem_sessao_devolve_nulo()
    {
        LastSessionWindow.Find([App("2026-12-05 10:00:00.000 [INFO] overlay: opened")]).ShouldBeNull();
    }

    [Fact]
    public void Choose_de_sessao_em_andamento_vai_ate_agora()
    {
        var choice = LastSessionWindow.Choose(null, new SessionSpan(_now.AddHours(-5), null), _now);

        choice.Window.ShouldBe(new DiagnosticWindow(_now.AddHours(-5) - LastSessionWindow.Lead, _now));
        choice.Description.ShouldBe("last session");
    }

    [Theory]
    [InlineData(-60, -50)]
    [InlineData(-5, 0)]
    public void Choose_de_sessao_encerrada_para_um_pouco_depois_do_fim(int endMinutes, int toMinutes)
    {
        var session = new SessionSpan(_now.AddHours(-3), _now.AddMinutes(endMinutes));

        LastSessionWindow.Choose(null, session, _now).Window.To.ShouldBe(_now.AddMinutes(toMinutes));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(-200)]
    public void Choose_sem_sessao_recente_usa_o_padrao(int? sessionHoursAgo)
    {
        var session = sessionHoursAgo is { } hours ? new SessionSpan(_now.AddHours(hours), null) : null;

        var choice = LastSessionWindow.Choose(null, session, _now);

        choice.Window.From.ShouldBe(_now.AddHours(-DiagnoseRequest.DefaultHours));
        choice.Description.ShouldContain("no session");
    }

    [Fact]
    public void Choose_com_horas_ignora_a_sessao()
    {
        var choice = LastSessionWindow.Choose(24, new SessionSpan(_now.AddHours(-1), null), _now);

        choice.Window.From.ShouldBe(_now.AddHours(-24));
        choice.Description.ShouldBe("--horas 24");
    }

    [Theory]
    [InlineData("Application", "Application Error", 1000, EntryLevel.Error, "sunshine.exe", true)]
    [InlineData("Application", "Application Hang", 1002, EntryLevel.Error, "Playnite.FullscreenApp.exe", true)]
    [InlineData("Application", ".NET Runtime", 1026, EntryLevel.Error, "Application: SunshineHelper.exe\nStack", true)]
    [InlineData("Application", ".NET Runtime", 1026, EntryLevel.Error, "Application: other.exe\n at Playnite.Sdk", false)]
    [InlineData("Application", "Application Error", 1000, EntryLevel.Error, "notepad.exe", false)]
    [InlineData("Application", "SomethingElse", 1, EntryLevel.Error, "sunshine.exe", false)]
    [InlineData("System", "Display", 4101, EntryLevel.Warning, "nvlddmkm", true)]
    [InlineData("System", "nvlddmkm", 153, EntryLevel.Error, "x", true)]
    [InlineData("System", "Service Control Manager", 7031, EntryLevel.Error, "SunshineService", true)]
    [InlineData("System", "Service Control Manager", 7031, EntryLevel.Error, "Spooler", false)]
    [InlineData("System", "Disk", 7, EntryLevel.Error, "sunshine", false)]
    public void IsRelevant_so_o_que_toca_a_transmissao(string log, string provider, int id, EntryLevel level, string data, bool expected)
    {
        var found = new WindowsEvent(_now, log, provider, id, level, string.Empty, [data]);

        WindowsEventRules.IsRelevant(found).ShouldBe(expected);
    }

    [Fact]
    public async Task Fonte_do_windows_leva_os_eventos_relevantes_em_ordem_e_numa_linha()
    {
        var reader = new FakeReader
        {
            Application =
            [
                new WindowsEvent(_now.AddMinutes(-1), "Application", "Application Error", 1000, EntryLevel.Error, "Faulting application\r\nsunshine.exe", ["sunshine.exe"]),
                new WindowsEvent(_now.AddMinutes(-2), "Application", "Application Error", 1000, EntryLevel.Error, "noise", ["notepad.exe"]),
            ],
            System = [new WindowsEvent(_now.AddMinutes(-3), "System", "Display", 4101, EntryLevel.Warning, string.Empty, ["nvlddmkm"])],
        };

        var result = await new WindowsEventSource(reader).CollectAsync(_window, TestContext.Current.CancellationToken);

        result.Entries.Select(entry => entry.Area).ShouldBe(["system", "application"]);
        result.Entries[0].Message.ShouldBe("Display 4101: nvlddmkm");
        result.Entries[1].Message.ShouldBe("Application Error 1000: Faulting application sunshine.exe");
        result.HasLog.ShouldBeTrue();
        result.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public async Task Fonte_do_windows_sem_eventos_nao_vira_suspeita_e_log_ilegivel_vira_aviso()
    {
        var reader = new FakeReader { System = null };

        var result = await new WindowsEventSource(reader).CollectAsync(_window, TestContext.Current.CancellationToken);

        result.HasLog.ShouldBeFalse();
        result.Environment.ShouldHaveSingleItem().ShouldContain("0 relevant");
        result.Warnings.ShouldHaveSingleItem().ShouldContain("System");
    }

    private sealed class FakeReader : IWindowsEventReader
    {
        public IReadOnlyList<WindowsEvent>? Application { get; init; } = [];

        public IReadOnlyList<WindowsEvent>? System { get; init; } = [];

        public IReadOnlyList<WindowsEvent>? Read(string logName, DiagnosticWindow window) =>
            logName == "System" ? System : Application;
    }
}
