using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public sealed class FailureCauseTests
{
    public static TheoryData<Exception, string> Cases => new()
    {
        { new UnauthorizedAccessException("x"), FailureCause.Access },
        { new System.Security.SecurityException("x"), FailureCause.Access },
        { new IOException("x", unchecked((int)0x80070070)), FailureCause.DiskFull },
        { new IOException("x", unchecked((int)0x80070027)), FailureCause.DiskFull },
        { new IOException("x"), FailureCause.File },
        { new System.ComponentModel.Win32Exception(5), FailureCause.Windows },
        { new SettingsRejectedException("x"), FailureCause.InvalidValue },
        { new InvalidOperationException("x"), FailureCause.Unknown },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Cada_erro_vira_uma_causa_que_um_leigo_entende(Exception error, string key) =>
        FailureCause.Key(error).ShouldBe(key);
}
