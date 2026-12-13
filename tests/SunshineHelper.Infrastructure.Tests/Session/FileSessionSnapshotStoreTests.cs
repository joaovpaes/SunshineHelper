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
    public async Task Gravar_enquanto_o_proprio_app_le_nao_falha_por_arquivo_em_uso()
    {
        // D-SNAPSHOT-EM-USO: a leitura do estado (overlay, sessão) corria junto com a gravação
        // e o File.Replace falhava com "arquivo em uso", desfazendo a sessão.
        var store = NewStore();
        await store.WriteAtomicAsync("inicial", TestContext.Current.CancellationToken);
        using var stop = new CancellationTokenSource();

        Task reader = Task.Run(
            async () =>
            {
                while (!stop.IsCancellationRequested)
                {
                    (await store.ReadAsync(CancellationToken.None)).ShouldNotBeNull();
                }
            },
            TestContext.Current.CancellationToken);

        try
        {
            for (int i = 0; i < 300; i++)
            {
                await store.WriteAtomicAsync($"versao {i}", TestContext.Current.CancellationToken);
            }
        }
        finally
        {
            await stop.CancelAsync();
            await reader;
        }

        (await store.ReadAsync(TestContext.Current.CancellationToken)).ShouldBe("versao 299");
    }

    [Fact]
    public async Task Gravar_espera_um_leitor_de_fora_que_segura_o_arquivo_por_pouco_tempo()
    {
        // Antivírus, indexador ou o script de teste podem abrir o arquivo sem permitir a troca.
        var store = NewStore();
        await store.WriteAtomicAsync("antes", TestContext.Current.CancellationToken);
        var held = new FileStream(SnapshotPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        Task release = Task.Delay(200, TestContext.Current.CancellationToken)
            .ContinueWith(_ => held.Dispose(), TaskScheduler.Default);

        await store.WriteAtomicAsync("depois", TestContext.Current.CancellationToken);

        await release;
        (await store.ReadAsync(TestContext.Current.CancellationToken)).ShouldBe("depois");
    }

    [Fact]
    public async Task Leitor_de_fora_que_nunca_solta_faz_a_gravacao_falhar_sem_perder_o_anterior()
    {
        var store = NewStore();
        await store.WriteAtomicAsync("antes", TestContext.Current.CancellationToken);

        using (new FileStream(SnapshotPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            await Should.ThrowAsync<IOException>(() => store.WriteAtomicAsync("depois", TestContext.Current.CancellationToken));
        }

        (await store.ReadAsync(TestContext.Current.CancellationToken)).ShouldBe("antes");
        File.Exists(SnapshotPath + ".tmp").ShouldBeFalse();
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
