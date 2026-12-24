using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Tests.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public sealed class ProblemMarkerTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 7, 23, 30, 0, TimeSpan.Zero);

    // The log lines carry the PC's local time: write them relative to the clock the marker reads.
    private static string At(int secondsAgo, string rest) =>
        $"{_now.ToLocalTime().DateTime.AddSeconds(-secondsAgo):yyyy-MM-dd HH:mm:ss.fff} {rest}";

    [Fact]
    public void Guarda_so_os_ultimos_2_minutos_do_log()
    {
        var store = new FakeStore
        {
            Lines =
            [
                At(180, "[INFO] channel: velho demais"),
                At(90, "[INFO] overlay: dentro da janela"),
                "linha solta sem hora",
                At(1, "[WARNING] focus: perto do fim"),
            ],
        };

        ProblemMark result = Marker(store).Mark(ProblemOrigin.Tray);

        result.LogLines.ShouldBe(2);
        store.SavedLog.ShouldContain("dentro da janela");
        store.SavedLog.ShouldContain("perto do fim");
        store.SavedLog.ShouldNotContain("velho demais");
        store.SavedLog.ShouldNotContain("linha solta");
    }

    [Fact]
    public void Oculta_dado_sensivel_mesmo_se_o_log_trouxer()
    {
        var store = new FakeStore { Lines = [At(60, "[INFO] channel: cliente 192.168.1.50 entrou")] };

        Marker(store).Mark(ProblemOrigin.Tray);

        store.SavedLog.ShouldNotContain("192.168.1.50");
    }

    [Fact]
    public void Acrescenta_uma_linha_com_origem_jogo_e_pasta()
    {
        var store = new FakeStore();
        const string json = """{"schemaVersion":1,"name":"Charlie II","processId":10,"startedAt":"2026-12-07T20:00:00Z"}""";

        ProblemMark result = Marker(store, json).Mark(ProblemOrigin.Overlay);

        result.Saved.ShouldBeTrue();
        result.Game.ShouldBe("Charlie II");
        string local = _now.ToLocalTime().DateTime.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
        string folder = "problema-" + _now.ToLocalTime().DateTime.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
        result.FolderName.ShouldBe(folder);
        store.Appended.Count.ShouldBe(1);
        store.Appended[0].ShouldBe($"{local} | overlay | game: Charlie II | log 0 lines | screen yes | {folder}");
    }

    [Fact]
    public void Sem_jogo_registra_traco()
    {
        var store = new FakeStore();

        ProblemMark result = Marker(store).Mark(ProblemOrigin.Tray);

        result.Game.ShouldBe("-");
    }

    [Fact]
    public void Falha_na_captura_nao_impede_de_guardar_o_resto()
    {
        var store = new FakeStore { ScreenWorks = false };

        ProblemMark result = Marker(store).Mark(ProblemOrigin.Tray);

        result.Saved.ShouldBeTrue();
        result.Screenshot.ShouldBeFalse();
        store.Appended[0].ShouldContain("screen no");
    }

    [Fact]
    public void Sem_conseguir_gravar_devolve_nao_guardado_sem_lancar()
    {
        var store = new FakeStore { SaveWorks = false };

        ProblemMark result = Marker(store).Mark(ProblemOrigin.Tray);

        result.Saved.ShouldBeFalse();
        store.Appended.ShouldBeEmpty();
    }

    private static ProblemMarker Marker(FakeStore store, string? gameJson = null) =>
        new(store, new FakeGame(gameJson), new FakeTimeProvider(_now), NullDiagnosticLog.Instance);

    private sealed class FakeGame(string? json) : IPlayniteGameReader
    {
        public PlayniteGameRecord? GameThatMayBeOpen() => PlayniteGameRecord.TryParse(json);

        /// <summary>The mark never asks whether a game is open: the one left behind counts too.</summary>
        public bool GameIsOpen() => throw new NotSupportedException();

        public IDisposable Watch(Action changed) => throw new NotSupportedException();
    }

    private sealed class FakeStore : IProblemStore
    {
        public IReadOnlyList<string>? Lines { get; init; } = [];

        public bool ScreenWorks { get; init; } = true;

        public bool SaveWorks { get; init; } = true;

        public string SavedLog { get; private set; } = string.Empty;

        public List<string> Appended { get; } = [];

        public IReadOnlyList<string>? ReadAppLogLines() => Lines;

        public bool SaveLog(string folderName, string text)
        {
            SavedLog = text;
            return SaveWorks;
        }

        public bool SaveScreenshot(string folderName) => ScreenWorks;

        public void AppendLine(string line) => Appended.Add(line);
    }
}
