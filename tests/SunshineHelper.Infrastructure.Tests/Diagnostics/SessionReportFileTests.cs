using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Infrastructure.Diagnostics;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Diagnostics;

public class SessionReportFileTests
{
    [Fact]
    public void TryWrite_grava_o_relatorio_ao_lado_do_log()
    {
        string folder = Directory.CreateTempSubdirectory("sh-t1-").FullName;
        try
        {
            string log = Path.Combine(folder, "app.log");
            File.WriteAllLines(log,
            [
                "2026-12-06 20:00:00.000 [INFO] channel: request received: op 'session-start', reason '-', client -",
                "2026-12-06 20:05:00.000 [INFO] overlay: open report: focus=ok; before='g'; 100ms=overlay; 300ms=overlay; got-front=yes; pause=Paused",
                "2026-12-06 20:30:00.000 [INFO] channel: request answered: op 'session-end', ok True, state 'reverted'",
            ]);

            SessionReportFile.TryWrite(log).ShouldBeTrue();

            File.ReadAllText(Path.Combine(folder, SessionReport.FileName)).ShouldContain("Aberturas do overlay: 1");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void TryWrite_sem_sessao_ou_sem_log_devolve_falso()
    {
        string folder = Directory.CreateTempSubdirectory("sh-t1-").FullName;
        try
        {
            SessionReportFile.TryWrite(Path.Combine(folder, "app.log")).ShouldBeFalse();
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
