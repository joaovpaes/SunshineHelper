using Shouldly;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

// E43 (ADR 0038, addendum of 2026-12-09 to ADR 0044): the package's summary shows what the
// "session summary" line (M19c) says, so nobody has to find it by hand in the timeline.
public class DiagnosticPackageSessionsTests
{
    private static readonly DateTime _start = new(2026, 12, 5, 10, 0, 0);

    private const string Good = "session summary: device=Tablet;profile=tablet-4k;duration_s=125;applied=ok;modules_applied=3;modules_failed=0;reverted=ok;reboot=no;";
    private const string Bad = "session summary: device=Phone;profile=p;duration_s=40;applied=partial;modules_applied=1;modules_failed=2;reverted=incomplete;reboot=yes;";

    private static string Build(params DiagnosticEntry[] appEntries) =>
        DiagnosticPackageBuilder.Build(new DiagnosticPackageInput
        {
            GeneratedAt = new DateTimeOffset(_start.AddHours(2), TimeSpan.Zero),
            AppVersion = "0.1.0",
            OsVersion = "10.0.26300",
            Window = new DiagnosticWindow(_start, _start.AddHours(2)),
            Sources = [new DiagnosticSourceResult("app") { Entries = appEntries, HasLog = true }],
        });

    private static DiagnosticEntry Summary(int second, string message, int eventId = 1008) =>
        new(_start.AddSeconds(second), "app", EntryLevel.Info, "orchestrator", message, eventId);

    [Fact]
    public void Resumo_traz_os_dados_da_sessao()
    {
        string text = Build(Summary(5, Good));

        text.ShouldContain("- Sessions in the window: 1");
        text.ShouldContain("device=Tablet · profile=tablet-4k · 125 s · applied=ok · reverted=ok · reboot=no");
    }

    [Fact]
    public void Resumo_acha_a_linha_antiga_sem_codigo()
    {
        string text = Build(Summary(5, Good, eventId: 0));

        text.ShouldContain("- Sessions in the window: 1");
    }

    [Fact]
    public void Resumo_avisa_quando_o_pc_nao_voltou_inteiro()
    {
        string text = Build(Summary(5, Bad));

        text.ShouldContain("reverted=incomplete");
        text.ShouldContain("PC not fully restored");
    }

    [Fact]
    public void Resumo_nao_avisa_quando_tudo_voltou()
    {
        Build(Summary(5, Good)).ShouldNotContain("PC not fully restored");
    }

    [Fact]
    public void Resumo_sem_sessao_diz_que_nao_achou()
    {
        string text = Build(new DiagnosticEntry(_start, "app", EntryLevel.Info, "overlay", "other line"));

        text.ShouldContain("- No session summary in the window");
    }

    [Fact]
    public void Resumo_mostra_so_as_ultimas_cinco_sessoes()
    {
        var entries = Enumerable.Range(1, 7).Select(i => Summary(i * 10, Good.Replace("duration_s=125", $"duration_s={i}", StringComparison.Ordinal))).ToArray();

        string text = Build(entries);

        text.ShouldContain("- Sessions in the window: 7 (last 5 shown)");
        text.ShouldNotContain("· 1 s ·");
        text.ShouldContain("· 7 s ·");
    }

    [Fact]
    public void Resumo_ignora_linha_com_campos_faltando()
    {
        string text = Build(Summary(5, "session summary: device=x;"));

        text.ShouldContain("- No session summary in the window");
    }
}
