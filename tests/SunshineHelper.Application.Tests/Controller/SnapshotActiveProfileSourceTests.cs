using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

public class SnapshotActiveProfileSourceTests
{
    private readonly FakeSessionSnapshotStore _store = new();
    private readonly SnapshotActiveProfileSource _source;

    public SnapshotActiveProfileSourceTests()
    {
        _source = new SnapshotActiveProfileSource(_store);
    }

    private static string Snapshot(string? profileId, string? activeProfileId = null) => SessionSnapshotSerializer.Serialize(new SessionSnapshot
    {
        SchemaVersion = SnapshotSchema.CurrentVersion,
        SessionId = "sessao-1",
        Boot = new BootIdentity { Id = "boot-1", UptimeMs = 3_600_000 },
        CapturedAt = DateTimeOffset.UtcNow,
        State = SessionState.Applied,
        ProfileId = profileId,
        Modules = [],
        Active = activeProfileId is null
            ? null
            : new ActiveEnvironment { ProfileId = activeProfileId, Environment = new DesiredEnvironment() },
    });

    [Fact]
    public async Task Sem_sessao_nao_ha_perfil()
    {
        (await _source.ReadActiveProfileIdAsync(CancellationToken.None)).ShouldBeNull();
    }

    [Fact]
    public async Task Antes_de_trocar_vale_o_perfil_do_comeco()
    {
        _store.Content = Snapshot("celular");

        (await _source.ReadActiveProfileIdAsync(CancellationToken.None)).ShouldBe("celular");
    }

    [Fact]
    public async Task Depois_de_trocar_pela_tela_ajustes_vale_o_perfil_novo()
    {
        _store.Content = Snapshot("celular", activeProfileId: "tv");

        (await _source.ReadActiveProfileIdAsync(CancellationToken.None)).ShouldBe("tv");
    }

    [Fact]
    public async Task Snapshot_ilegivel_nao_ha_perfil()
    {
        _store.Content = "isto não é json";

        (await _source.ReadActiveProfileIdAsync(CancellationToken.None)).ShouldBeNull();
    }

    [Fact]
    public async Task Erro_ao_ler_o_arquivo_nao_ha_perfil()
    {
        _store.Content = Snapshot("celular");
        _store.ThrowOnRead = new IOException("em uso");

        (await _source.ReadActiveProfileIdAsync(CancellationToken.None)).ShouldBeNull();
    }
}
