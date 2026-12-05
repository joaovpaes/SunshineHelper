using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public sealed class DiagnosticPlayniteAndStateTests
{
    private static readonly DateTime _now = new(2026, 12, 5, 12, 0, 0);

    [Fact]
    public void ParsePlayniteLine_le_dia_mes_nivel_e_area()
    {
        var entry = DiagnosticLogParsers.ParsePlayniteLine("05-12 07:31:31.503|WARN |XboxLibrary#XboxLibrary:Found: 5", _now);

        entry.ShouldNotBeNull();
        entry.Time.ShouldBe(new DateTime(2026, 12, 5, 7, 31, 31, 503));
        entry.Source.ShouldBe("playnite");
        entry.Level.ShouldBe(EntryLevel.Warning);
        entry.Area.ShouldBe("XboxLibrary#XboxLibrary");
        entry.Message.ShouldBe("Found: 5");
    }

    [Fact]
    public void ParsePlayniteLine_usa_o_ano_anterior_para_data_depois_da_referencia()
    {
        var entry = DiagnosticLogParsers.ParsePlayniteLine("31-12 23:59:00.000|ERROR|A:b", new DateTime(2027, 1, 1, 0, 30, 0));

        entry.ShouldNotBeNull().Time.Year.ShouldBe(2026);
    }

    [Theory]
    [InlineData("   em System.Threading.Tasks.Task.Run()")]
    [InlineData("2026-12-05 10:00:00.000 [INFO] overlay: app line")]
    [InlineData("99-99 10:00:00.000|INFO |A:b")]
    public void ParsePlayniteLine_ignora_o_que_nao_e_linha_do_Playnite(string line) =>
        DiagnosticLogParsers.ParsePlayniteLine(line, _now).ShouldBeNull();

    [Fact]
    public void Build_agrupa_avisos_que_so_diferem_no_identificador_tambem_na_linha_do_tempo()
    {
        var first = new DiagnosticEntry(_now.AddMinutes(-2), "playnite", EntryLevel.Warning, "Images", "not found 9ce0d05c-bf10-4749-9958-f3798b387fb7");
        var second = first with { Time = _now.AddMinutes(-1), Message = "not found e50cc69d-12d2-48fe-af56-8de27b8e011f" };

        string text = DiagnosticPackageBuilder.Build(new DiagnosticPackageInput
        {
            GeneratedAt = new DateTimeOffset(_now, TimeSpan.Zero),
            AppVersion = "1",
            OsVersion = "10",
            Window = new DiagnosticWindow(_now.AddHours(-1), _now),
            Sources = [new DiagnosticSourceResult("playnite") { Entries = [first, second] }],
        });

        text.ShouldContain("×2 Warning");
        text.ShouldContain("## 3 · Timeline (1 of 1 lines)");
        text.ShouldNotContain("e50cc69d");
    }

    [Fact]
    public void SnapshotLines_sem_arquivo_diz_que_nada_esta_pendente() =>
        DiagnosticState.SnapshotLines(null).ShouldHaveSingleItem().ShouldContain("nothing pending");

    [Fact]
    public void SnapshotLines_resume_a_sessao_pendente_e_os_modulos()
    {
        var snapshot = SessionSnapshot.Create(
            "abc",
            BootIdentity.Unknown,
            new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero),
            [new CapturedModule { ModuleId = "hdr", Order = 1, SurvivesReboot = true, ApplyState = ModuleApplyState.Failed, Snapshot = new ModuleSnapshot { PayloadVersion = 1 } }],
            profileId: "tv");

        var lines = DiagnosticState.SnapshotLines(SessionSnapshotSerializer.Serialize(snapshot));

        lines[0].ShouldContain("Applying");
        lines[0].ShouldContain("profile tv");
        lines.ShouldContain(line => line.Contains("hdr") && line.Contains("Failed"));
    }

    [Fact]
    public void SnapshotLines_avisa_arquivo_ilegivel() =>
        DiagnosticState.SnapshotLines("{broken").ShouldHaveSingleItem().ShouldContain("not readable");

    [Fact]
    public void PausedLines_diz_qual_jogo_esta_congelado()
    {
        var game = PausedGame.From(new ProcessIdentity(42, "game", _now), elevated: true, _now);

        string line = DiagnosticState.PausedLines(PausedGameSerializer.Serialize(game)).ShouldHaveSingleItem();

        line.ShouldContain("game");
        line.ShouldContain("PID 42");
        line.ShouldContain("administrator");
        DiagnosticState.PausedLines(null).ShouldHaveSingleItem().ShouldContain("no frozen game");
    }

    [Fact]
    public void Build_poe_o_estado_na_secao_5_sem_dica_de_log_vazio()
    {
        string text = DiagnosticPackageBuilder.Build(new DiagnosticPackageInput
        {
            GeneratedAt = new DateTimeOffset(_now, TimeSpan.Zero),
            AppVersion = "1",
            OsVersion = "10",
            Window = new DiagnosticWindow(_now.AddHours(-1), _now),
            Sources = [new DiagnosticSourceResult("state") { HasLog = false, State = ["session: nothing pending"] }],
        });

        text.ShouldContain("## 5 · State\n- session: nothing pending");
        text.ShouldNotContain("state: 0 lines");
        text.ShouldNotContain("hint: state");
    }
}
