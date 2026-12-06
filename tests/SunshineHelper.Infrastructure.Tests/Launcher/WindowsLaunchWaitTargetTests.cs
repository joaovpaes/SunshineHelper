using System.Diagnostics;
using Shouldly;
using SunshineHelper.Infrastructure.Launcher;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Launcher;

public sealed class WindowsLaunchWaitTargetTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("sh-launchwait-").FullName;

    [Fact]
    public async Task StartsTheProgramWithItsArgumentsAndSeesItUntilItExits()
    {
        // A copy of cmd.exe under a name nothing else on the machine uses.
        string program = Path.Combine(_folder, $"ShGate{Guid.NewGuid():N}.exe");
        File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), program);
        string marker = Path.Combine(_folder, "ran with spaces.txt");
        var target = new WindowsLaunchWaitTarget(program, ["/c", "echo", "ok>", marker]);

        target.IsRunning().ShouldBeFalse();
        target.Start().ShouldBeNull();

        var limit = Stopwatch.StartNew();
        while ((target.IsRunning() || !File.Exists(marker)) && limit.Elapsed < TimeSpan.FromSeconds(20))
        {
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        File.Exists(marker).ShouldBeTrue();
        target.IsRunning().ShouldBeFalse();
    }

    [Fact]
    public void SeesAProgramItDidNotStart()
    {
        using Process own = Process.GetCurrentProcess();
        var target = new WindowsLaunchWaitTarget(own.ProcessName + ".exe", []);

        target.IsRunning().ShouldBeTrue();
    }

    [Fact]
    public void SaysWhyAMissingProgramCouldNotStart()
    {
        var target = new WindowsLaunchWaitTarget(Path.Combine(_folder, "missing.exe"), []);

        target.Name.ShouldBe("missing.exe");
        target.Start().ShouldNotBeNullOrWhiteSpace();
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A temporary folder Windows still holds; it is cleaned up later.
        }
    }
}
