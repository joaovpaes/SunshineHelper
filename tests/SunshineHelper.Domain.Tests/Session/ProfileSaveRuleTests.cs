using Shouldly;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Domain.Tests.Session;

public class ProfileSaveRuleTests
{
    private static readonly ClientRequest _client = new() { Name = "Phone", Width = 2400, Height = 1080, Fps = 90, Hdr = true };

    private static readonly ClientProfile _phone = new()
    {
        Id = "phone",
        Name = "Celular",
        Match = new ClientMatchRule { ClientNames = ["Phone"] },
        LauncherDelayMs = 1500,
        RevertOnDisconnect = true,
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.FollowClient },
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.Leave },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.Fixed, FixedValue = 60 },
        },
    };

    private static DesiredEnvironment InUse(Resolution? resolution, bool? hdr, int? fps) =>
        new() { Resolution = resolution, Hdr = hdr, FpsLimit = fps };

    [Fact]
    public void Nada_muda_quando_o_que_esta_valendo_e_o_que_o_perfil_pede()
    {
        var plan = ProfileSaveRule.Build(_phone, _client, InUse(new Resolution(2400, 1080), null, 60));

        plan.HasChanges.ShouldBeFalse();
        plan.FpsNoLimitSkipped.ShouldBeFalse();
        plan.Profile.ShouldBe(_phone);
    }

    [Fact]
    public void So_o_item_mudado_vira_valor_fixo_e_seguir_o_aparelho_fica()
    {
        var plan = ProfileSaveRule.Build(_phone, _client, InUse(new Resolution(2400, 1080), true, 60));

        plan.HasChanges.ShouldBeTrue();
        plan.ResolutionChange.ShouldBeNull();
        plan.FpsChange.ShouldBeNull();
        plan.HdrChange!.From.Mode.ShouldBe(ProfileValueMode.Leave);
        plan.HdrChange.To.ShouldBe(new ProfileValue<bool> { Mode = ProfileValueMode.Fixed, FixedValue = true });
        plan.Profile.Display.Resolution.Mode.ShouldBe(ProfileValueMode.FollowClient);
        plan.Profile.Display.Hdr.ShouldBe(new ProfileValue<bool> { Mode = ProfileValueMode.Fixed, FixedValue = true });
        plan.Profile.Display.FpsLimit.FixedValue.ShouldBe(60);
    }

    [Fact]
    public void Uma_resolucao_mudada_troca_seguir_o_aparelho_por_valor_fixo()
    {
        var plan = ProfileSaveRule.Build(_phone, _client, InUse(new Resolution(2560, 1440), null, 60));

        plan.ResolutionChange!.From.Mode.ShouldBe(ProfileValueMode.FollowClient);
        plan.Profile.Display.Resolution.ShouldBe(
            new ProfileValue<Resolution> { Mode = ProfileValueMode.Fixed, FixedValue = new Resolution(2560, 1440) });
    }

    [Fact]
    public void Original_vira_deixar_como_esta()
    {
        var plan = ProfileSaveRule.Build(_phone, _client, InUse(null, null, null));

        plan.Profile.Display.Resolution.Mode.ShouldBe(ProfileValueMode.Leave);
        plan.Profile.Display.FpsLimit.Mode.ShouldBe(ProfileValueMode.Leave);
        plan.HdrChange.ShouldBeNull();
    }

    [Fact]
    public void Hdr_desligado_vira_fixo_desligado()
    {
        var plan = ProfileSaveRule.Build(_phone, _client, InUse(new Resolution(2400, 1080), false, 60));

        plan.Profile.Display.Hdr.ShouldBe(new ProfileValue<bool> { Mode = ProfileValueMode.Fixed, FixedValue = false });
    }

    [Fact]
    public void Um_limite_novo_de_fps_vira_fixo()
    {
        var plan = ProfileSaveRule.Build(_phone, _client, InUse(new Resolution(2400, 1080), null, 120));

        plan.FpsChange!.From.FixedValue.ShouldBe(60);
        plan.Profile.Display.FpsLimit.ShouldBe(new ProfileValue<int> { Mode = ProfileValueMode.Fixed, FixedValue = 120 });
    }

    [Fact]
    public void Sem_limite_fica_de_fora_porque_o_perfil_nao_guarda_esse_valor()
    {
        var plan = ProfileSaveRule.Build(_phone, _client, InUse(new Resolution(2400, 1080), null, 0));

        plan.HasChanges.ShouldBeFalse();
        plan.FpsNoLimitSkipped.ShouldBeTrue();
        plan.Profile.Display.FpsLimit.FixedValue.ShouldBe(60);
    }

    [Fact]
    public void Os_outros_campos_do_perfil_nao_mudam()
    {
        var plan = ProfileSaveRule.Build(_phone, _client, InUse(new Resolution(1920, 1080), true, 30));

        plan.Profile.Id.ShouldBe("phone");
        plan.Profile.Name.ShouldBe("Celular");
        plan.Profile.Match.ShouldBe(_phone.Match);
        plan.Profile.LauncherDelayMs.ShouldBe(1500);
        plan.Profile.RevertOnDisconnect.ShouldBeTrue();
    }

    [Fact]
    public void Sem_o_pedido_do_aparelho_seguir_conta_como_deixar_como_esta()
    {
        var plan = ProfileSaveRule.Build(_phone, null, InUse(null, null, 60));

        plan.HasChanges.ShouldBeFalse();
    }

    [Fact]
    public void Recusa_argumentos_nulos()
    {
        Should.Throw<ArgumentNullException>(() => ProfileSaveRule.Build(null!, _client, InUse(null, null, null)));
        Should.Throw<ArgumentNullException>(() => ProfileSaveRule.Build(_phone, _client, null!));
    }
}
