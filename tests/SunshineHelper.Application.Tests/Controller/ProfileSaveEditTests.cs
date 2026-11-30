using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

public class ProfileSaveEditTests
{
    private static readonly ClientRequest _client = new() { Name = "Phone", Width = 2400, Height = 1080, Fps = 90 };

    private static ClientProfile Profile(string id, ProfileValue<Resolution> resolution) => new()
    {
        Id = id,
        Name = id + " name",
        Display = new DisplayProfileSettings
        {
            Resolution = resolution,
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.Leave },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.FollowClient },
        },
    };

    private static readonly ClientProfile _phone = Profile("phone", new ProfileValue<Resolution> { Mode = ProfileValueMode.FollowClient });

    private static readonly ClientProfile _tv = Profile(
        "tv",
        new ProfileValue<Resolution> { Mode = ProfileValueMode.Fixed, FixedValue = new Resolution(3840, 2160) });

    private static AppSettings Settings(params ClientProfile[] profiles) => AppSettings.CreateDefault() with { Profiles = profiles };

    [Fact]
    public void Grava_so_o_perfil_em_uso_e_so_o_que_mudou()
    {
        var edit = new ProfileSaveEdit("phone", _client, new DesiredEnvironment { Resolution = new Resolution(2560, 1440), Hdr = false, FpsLimit = 90 });

        var result = edit.Apply(Settings(_tv, _phone));

        edit.Outcome.ShouldBe(ProfileSaveOutcome.Saved);
        result.Profiles[0].ShouldBe(_tv);
        result.Profiles[1].Display.Resolution.FixedValue.ShouldBe(new Resolution(2560, 1440));
        result.Profiles[1].Display.FpsLimit.Mode.ShouldBe(ProfileValueMode.FollowClient);
        edit.Describe().ShouldBe("resolution 2560x1440, hdr off");
    }

    [Fact]
    public void Le_o_perfil_na_hora_de_gravar_e_nao_grava_valores_velhos_por_cima()
    {
        // The profile was edited from the app after the overlay opened: it now asks for 2560x1440 already.
        var edited = _phone with { Display = _phone.Display with { Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.Fixed, FixedValue = new Resolution(2560, 1440) } } };
        var settings = Settings(edited);
        var edit = new ProfileSaveEdit("phone", _client, new DesiredEnvironment { Resolution = new Resolution(2560, 1440), FpsLimit = 90 });

        edit.Apply(settings).ShouldBeSameAs(settings);

        edit.Outcome.ShouldBe(ProfileSaveOutcome.NothingToSave);
        edit.Plan!.HasChanges.ShouldBeFalse();
    }

    [Fact]
    public void Perfil_que_sumiu_nao_e_gravado()
    {
        var settings = Settings(_tv);
        var edit = new ProfileSaveEdit("phone", _client, new DesiredEnvironment { Resolution = new Resolution(2560, 1440) });

        edit.Apply(settings).ShouldBeSameAs(settings);

        edit.Outcome.ShouldBe(ProfileSaveOutcome.ProfileGone);
        edit.Plan.ShouldBeNull();
        edit.Describe().ShouldBeEmpty();
    }

    [Fact]
    public void Descreve_original_e_os_limites_de_fps()
    {
        var edit = new ProfileSaveEdit("tv", _client, new DesiredEnvironment { Resolution = null, Hdr = true, FpsLimit = 60 });

        edit.Apply(Settings(_tv));

        edit.Describe().ShouldBe("resolution original, hdr on, fps 60");
    }

    [Fact]
    public void Descreve_a_volta_ao_original_de_hdr_e_fps()
    {
        var hdrOn = _tv with
        {
            Display = _tv.Display with
            {
                Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.Fixed, FixedValue = true },
                FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.Fixed, FixedValue = 60 },
            },
        };
        var edit = new ProfileSaveEdit("tv", _client, new DesiredEnvironment { Resolution = new Resolution(3840, 2160) });

        edit.Apply(Settings(hdrOn));

        edit.Describe().ShouldBe("hdr original, fps original");
    }

    [Fact]
    public void Antes_de_rodar_nao_tem_resultado()
    {
        var edit = new ProfileSaveEdit("phone", _client, new DesiredEnvironment());

        edit.Outcome.ShouldBe(ProfileSaveOutcome.NotRun);
        Should.Throw<ArgumentNullException>(() => edit.Apply(null!));
        Should.Throw<ArgumentException>(() => new ProfileSaveEdit(string.Empty, _client, new DesiredEnvironment()));
        Should.Throw<ArgumentNullException>(() => new ProfileSaveEdit("phone", _client, null!));
    }
}
