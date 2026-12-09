using System.Text;
using Shouldly;
using SunshineHelper.Infrastructure.Monitoring;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Monitoring;

public class SunshineLogFileSourceTests
{
    private const int PollIntervalMs = 30;
    private static readonly TimeSpan _pollInterval = TimeSpan.FromMilliseconds(PollIntervalMs);

    [Fact]
    public void Construtor_recusa_caminho_vazio()
    {
        Should.Throw<ArgumentException>(() => new SunshineLogFileSource(" ", PollIntervalMs));
    }

    [Fact]
    public void Construtor_recusa_intervalo_nao_positivo()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => new SunshineLogFileSource("qualquer.log", 0));
    }

    [Fact]
    public async Task ReadLinesAsync_ignora_conteudo_anterior_e_pega_so_linhas_novas()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        string path = NewTempPath();
        var clock = new ManualTimeProvider();
        try
        {
            await WriteAsync(path, "linha antiga 1\nlinha antiga 2\n", cancellationToken);

            var source = new SunshineLogFileSource(path, PollIntervalMs, clock);
            await using var enumerator = source.ReadLinesAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);

            // The source only reads its own "where does the log start" position once
            // MoveNextAsync actually runs — started here, before anything new is
            // written, so that baseline lands at the end of the *old* content.
            // Converted to a Task right away and never re-wrapped: a ValueTask may be
            // backed by a reusable, single-consumption source, so calling AsTask() more
            // than once on the same instance is not safe.
            Task<bool> pending = enumerator.MoveNextAsync().AsTask();
            await clock.WaitForPendingTimerAsync(); // baseline taken, loop is sleeping

            await AppendAsync(path, "linha nova 1\n", cancellationToken);
            clock.Advance(_pollInterval);
            (await pending.WaitAsync(_timeout, cancellationToken)).ShouldBeTrue();
            enumerator.Current.ShouldBe("linha nova 1");

            await AppendAsync(path, "linha nova 2\n", cancellationToken);
            Task<bool> next = enumerator.MoveNextAsync().AsTask();
            await clock.PollOnceAsync(_pollInterval);
            (await next.WaitAsync(_timeout, cancellationToken)).ShouldBeTrue();
            enumerator.Current.ShouldBe("linha nova 2");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ReadLinesAsync_so_entrega_a_linha_depois_do_terminador()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        string path = NewTempPath();
        var clock = new ManualTimeProvider();
        try
        {
            await WriteAsync(path, string.Empty, cancellationToken);

            var source = new SunshineLogFileSource(path, PollIntervalMs, clock);
            await using var enumerator = source.ReadLinesAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);

            Task<bool> pending = enumerator.MoveNextAsync().AsTask();
            await clock.WaitForPendingTimerAsync(); // baseline: empty file, position 0

            await AppendAsync(path, "parte inicial sem quebra", cancellationToken);

            // A few poll cycles go by with an unterminated line sitting in the file; it
            // must not be handed out as if it were complete. Each cycle is done once the
            // loop is sleeping again.
            await PollCyclesAsync(clock, 3);
            pending.IsCompleted.ShouldBeFalse("a linha ainda não tem quebra de linha");

            await AppendAsync(path, " - resto da linha\n", cancellationToken);
            clock.Advance(_pollInterval);

            (await pending.WaitAsync(_timeout, cancellationToken)).ShouldBeTrue();
            enumerator.Current.ShouldBe("parte inicial sem quebra - resto da linha");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ReadLinesAsync_reinicia_do_zero_quando_o_arquivo_e_substituido_por_um_menor()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        string path = NewTempPath();
        var clock = new ManualTimeProvider();
        try
        {
            await WriteAsync(path, "linha antiga bem mais longa que a próxima\n", cancellationToken);

            var source = new SunshineLogFileSource(path, PollIntervalMs, clock);
            await using var enumerator = source.ReadLinesAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);

            Task<bool> pending = enumerator.MoveNextAsync().AsTask();
            await clock.WaitForPendingTimerAsync(); // baseline at the end of the old file

            // Simulates Sunshine restarting with a fresh, shorter log — the old position
            // no longer exists in the new file.
            await WriteAsync(path, "nova\n", cancellationToken);
            clock.Advance(_pollInterval);

            (await pending.WaitAsync(_timeout, cancellationToken)).ShouldBeTrue();
            enumerator.Current.ShouldBe("nova");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ReadLinesAsync_sobrevive_ao_arquivo_sumir_e_le_quando_ele_volta()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        string path = NewTempPath();
        var clock = new ManualTimeProvider();
        try
        {
            await WriteAsync(path, "linha antiga bem mais longa que a que vai voltar\n", cancellationToken);

            var source = new SunshineLogFileSource(path, PollIntervalMs, clock);
            await using var enumerator = source.ReadLinesAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);

            Task<bool> pending = enumerator.MoveNextAsync().AsTask();
            await clock.WaitForPendingTimerAsync(); // baseline at the end of the old file

            // Every poll now fails to open the file. None of them may end the watch.
            File.Delete(path);
            await PollCyclesAsync(clock, 3);
            pending.IsCompleted.ShouldBeFalse("o arquivo sumir não pode encerrar nem travar a leitura");

            // Sunshine starting again with a fresh, shorter log.
            await WriteAsync(path, "volta\n", cancellationToken);
            clock.Advance(_pollInterval);

            (await pending.WaitAsync(_timeout, cancellationToken)).ShouldBeTrue();
            enumerator.Current.ShouldBe("volta");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ReadLinesAsync_espera_o_arquivo_ser_criado_antes_de_ler()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        string path = NewTempPath(); // deliberately never created before this point
        var clock = new ManualTimeProvider();

        var source = new SunshineLogFileSource(path, PollIntervalMs, clock);
        await using var enumerator = source.ReadLinesAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);

        Task<bool> pending = enumerator.MoveNextAsync().AsTask();

        // A few poll cycles with no file at all must not throw or complete.
        await PollCyclesAsync(clock, 3);
        pending.IsCompleted.ShouldBeFalse();

        try
        {
            await WriteAsync(path, string.Empty, cancellationToken);
            await clock.PollOnceAsync(_pollInterval); // the file shows up: baseline, empty
            await clock.WaitForPendingTimerAsync();

            await AppendAsync(path, "primeira linha\n", cancellationToken);
            clock.Advance(_pollInterval);

            (await pending.WaitAsync(_timeout, cancellationToken)).ShouldBeTrue();
            enumerator.Current.ShouldBe("primeira linha");
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

    // One poll cycle per iteration: wait until the loop is asleep, let that sleep end, and
    // wait until it is asleep again — the second wait is the signal that the cycle (its
    // file read included) has finished, so what comes next is not racing it.
    private static async Task PollCyclesAsync(ManualTimeProvider clock, int cycles)
    {
        for (int i = 0; i < cycles; i++)
        {
            await clock.PollOnceAsync(_pollInterval);
            await clock.WaitForPendingTimerAsync();
        }
    }

    private static string NewTempPath() =>
        Path.Combine(Path.GetTempPath(), $"sunshinehelper-logtest-{Guid.NewGuid():n}.log");

    // Writes with the same FileShare.ReadWrite|Delete that SunshineLogFileSource itself
    // opens with, so these never race against its own open handle on share-mode alone —
    // Sunshine's real log writer does the same (it keeps the file open the whole session).
    // File.WriteAllTextAsync/AppendAllTextAsync are avoided here on purpose: their own
    // share mode is a BCL implementation detail this test shouldn't have to trust.
    private static async Task WriteAsync(string path, string content, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        byte[] bytes = Encoding.UTF8.GetBytes(content);
        await stream.WriteAsync(bytes, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    private static async Task AppendAsync(string path, string content, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        byte[] bytes = Encoding.UTF8.GetBytes(content);
        await stream.WriteAsync(bytes, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }
}
