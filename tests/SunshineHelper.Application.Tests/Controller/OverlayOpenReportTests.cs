using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Pause;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

public class OverlayOpenReportTests
{
    private static readonly FrontSample _overlay = new("SunshineHelper", IsOverlay: true, Closed: false);
    private static readonly FrontSample _game = new("game", IsOverlay: false, Closed: false);
    private static readonly FrontSample _closed = new("game", IsOverlay: false, Closed: true);

    [Fact]
    public async Task Le_a_janela_da_frente_em_100_e_300_ms_e_escreve_uma_linha()
    {
        var elapsed = TimeSpan.Zero;
        var readAt = new List<TimeSpan>();

        string line = await OverlayOpenReport.BuildAsync(
            "direct",
            "game",
            () =>
            {
                readAt.Add(elapsed);
                return readAt.Count == 1 ? _overlay : _game;
            },
            delay =>
            {
                elapsed += delay;
                return Task.CompletedTask;
            },
            Task.FromResult("Paused"));

        Assert.Equal([TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(300)], readAt);
        Assert.Equal("open report: focus=direct; before='game'; 100ms=overlay; 300ms='game'; got-front=no; pause=Paused", line);
    }

    [Fact]
    public async Task Overlay_na_frente_em_300_ms_quer_dizer_que_pegou_a_frente()
    {
        string line = await OverlayOpenReport.BuildAsync("refused", "game", () => _overlay, _ => Task.CompletedTask, Task.FromResult("off"));

        Assert.Contains("got-front=yes", line, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Overlay_fechado_antes_da_leitura_aparece_na_linha()
    {
        string line = await OverlayOpenReport.BuildAsync("direct", "game", () => _closed, _ => Task.CompletedTask, Task.FromResult("off"));

        Assert.Contains("100ms=closed; 300ms=closed; got-front=unknown", line, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Espera_a_pausa_terminar_antes_de_escrever()
    {
        var pause = new TaskCompletionSource<string>();

        Task<string> line = OverlayOpenReport.BuildAsync("direct", "game", () => _overlay, _ => Task.CompletedTask, pause.Task);
        Assert.False(line.IsCompleted);
        pause.SetResult("Elevated");

        Assert.EndsWith("pause=Elevated", await line, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(PauseResult.Paused, null, "Paused")]
    [InlineData(PauseResult.NoSession, null, "NoSession")]
    [InlineData(PauseResult.Protected, "it was open before the stream", "Protected (it was open before the stream)")]
    public void A_parte_da_pausa_traz_o_resultado_e_o_motivo(PauseResult result, string? detail, string expected) =>
        Assert.Equal(expected, OverlayOpenReport.PauseText(new PauseOutcome(result, detail)));

    [Fact]
    public async Task Build_acrescenta_o_tempo_de_abertura_quando_conhecido()
    {
        string line = await OverlayOpenReport.BuildAsync("direct", "game", () => _overlay, _ => Task.CompletedTask, Task.FromResult("off"), 42);

        Assert.EndsWith("pause=off; open-ms=42", line, StringComparison.Ordinal);
    }
}
