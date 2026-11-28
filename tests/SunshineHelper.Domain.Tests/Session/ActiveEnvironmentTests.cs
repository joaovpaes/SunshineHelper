using Shouldly;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Domain.Tests.Session;

public class ActiveEnvironmentTests
{
    [Fact]
    public void FromProfile_le_o_perfil_contra_o_pedido_do_aparelho()
    {
        var active = ActiveEnvironment.FromProfile(
            FollowClient(),
            new ClientRequest { Width = 1920, Height = 1080, Fps = 60, Hdr = true });

        active.ProfileId.ShouldBe("tv");
        active.Adjusted.ShouldBeFalse();
        active.Environment.Resolution.ShouldBe(new Resolution(1920, 1080));
        active.Environment.Hdr.ShouldBe(true);
        active.Environment.FpsLimit.ShouldBe(60);
    }

    [Fact]
    public void FromProfile_sem_pedido_do_aparelho_deixa_como_esta_o_que_segue_o_aparelho()
    {
        var active = ActiveEnvironment.FromProfile(FollowClient(), client: null);

        active.Environment.IsEmpty.ShouldBeTrue();
    }

    [Fact]
    public void Com_ambiente_em_uso_o_snapshot_guarda_o_novo_valor()
    {
        var snapshot = SessionSnapshot.Create("s", BootIdentity.Unknown, DateTimeOffset.UnixEpoch, []);
        var active = new ActiveEnvironment { ProfileId = "b", Environment = new DesiredEnvironment { FpsLimit = 30 } };

        var updated = snapshot.WithActive(active);

        updated.Active.ShouldBe(active);
        snapshot.Active.ShouldBeNull();
    }

    private static ClientProfile FollowClient() => new()
    {
        Id = "tv",
        Name = "TV",
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.FollowClient },
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.FollowClient },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.FollowClient },
        },
    };
}
