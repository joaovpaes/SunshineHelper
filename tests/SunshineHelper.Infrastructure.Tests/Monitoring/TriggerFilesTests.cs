using Shouldly;
using SunshineHelper.Infrastructure.Monitoring;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Monitoring;

public class TriggerFilesTests
{
    [Fact]
    public void So_diz_que_sumiu_o_que_nao_existe()
    {
        var folder = Directory.CreateTempSubdirectory("sh-trigger-");
        try
        {
            string file = Path.Combine(folder.FullName, "SunshineHelper.Trigger.exe");
            File.WriteAllText(file, "x");
            var files = new TriggerFiles();

            files.IsGone(file).ShouldBeFalse();
            File.Delete(file);
            files.IsGone(file).ShouldBeTrue();
            files.IsGone(Path.Combine(folder.FullName, "nada", "SunshineHelper.Trigger.exe")).ShouldBeTrue();
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
