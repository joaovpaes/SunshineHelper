using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Infrastructure.Diagnostics;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Diagnostics;

public sealed class FileDiagnosticLogTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "sunshinehelper-tests-" + Guid.NewGuid().ToString("n"));

    [Fact]
    public void Write_cria_a_pasta_e_grava_uma_linha_com_nivel_e_area()
    {
        string path = Path.Combine(_directory, "logs", "app.log");
        using var log = new FileDiagnosticLog(path);

        log.Write(DiagnosticLevel.Warning, "display", "mode changed");
        log.Flush();

        string[] lines = File.ReadAllLines(path);
        string line = lines.ShouldHaveSingleItem();
        line.ShouldContain("[WARNING] display: mode changed");
    }

    [Fact]
    public void Write_com_evento_grava_area_e_codigo_so_com_o_interruptor_ligado()
    {
        string path = Path.Combine(_directory, "app.log");
        bool on = true;
        using var log = new FileDiagnosticLog(path) { EventIdsEnabled = () => on };

        log.Write(DiagnosticLevel.Info, "overlay", DiagnosticEvents.OverlayOpenReport, "open report: a");
        log.Flush();
        on = false;
        log.Write(DiagnosticLevel.Info, "overlay", DiagnosticEvents.OverlayOpenReport, "open report: b");
        log.Flush();

        string[] lines = File.ReadAllLines(path);
        lines[0].ShouldContain($"[INFO] overlay#{DiagnosticEvents.OverlayOpenReport.Id}: open report: a");
        lines[1].ShouldContain("[INFO] overlay: open report: b");
        lines[1].ShouldNotContain("#");
    }

    [Fact]
    public void Write_com_evento_sem_interruptor_configurado_sai_como_antes()
    {
        string path = Path.Combine(_directory, "app.log");
        using var log = new FileDiagnosticLog(path);

        log.Write(DiagnosticLevel.Info, "perf", DiagnosticEvents.CostSample, "cost sample: cpu=1");
        log.Flush();

        File.ReadAllLines(path).ShouldHaveSingleItem().ShouldContain("[INFO] perf: cost sample");
    }

    [Fact]
    public void Write_com_codigo_ainda_oculta_dado_sensivel()
    {
        string path = Path.Combine(_directory, "app.log");
        using var log = new FileDiagnosticLog(path) { EventIdsEnabled = () => true };

        log.Write(DiagnosticLevel.Info, "channel", DiagnosticEvents.SessionStartAnswered, "from 192.168.5.146");
        log.Flush();

        File.ReadAllText(path).ShouldNotContain("192.168");
    }

    [Fact]
    public void Write_apaga_ip_e_nome_de_usuario_antes_de_gravar()
    {
        string path = Path.Combine(_directory, "app.log");
        using var log = new FileDiagnosticLog(path);

        log.Write(DiagnosticLevel.Info, "channel", "from 192.168.5.146 using C:\\Users\\someuser\\x");
        log.Flush();

        string text = File.ReadAllText(path);
        text.ShouldContain("<ip>");
        text.ShouldContain("<user>");
        text.ShouldNotContain("192.168");
        text.ShouldNotContain("someuser");
    }

    [Fact]
    public void Write_mantem_cada_evento_em_uma_unica_linha()
    {
        string path = Path.Combine(_directory, "app.log");
        using var log = new FileDiagnosticLog(path);

        log.Write(DiagnosticLevel.Error, "orchestrator", "first\r\nsecond");
        log.Flush();

        File.ReadAllLines(path).Length.ShouldBe(1);
    }

    [Fact]
    public void Write_arquiva_como_app_aaaammdd_ao_ultrapassar_o_limite_e_o_segundo_ganha_sufixo()
    {
        string path = Path.Combine(_directory, "app.log");
        using var log = new FileDiagnosticLog(path, maxBytes: 200);

        for (int i = 0; i < 60; i++)
        {
            log.Write(DiagnosticLevel.Info, "test", "a line long enough to fill the file quickly");
            log.Flush();
        }

        string today = DateTime.Now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
        File.Exists(Path.Combine(_directory, $"app-{today}.log")).ShouldBeTrue();
        File.Exists(Path.Combine(_directory, $"app-{today}-2.log")).ShouldBeTrue();
        new FileInfo(path).Length.ShouldBeLessThan(400);
    }

    [Fact]
    public void Write_arquiva_o_arquivo_de_ontem_e_comeca_um_novo()
    {
        Directory.CreateDirectory(_directory);
        string path = Path.Combine(_directory, "app.log");
        File.WriteAllText(path, "old day" + Environment.NewLine);
        DateTime yesterday = DateTime.Now.AddDays(-1);
        File.SetLastWriteTime(path, yesterday);
        using var log = new FileDiagnosticLog(path);

        log.Write(DiagnosticLevel.Info, "test", "new day");
        log.Flush();

        string archive = Path.Combine(_directory, $"app-{yesterday:yyyyMMdd}.log");
        File.ReadAllText(archive).ShouldContain("old day");
        string current = File.ReadAllText(path);
        current.ShouldContain("new day");
        current.ShouldNotContain("old day");
    }

    [Fact]
    public void Write_junta_uma_rajada_em_ordem_e_sem_perder_linha()
    {
        string path = Path.Combine(_directory, "app.log");
        using var log = new FileDiagnosticLog(path);

        for (int i = 0; i < 1000; i++)
        {
            log.Write(DiagnosticLevel.Info, "burst", "n=" + i);
        }

        log.Flush();

        string[] lines = File.ReadAllLines(path);
        lines.Length.ShouldBe(1000);
        lines[0].ShouldEndWith("n=0");
        lines[999].ShouldEndWith("n=999");
    }

    [Fact]
    public void Dispose_descarrega_a_fila_e_escritas_depois_dele_sao_ignoradas()
    {
        string path = Path.Combine(_directory, "app.log");
        var log = new FileDiagnosticLog(path);
        log.Write(DiagnosticLevel.Info, "test", "before close");

        log.Dispose();

        File.ReadAllText(path).ShouldContain("before close");
        Should.NotThrow(() => log.Write(DiagnosticLevel.Info, "test", "after close"));
        Should.NotThrow(log.Flush);
        Should.NotThrow(log.Dispose);
        File.ReadAllText(path).ShouldNotContain("after close");
    }

    [Fact]
    public void Retencao_apaga_arquivos_com_mais_de_14_dias_e_guarda_os_recentes()
    {
        Directory.CreateDirectory(_directory);
        string old = Path.Combine(_directory, "app-20200101.log");
        string recent = Path.Combine(_directory, "app-20200102.log");
        File.WriteAllText(old, "old");
        File.WriteAllText(recent, "recent");
        File.SetLastWriteTime(old, DateTime.Now.AddDays(-20));
        File.SetLastWriteTime(recent, DateTime.Now.AddDays(-3));
        using var log = new FileDiagnosticLog(Path.Combine(_directory, "app.log"));

        log.Write(DiagnosticLevel.Info, "test", "start");
        log.Flush();

        File.Exists(old).ShouldBeFalse();
        File.Exists(recent).ShouldBeTrue();
    }

    [Fact]
    public void Retencao_apaga_os_mais_antigos_quando_o_total_passa_do_limite()
    {
        Directory.CreateDirectory(_directory);
        string oldest = Path.Combine(_directory, "app-20200101.log");
        string middle = Path.Combine(_directory, "app-20200102.log");
        string newest = Path.Combine(_directory, "app-20200103.log");
        foreach (string file in new[] { oldest, middle, newest })
        {
            File.WriteAllText(file, new string('x', 100));
        }

        File.SetLastWriteTime(oldest, DateTime.Now.AddDays(-3));
        File.SetLastWriteTime(middle, DateTime.Now.AddDays(-2));
        File.SetLastWriteTime(newest, DateTime.Now.AddDays(-1));
        using var log = new FileDiagnosticLog(Path.Combine(_directory, "app.log"), retentionMaxBytes: 250);

        log.Write(DiagnosticLevel.Info, "test", "start");
        log.Flush();

        File.Exists(oldest).ShouldBeFalse();
        File.Exists(middle).ShouldBeTrue();
        File.Exists(newest).ShouldBeTrue();
    }

    [Fact]
    public void Retencao_remove_o_backup_app_log_1_do_formato_antigo()
    {
        Directory.CreateDirectory(_directory);
        string legacy = Path.Combine(_directory, "app.log.1");
        File.WriteAllText(legacy, "legacy");
        using var log = new FileDiagnosticLog(Path.Combine(_directory, "app.log"));

        log.Write(DiagnosticLevel.Info, "test", "start");
        log.Flush();

        File.Exists(legacy).ShouldBeFalse();
    }

    [Fact]
    public void Write_nao_lanca_quando_a_pasta_nao_pode_ser_criada()
    {
        Directory.CreateDirectory(_directory);
        string blocker = Path.Combine(_directory, "blocker");
        File.WriteAllText(blocker, "a file where a folder is needed");
        using var log = new FileDiagnosticLog(Path.Combine(blocker, "app.log"));

        Should.NotThrow(() => log.Write(DiagnosticLevel.Info, "test", "dropped"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
