using Shouldly;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public class DiagnosticCommandLineTests
{
    [Theory]
    [InlineData(new[] { "--diagnose" }, true)]
    [InlineData(new[] { "--DIAGNOSE", "--horas", "1" }, true)]
    [InlineData(new[] { "--minimized" }, false)]
    [InlineData(new string[0], false)]
    public void IsRequested_reconhece_o_comando(string[] args, bool expected)
    {
        DiagnoseRequest.IsRequested(args).ShouldBe(expected);
    }

    [Fact]
    public void Parse_sem_horas_usa_o_padrao()
    {
        DiagnoseRequest.Parse(["--diagnose"], out _).ShouldNotBeNull().Hours.ShouldBe(DiagnoseRequest.DefaultHours);
    }

    [Theory]
    [InlineData("--horas", "24", 24)]
    [InlineData("--hours", "1", 1)]
    public void Parse_le_as_horas(string flag, string value, int expected)
    {
        DiagnoseRequest.Parse(["--diagnose", flag, value], out _).ShouldNotBeNull().Hours.ShouldBe(expected);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("169")]
    [InlineData("-1")]
    [InlineData("dois")]
    public void Parse_recusa_horas_invalidas(string value)
    {
        DiagnoseRequest.Parse(["--diagnose", "--horas", value], out string? error).ShouldBeNull();
        error.ShouldNotBeNull().ShouldContain("--horas");
    }

    [Fact]
    public void Parse_recusa_horas_sem_valor()
    {
        DiagnoseRequest.Parse(["--diagnose", "--horas"], out string? error).ShouldBeNull();
        error.ShouldNotBeNull();
    }

    [Fact]
    public void ParseAppLine_le_a_linha_do_app_log()
    {
        var entry = DiagnosticLogParsers.ParseAppLine("2026-12-05 10:00:01.250 [WARNING] overlay: focus lost").ShouldNotBeNull();

        entry.Time.ShouldBe(new DateTime(2026, 12, 5, 10, 0, 1, 250));
        entry.Level.ShouldBe(EntryLevel.Warning);
        entry.Area.ShouldBe("overlay");
        entry.Message.ShouldBe("focus lost");
        entry.Source.ShouldBe("app");
    }

    [Theory]
    [InlineData("[2026-11-22 09:08:57.015]: Info: Encoder reenumeration is required", EntryLevel.Info)]
    [InlineData("[2026-11-22 09:08:57.015]: Fatal: crash", EntryLevel.Error)]
    [InlineData("[2026-11-22 09:08:57.015]: Verbose: noise", EntryLevel.Debug)]
    [InlineData("[2026-11-22 09:08:57.015]: Warning: slow", EntryLevel.Warning)]
    public void ParseSunshineLine_le_o_nivel(string line, EntryLevel expected)
    {
        DiagnosticLogParsers.ParseSunshineLine(line).ShouldNotBeNull().Level.ShouldBe(expected);
    }

    [Theory]
    [InlineData("continuation of a previous line")]
    [InlineData("[not a date]: Info: x")]
    [InlineData("")]
    public void Parsers_ignoram_linhas_sem_data(string line)
    {
        DiagnosticLogParsers.ParseAppLine(line).ShouldBeNull();
        DiagnosticLogParsers.ParseSunshineLine(line).ShouldBeNull();
    }

    [Fact]
    public async Task Collector_segue_quando_uma_fonte_falha()
    {
        var collector = new DiagnosticPackageCollector([new FailingSource(), new EmptySource()]);

        var results = await collector.CollectAsync(new DiagnosticWindow(DateTime.MinValue, DateTime.MaxValue), CancellationToken.None);

        results.Count.ShouldBe(2);
        results[0].Warnings.ShouldHaveSingleItem().ShouldContain("IOException");
        results[1].Name.ShouldBe("empty");
    }

    private sealed class FailingSource : IDiagnosticSource
    {
        public string Name => "failing";

        public Task<DiagnosticSourceResult> CollectAsync(DiagnosticWindow window, CancellationToken cancellationToken) =>
            throw new IOException("locked");
    }

    private sealed class EmptySource : IDiagnosticSource
    {
        public string Name => "empty";

        public Task<DiagnosticSourceResult> CollectAsync(DiagnosticWindow window, CancellationToken cancellationToken) =>
            Task.FromResult(new DiagnosticSourceResult(Name));
    }
}
