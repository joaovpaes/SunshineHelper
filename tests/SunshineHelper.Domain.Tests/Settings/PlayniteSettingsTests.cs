using Shouldly;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Domain.Tests.Settings;

public sealed class PlayniteSettingsTests
{
    [Fact]
    public void De_fabrica_nao_ha_pasta_escolhida()
    {
        AppSettings.CreateDefault().Playnite.Folder.ShouldBeNull();
    }
}
