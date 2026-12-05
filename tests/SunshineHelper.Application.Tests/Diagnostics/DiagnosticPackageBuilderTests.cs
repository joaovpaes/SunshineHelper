using System.Text;
using Shouldly;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public class DiagnosticPackageBuilderTests
{
    private static readonly DateTime _start = new(2026, 12, 5, 10, 0, 0);

    private static DiagnosticPackageInput Input(params DiagnosticSourceResult[] sources) => new()
    {
        GeneratedAt = new DateTimeOffset(_start.AddHours(2), TimeSpan.FromHours(-3)),
        AppVersion = "0.1.0-preview.21",
        OsVersion = "10.0.26300",
        Window = new DiagnosticWindow(_start, _start.AddHours(2)),
        Reason = "--diagnose --horas 2",
        Sources = sources,
        MachineName = "DESKTOP-FAKE01",
        UserName = "fakeuser",
    };

    private static DiagnosticEntry Entry(int second, EntryLevel level, string message, string source = "app", string area = "overlay") =>
        new(_start.AddSeconds(second), source, level, area, message);

    // Privacy gate (ADR 0038, P11): fake sensitive data in every section must not survive.
    [Fact]
    public void Build_nao_deixa_passar_nenhum_dado_sensivel_dos_exemplos()
    {
        var app = new DiagnosticSourceResult("app")
        {
            Entries =
            [
                Entry(1, EntryLevel.Error, "client 192.168.1.77 rikey=AABBCCDDEEFF00112233 failed"),
                Entry(2, EntryLevel.Info, "path C:\\Users\\fakeuser\\AppData\\x on DESKTOP-FAKE01"),
                Entry(3, EntryLevel.Warning, "mac 00:11:22:33:44:55 uniqueid=0123456789ABCDEF"),
                Entry(4, EntryLevel.Warning, "login password=SuperSecret123 token=tok_999"),
            ],
            Environment = ["sunshine.conf global_prep_cmd = C:\\Users\\fakeuser\\prep.exe"],
            Warnings = ["could not read \\\\DESKTOP-FAKE01\\share"],
        };

        string text = DiagnosticPackageBuilder.Build(Input(app));

        string[] leaks = ["192.168.1.77", "AABBCCDDEEFF00112233", "fakeuser", "DESKTOP-FAKE01", "desktop-fake01",
            "00:11:22:33:44:55", "0123456789ABCDEF", "SuperSecret123", "tok_999"];
        foreach (string leak in leaks)
        {
            text.ShouldNotContain(leak, Case.Insensitive);
        }

        text.ShouldContain("<pc>");
        text.ShouldContain("<user>");
    }

    [Fact]
    public void Build_tem_as_secoes_na_ordem_do_adr()
    {
        string text = DiagnosticPackageBuilder.Build(Input(new DiagnosticSourceResult("app")));

        string[] sections = ["# SunshineHelper diagnostic package", "## 1 · Summary", "## 2 · Environment", "## 3 · Timeline",
            "## 4 · Excerpts", "## 5 · State", "## 6 · Collection warnings"];
        int last = -1;
        foreach (string section in sections)
        {
            int at = text.IndexOf(section, StringComparison.Ordinal);
            at.ShouldBeGreaterThan(last, section);
            last = at;
        }

        text.ShouldContain("Format: 2 · App: 0.1.0-preview.21");
        text.ShouldContain("(UTC-03:00)");
    }

    [Fact]
    public void Build_resumo_agrupa_erros_repetidos_por_assinatura()
    {
        var app = new DiagnosticSourceResult("app")
        {
            Entries = [.. Enumerable.Range(0, 37).Select(i => Entry(i, EntryLevel.Error, $"focus lost to pid {1000 + i}")),
                Entry(50, EntryLevel.Warning, "controller missing")],
        };

        string text = DiagnosticPackageBuilder.Build(Input(app));

        text.ShouldContain("- app: 38 lines, 37 errors, 1 warnings");
        text.ShouldContain("×37 Error app · overlay · focus lost to pid #");
        text.ShouldContain("×1 Warning app · overlay · controller missing");
    }

    [Fact]
    public void Build_avisa_quando_uma_fonte_nao_escreveu_nada_na_janela()
    {
        string text = DiagnosticPackageBuilder.Build(Input(new DiagnosticSourceResult("sunshine") { Warnings = ["sunshine.log is missing or unreadable"] }));

        text.ShouldContain("hint: sunshine wrote nothing in the window");
        text.ShouldContain("- sunshine: sunshine.log is missing or unreadable");
    }

    [Fact]
    public void Build_junta_as_fontes_numa_linha_do_tempo_ordenada()
    {
        var app = new DiagnosticSourceResult("app") { Entries = [Entry(5, EntryLevel.Info, "overlay opened")] };
        var sunshine = new DiagnosticSourceResult("sunshine") { Entries = [Entry(3, EntryLevel.Info, "CLIENT CONNECTED", "sunshine", "")] };

        string text = DiagnosticPackageBuilder.Build(Input(app, sunshine));

        int first = text.IndexOf("10:00:03.000 · sunshine · Info · - · CLIENT CONNECTED", StringComparison.Ordinal);
        int second = text.IndexOf("10:00:05.000 · app · Info · overlay · overlay opened", StringComparison.Ordinal);
        first.ShouldBeGreaterThan(0);
        second.ShouldBeGreaterThan(first);
    }

    [Fact]
    public void Build_mostra_o_dia_quando_a_janela_passa_da_meia_noite()
    {
        var app = new DiagnosticSourceResult("app") { Entries = [Entry(5, EntryLevel.Info, "overlay opened")] };
        var input = Input(app) with { Window = new DiagnosticWindow(_start.AddHours(-24), _start.AddHours(1)) };

        DiagnosticPackageBuilder.Build(input).ShouldContain("12-05 10:00:05.000 · app · Info");
    }

    [Fact]
    public void Build_corta_a_linha_do_tempo_nas_ultimas_300_e_avisa()
    {
        var app = new DiagnosticSourceResult("app")
        {
            Entries = [.. Enumerable.Range(0, 450).Select(i => Entry(i, EntryLevel.Info, "line " + i))],
        };

        string text = DiagnosticPackageBuilder.Build(Input(app));

        text.ShouldContain("## 3 · Timeline (300 of 450 lines)");
        text.ShouldNotContain("· line 149\n");
        text.ShouldContain("· line 150\n");
        text.ShouldContain("timeline: cut to the last 300 of 450 lines");
    }

    [Fact]
    public void Build_trechos_mostram_5_linhas_de_contexto_e_agrupam_repeticoes()
    {
        List<DiagnosticEntry> entries = [.. Enumerable.Range(0, 20).Select(i => Entry(i, EntryLevel.Info, "info " + i))];
        entries.Insert(10, Entry(10, EntryLevel.Error, "boom 1"));
        entries.Insert(11, Entry(10, EntryLevel.Error, "boom 2"));
        var app = new DiagnosticSourceResult("app") { Entries = entries };

        string text = DiagnosticPackageBuilder.Build(Input(app));
        string excerpts = text[text.IndexOf("## 4", StringComparison.Ordinal)..text.IndexOf("## 5", StringComparison.Ordinal)];

        excerpts.ShouldContain("boom 1 (×2 in a row)");
        excerpts.ShouldNotContain("boom 2");
        excerpts.ShouldContain("info 5\n");
        excerpts.ShouldNotContain("info 4\n");
        excerpts.ShouldContain("info 14\n");
        excerpts.ShouldNotContain("info 15\n");
    }

    [Fact]
    public void Build_nunca_passa_de_200_KB()
    {
        var app = new DiagnosticSourceResult("app")
        {
            Entries = [.. Enumerable.Range(0, 3000).Select(i => Entry(i, EntryLevel.Error, $"error {i} " + new string('x', 290)))],
            Environment = [.. Enumerable.Range(0, 200).Select(i => "env " + new string('y', 2000))],
        };

        string text = DiagnosticPackageBuilder.Build(Input(app));

        Encoding.UTF8.GetByteCount(text).ShouldBeLessThanOrEqualTo(DiagnosticPackageBuilder.MaxBytes);
    }
}
