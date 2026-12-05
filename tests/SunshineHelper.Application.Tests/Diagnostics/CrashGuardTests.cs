using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public class CrashGuardTests
{
    private static readonly DateTimeOffset _start = new(2026, 12, 5, 20, 0, 0, TimeSpan.Zero);

    private readonly ListDiagnosticLog _log = new();
    private readonly FakeTimeProvider _time = new(_start);

    private CrashGuard NewGuard(TimeSpan? budget = null) =>
        new(_log, _time, budget ?? TimeSpan.FromSeconds(10));

    [Fact]
    public void Erro_na_tela_vai_para_o_log_e_o_app_continua()
    {
        var guard = NewGuard();

        var action = guard.OnUiException(new InvalidOperationException("botão quebrou"));

        action.ShouldBe(CrashAction.Continue);
        _log.Entries.ShouldContain(entry =>
            entry.Level == DiagnosticLevel.Error
            && entry.Area == CrashGuard.Area
            && entry.Message.StartsWith("[9001]", StringComparison.Ordinal)
            && entry.Message.Contains("botão quebrou", StringComparison.Ordinal));
    }

    [Fact]
    public void Terceiro_erro_na_tela_em_um_minuto_vira_fatal()
    {
        var guard = NewGuard();

        guard.OnUiException(new InvalidOperationException("1")).ShouldBe(CrashAction.Continue);
        _time.Now = _start.AddSeconds(20);
        guard.OnUiException(new InvalidOperationException("2")).ShouldBe(CrashAction.Continue);
        _time.Now = _start.AddSeconds(50);

        guard.OnUiException(new InvalidOperationException("3")).ShouldBe(CrashAction.Fatal);
    }

    [Fact]
    public void Erros_na_tela_espacados_nao_viram_fatal()
    {
        var guard = NewGuard();

        guard.OnUiException(new InvalidOperationException("1"));
        _time.Now = _start.AddSeconds(40);
        guard.OnUiException(new InvalidOperationException("2"));
        _time.Now = _start.AddSeconds(90);

        // The first one is more than a minute old by now: only two count.
        guard.OnUiException(new InvalidOperationException("3")).ShouldBe(CrashAction.Continue);
    }

    [Fact]
    public void Tarefa_nao_observada_so_vai_para_o_log()
    {
        var guard = NewGuard();

        guard.OnUnobservedTaskException(new InvalidOperationException("esquecida"));

        _log.Entries.ShouldHaveSingleItem().Message.ShouldStartWith("[9002]");
        _log.Entries[0].Level.ShouldBe(DiagnosticLevel.Warning);
    }

    [Fact]
    public void Falha_na_abertura_vai_para_o_log()
    {
        var guard = NewGuard();

        guard.OnStartupFailed(new IOException("disco"));

        _log.Contains(DiagnosticLevel.Error, "[9004]").ShouldBeTrue();
    }

    [Fact]
    public async Task Fatal_sem_alvo_so_registra()
    {
        var guard = NewGuard();

        await guard.OnFatalAsync(new InvalidOperationException("morreu"));

        _log.Contains(DiagnosticLevel.Error, "[9003]").ShouldBeTrue();
        _log.Contains(DiagnosticLevel.Warning, "[9006]").ShouldBeTrue();
    }

    [Fact]
    public async Task Fatal_solta_o_jogo_antes_de_desfazer_a_sessao()
    {
        var guard = NewGuard();
        var target = new FakeTarget();
        guard.SetRecoveryTarget(target);

        await guard.OnFatalAsync(new InvalidOperationException("morreu"));

        target.Calls.ShouldBe(["resume", "restore"]);
        _log.Contains(DiagnosticLevel.Info, "[9005]").ShouldBeTrue();
    }

    [Fact]
    public async Task Fatal_desfaz_a_sessao_mesmo_se_soltar_o_jogo_falhar()
    {
        var guard = NewGuard();
        var target = new FakeTarget { ResumeThrows = true };
        guard.SetRecoveryTarget(target);

        await guard.OnFatalAsync(new InvalidOperationException("morreu"));

        target.Calls.ShouldBe(["resume", "restore"]);
        _log.Contains(DiagnosticLevel.Error, "[9006]").ShouldBeTrue();
    }

    [Fact]
    public async Task Fatal_nao_espera_alem_do_orcamento()
    {
        var guard = NewGuard(TimeSpan.FromMilliseconds(200));
        var target = new FakeTarget { RestoreHangs = true };
        guard.SetRecoveryTarget(target);

        var watch = System.Diagnostics.Stopwatch.StartNew();
        await guard.OnFatalAsync(new InvalidOperationException("morreu"));

        watch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(5));
        _log.Contains(DiagnosticLevel.Error, "[9006]").ShouldBeTrue();
    }

    [Fact]
    public async Task Fatal_com_excecao_nula_nao_quebra()
    {
        var guard = NewGuard();

        await guard.OnFatalAsync(null);

        _log.Contains(DiagnosticLevel.Error, "[9003]").ShouldBeTrue();
    }

    private sealed class FakeTarget : ICrashRecoveryTarget
    {
        public List<string> Calls { get; } = [];

        public bool ResumeThrows { get; init; }

        public bool RestoreHangs { get; init; }

        public Task ResumePausedGameAsync(CancellationToken cancellationToken)
        {
            Calls.Add("resume");
            return ResumeThrows ? throw new InvalidOperationException("não soltou") : Task.CompletedTask;
        }

        public Task RestoreSessionAsync(CancellationToken cancellationToken)
        {
            Calls.Add("restore");

            // Ignores the token on purpose: a stuck module may not listen to it either.
            return RestoreHangs ? Task.Delay(Timeout.Infinite, CancellationToken.None) : Task.CompletedTask;
        }
    }
}
