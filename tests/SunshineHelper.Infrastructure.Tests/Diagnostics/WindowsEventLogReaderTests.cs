using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Infrastructure.Diagnostics;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Diagnostics;

public class WindowsEventLogReaderTests
{
    private static DiagnosticWindow LastDay => new(DateTime.Now.AddDays(-1), DateTime.Now);

    [Theory]
    [InlineData("Application")]
    [InlineData("System")]
    public void Read_le_o_log_do_windows_dentro_da_janela(string log)
    {
        var window = LastDay;

        var events = new WindowsEventLogReader().Read(log, window).ShouldNotBeNull();

        events.ShouldAllBe(item => item.Level >= EntryLevel.Warning && item.Time >= window.From.AddSeconds(-1));
    }

    [Fact]
    public void Read_de_log_que_nao_existe_devolve_nulo()
    {
        new WindowsEventLogReader().Read("SunshineHelper-no-such-log", LastDay).ShouldBeNull();
    }
}
