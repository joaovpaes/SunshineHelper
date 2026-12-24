using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Tests.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public class SafeFireTests
{
    private readonly ListDiagnosticLog _log = new();

    [Fact]
    public async Task Tarefa_que_falha_vai_para_o_log_sem_estourar()
    {
        var failing = Task.FromException(new InvalidOperationException("quebrou"));

        await SafeFire.ObserveAsync(failing, _log, "overlay", "salvar controle");

        _log.Entries.ShouldContain(entry =>
            entry.Level == DiagnosticLevel.Error
            && entry.Area == "overlay"
            && entry.Message.StartsWith($"[{SafeFire.FailedCode}]", StringComparison.Ordinal)
            && entry.Message.Contains("salvar controle", StringComparison.Ordinal)
            && entry.Message.Contains("quebrou", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Falha_diz_onde_aconteceu()
    {
        await SafeFire.ObserveAsync(FailDeepAsync(1), _log, "overlay", "salvar controle");

        _log.Entries.ShouldHaveSingleItem().Message.ShouldContain(nameof(FailDeepAsync));
    }

    [Fact]
    public async Task Pilha_comprida_e_cortada_para_nao_encher_o_log()
    {
        await SafeFire.ObserveAsync(FailDeepAsync(200), _log, "overlay", "salvar controle");

        _log.Entries.ShouldHaveSingleItem().Message.Length.ShouldBeLessThan(1_200);
    }

    [Fact]
    public async Task Tarefa_que_termina_bem_nao_escreve_nada()
    {
        await SafeFire.ObserveAsync(Task.CompletedTask, _log, "overlay", "salvar controle");

        _log.Entries.ShouldBeEmpty();
    }

    [Fact]
    public async Task Cancelamento_nao_e_erro()
    {
        var canceled = Task.FromCanceled(new CancellationToken(canceled: true));

        await SafeFire.ObserveAsync(canceled, _log, "overlay", "atualizar janelas");

        _log.Entries.ShouldBeEmpty();
    }

    [Fact]
    public async Task Log_que_falha_nao_derruba_o_disparo()
    {
        var failing = Task.FromException(new InvalidOperationException("quebrou"));

        await SafeFire.ObserveAsync(failing, new ThrowingLog(), "overlay", "x");
    }

    [Fact]
    public async Task Observe_devolve_na_hora_e_registra_quando_a_tarefa_falha()
    {
        var gate = new TaskCompletionSource();
        var signal = new TaskCompletionSource();
        var log = new SignalLog(signal);

        gate.Task.Observe(log, "overlay", "esperar");
        gate.SetException(new InvalidOperationException("depois"));
        await signal.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        log.Last.ShouldContain("depois");
    }

    [Fact]
    public void Trabalho_de_um_relogio_que_falha_vai_para_o_log_sem_estourar()
    {
        SafeFire.Run(() => throw new InvalidOperationException("quebrou"), _log, "playnite", "avisar o Playnite");

        var line = _log.Entries.ShouldHaveSingleItem();
        line.Level.ShouldBe(DiagnosticLevel.Error);
        line.Area.ShouldBe("playnite");
        line.Message.ShouldStartWith($"[{SafeFire.FailedCode}] avisar o Playnite");
        line.Message.ShouldContain("quebrou");
    }

    [Fact]
    public void Trabalho_de_um_relogio_que_da_certo_nao_escreve_nada()
    {
        bool done = false;

        SafeFire.Run(() => done = true, _log, "playnite", "avisar o Playnite");

        done.ShouldBeTrue();
        _log.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void Log_que_falha_nao_derruba_o_relogio() =>
        SafeFire.Run(() => throw new InvalidOperationException("quebrou"), new ThrowingLog(), "playnite", "x");

    [Fact]
    public async Task Laco_que_termina_com_erro_avisa_no_log_e_nao_corta_o_fechamento_do_app()
    {
        Task asynchronous = SafeFire.RunLoopAsync(() => Task.FromException(new InvalidOperationException("quebrou")), _log, "monitor", "ler o log");
        await asynchronous; // As the app does when it closes: an error here would skip the rest of the closing.
        Task immediate = SafeFire.RunLoopAsync(() => throw new InvalidOperationException("nem começou"), _log, "launcher", "fechar as lojas");
        await immediate;

        _log.Entries.Select(line => line.Area).ShouldBe(["monitor", "launcher"]);
        _log.Entries[0].Message.ShouldContain("quebrou");
        _log.Entries[1].Message.ShouldContain("nem começou");
    }

    [Fact]
    public async Task Laco_nao_segura_quem_o_comeca()
    {
        using var held = new ManualResetEventSlim();

        Task loop = SafeFire.RunLoopAsync(
            () =>
            {
                held.Wait(TimeSpan.FromSeconds(10), CancellationToken.None);
                return Task.CompletedTask;
            },
            _log,
            "monitor",
            "ler o log");

        loop.IsCompleted.ShouldBeFalse();
        held.Set();
        await loop;
        _log.Entries.ShouldBeEmpty();
    }

    private static async Task FailDeepAsync(int calls)
    {
        if (calls == 0)
        {
            throw new InvalidOperationException("quebrou");
        }

        await FailDeepAsync(calls - 1);
    }

    private sealed class ThrowingLog : IDiagnosticLog
    {
        public void Write(DiagnosticLevel level, string area, string message) =>
            throw new IOException("disco cheio");
    }

    private sealed class SignalLog(TaskCompletionSource signal) : IDiagnosticLog
    {
        public string Last { get; private set; } = string.Empty;

        public void Write(DiagnosticLevel level, string area, string message)
        {
            Last = message;
            signal.TrySetResult();
        }
    }
}
