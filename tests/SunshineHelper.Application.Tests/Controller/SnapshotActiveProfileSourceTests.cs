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
    public void Sem_sessao_nao_ha_perfil()
    {
        _source.ReadActiveProfileId().ShouldBeNull();
    }

    [Fact]
    public void Antes_de_trocar_vale_o_perfil_do_comeco()
    {
        _store.Content = Snapshot("celular");

        _source.ReadActiveProfileId().ShouldBe("celular");
    }

    [Fact]
    public void Depois_de_trocar_pela_tela_ajustes_vale_o_perfil_novo()
    {
        _store.Content = Snapshot("celular", activeProfileId: "tv");

        _source.ReadActiveProfileId().ShouldBe("tv");
    }

    [Fact]
    public void Snapshot_ilegivel_nao_ha_perfil()
    {
        _store.Content = "isto não é json";

        _source.ReadActiveProfileId().ShouldBeNull();
    }

    [Fact]
    public void Erro_ao_ler_o_arquivo_nao_ha_perfil()
    {
        _store.Content = Snapshot("celular");
        _store.ThrowOnRead = new IOException("em uso");

        _source.ReadActiveProfileId().ShouldBeNull();
    }
}
