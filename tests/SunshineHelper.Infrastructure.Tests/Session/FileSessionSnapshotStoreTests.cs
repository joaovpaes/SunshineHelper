using Shouldly;
using SunshineHelper.Infrastructure.Session;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Session;

/// <summary>The snapshot file on disk (P2): written whole or not at all, in a throwaway folder.</summary>
public sealed class FileSessionSnapshotStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-snapshot-" + Guid.NewGuid().ToString("N"));

    private string SnapshotPath => Path.Combine(_folder, "state", "current-session.json");

    private FileSessionSnapshotStore NewStore() => new(SnapshotPath);

    [Fact]
    public async Task Sem_arquivo_nao_ha_snapshot()
    {
        var store = NewStore();

        store.Exists().ShouldBeFalse();
        (await store.ReadAsync(TestContext.Current.CancellationToken)).ShouldBeNull();
    }

    [Fact]
    public async Task Grava_cria_a_pasta_e_le_de_volta_igual()
    {
        var store = NewStore();

        await store.WriteAtomicAsync("{\"a\":\"ç ã é\"}", TestContext.Current.CancellationToken);

        store.Exists().ShouldBeTrue();
        (await store.ReadAsync(TestContext.Current.CancellationToken)).ShouldBe("{\"a\":\"ç ã é\"}");
    }

    [Fact]
    public async Task Gravar_de_novo_troca_o_conteudo_e_nao_deixa_temporario()
    {
        var store = NewStore();
        await store.WriteAtomicAsync("primeiro", TestContext.Current.CancellationToken);

        await store.WriteAtomicAsync("segundo", TestContext.Current.CancellationToken);

        (await store.ReadAsync(TestContext.Current.CancellationToken)).ShouldBe("segundo");
        File.Exists(SnapshotPath + ".tmp").ShouldBeFalse();
        Directory.GetFiles(Path.GetDirectoryName(SnapshotPath)!).Length.ShouldBe(1);
    }

    [Fact]
    public async Task Apagar_remove_o_arquivo_e_apagar_de_novo_nao_falha()
    {
        var store = NewStore();
        await store.WriteAtomicAsync("x", TestContext.Current.CancellationToken);

        await store.DeleteAsync(TestContext.Current.CancellationToken);
        await store.DeleteAsync(TestContext.Current.CancellationToken);

        store.Exists().ShouldBeFalse();
    }

    [Fact]
    public async Task Apagar_com_cancelamento_pedido_nao_apaga()
    {
        var store = NewStore();
        await store.WriteAtomicAsync("x", TestContext.Current.CancellationToken);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => store.DeleteAsync(cts.Token));

        store.Exists().ShouldBeTrue();
    }

    [Fact]
    public async Task Outra_instancia_no_mesmo_caminho_ve_o_snapshot_pendente()
    {
        await NewStore().WriteAtomicAsync("pendente", TestContext.Current.CancellationToken);

        // O app que abre depois de uma queda é uma instância nova: lê o que ficou.
        (await NewStore().ReadAsync(TestContext.Current.CancellationToken)).ShouldBe("pendente");
    }

    [Fact]
    public void O_caminho_padrao_fica_em_LocalAppData_SunshineHelper_state()
    {
        string path = FileSessionSnapshotStore.DefaultPath();

        path.ShouldEndWith(Path.Combine("SunshineHelper", "state", "current-session.json"));
        path.ShouldStartWith(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}
