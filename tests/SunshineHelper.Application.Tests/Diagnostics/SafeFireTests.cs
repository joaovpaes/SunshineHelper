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
