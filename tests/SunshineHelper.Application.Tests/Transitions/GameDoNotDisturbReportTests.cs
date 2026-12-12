using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>E25c (addendum E25 of docs/adr/0034-transicoes-sem-windows.md): the session's start only reads the rule and
/// writes it in the log.</summary>
public class GameDoNotDisturbReportTests
{
    [Fact]
    public void Escreve_no_log_o_que_a_regra_do_Windows_diz()
    {
        var log = new FakeLog();
        byte[] untouched = [0x43, 0x42, 0x01, 0x00, 0x0A, 0x02, 0x01, 0x00, 0x2A, 0x2A, 0x00, 0x00, 0x00];

        new GameDoNotDisturbReport(new FakeSource(untouched), log).Write();

        log.Lines.ShouldHaveSingleItem().ShouldBe("do not disturb: the Windows rule 'when playing a game' is on (Windows default)");
    }

    [Fact]
    public void Sem_registro_escreve_desconhecida()
    {
        var log = new FakeLog();

        new GameDoNotDisturbReport(new FakeSource(null), log).Write();

        log.Lines.ShouldHaveSingleItem().ShouldBe("do not disturb: the Windows rule 'when playing a game' is unknown");
    }

    private sealed class FakeSource(byte[]? record) : IGameDoNotDisturbSource
    {
        public byte[]? ReadRecord() => record;
    }

    private sealed class FakeLog : IDiagnosticLog
    {
        public List<string> Lines { get; } = [];

        public void Write(DiagnosticLevel level, string area, string message) => Lines.Add(message);
    }
}
