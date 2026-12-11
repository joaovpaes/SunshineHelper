using Shouldly;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public class LogEntryTests
{
    [Fact]
    public void Parse_separa_hora_nivel_area_e_mensagem()
    {
        var entry = LogEntry.Parse("2026-11-23 14:07:27.644 [INFO] channel#1002: request answered: op 'x'");

        entry.Time.ShouldBe("14:07:27");
        entry.Level.ShouldBe(LogEntryLevel.Info);
        entry.Area.ShouldBe("channel");
        entry.Message.ShouldBe("request answered: op 'x'");
    }

    [Theory]
    [InlineData("2026-11-23 14:07:30.900 [WARNING] display: mode changed", LogEntryLevel.Warning)]
    [InlineData("2026-11-23 15:49:42.156 [ERROR] orchestrator: failed", LogEntryLevel.Error)]
    public void Parse_reconhece_aviso_e_erro(string line, LogEntryLevel expected)
    {
        LogEntry.Parse(line).Level.ShouldBe(expected);
    }

    [Fact]
    public void Parse_area_sem_numero_fica_como_esta()
    {
        LogEntry.Parse("2026-11-23 15:49:42.222 [INFO] orchestrator: restore: nothing to do").Area.ShouldBe("orchestrator");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   at Foo.Bar() in File.cs:line 3")]
    public void Parse_linha_fora_do_formato_vira_so_mensagem(string line)
    {
        var entry = LogEntry.Parse(line);

        entry.Level.ShouldBe(LogEntryLevel.Other);
        entry.Time.ShouldBeEmpty();
        entry.Area.ShouldBeEmpty();
        entry.Message.ShouldBe(line);
    }

    [Fact]
    public void Areas_vem_da_mais_frequente_para_a_menos_e_sem_repeticao()
    {
        var lines = new[]
        {
            "2026-11-23 14:00:00.000 [INFO] session#1: a",
            "2026-11-23 14:00:01.000 [INFO] overlay#2: b",
            "2026-11-23 14:00:02.000 [INFO] overlay#3: c",
            "   continuation line",
            "2026-11-23 14:00:03.000 [INFO] focus: d",
        };

        LogEntry.Areas(lines, max: 8).ShouldBe(["overlay", "focus", "session"]);
    }

    [Fact]
    public void Areas_respeita_o_limite()
    {
        var lines = Enumerable.Range(0, 20).Select(i => $"2026-11-23 14:00:00.000 [INFO] area{i:00}: x").ToList();

        LogEntry.Areas(lines, max: 5).Count.ShouldBe(5);
    }

    [Fact]
    public void FilterByArea_sem_area_devolve_tudo_e_com_area_so_aquela()
    {
        var lines = new[]
        {
            "2026-11-23 14:00:00.000 [INFO] session#1: a",
            "2026-11-23 14:00:01.000 [INFO] overlay#2: b",
        };

        LogEntry.FilterByArea(lines, null).Count.ShouldBe(2);
        LogEntry.FilterByArea(lines, "overlay").ShouldBe([lines[1]]);
        LogEntry.FilterByArea(lines, "nada").ShouldBeEmpty();
    }

    [Fact]
    public void Entradas_nulas_sao_recusadas()
    {
        Should.Throw<ArgumentNullException>(() => LogEntry.Parse(null!));
        Should.Throw<ArgumentNullException>(() => LogEntry.Areas(null!, 3));
        Should.Throw<ArgumentNullException>(() => LogEntry.FilterByArea(null!, "x"));
    }
}
