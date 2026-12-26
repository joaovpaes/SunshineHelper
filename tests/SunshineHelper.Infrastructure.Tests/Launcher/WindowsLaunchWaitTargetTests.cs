using System.Diagnostics;
using Shouldly;
using SunshineHelper.Infrastructure.CloseGame;
using SunshineHelper.Infrastructure.Launcher;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Launcher;

public sealed class WindowsLaunchWaitTargetTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("sh-launchwait-").FullName;

    [Fact]
    public async Task StartsTheProgramWithItsArgumentsAndSeesItUntilItExits()
    {
        string program = CopyOfCmd();
        string marker = Path.Combine(_folder, "ran with spaces.txt");
        using var target = new WindowsLaunchWaitTarget(program, ["/c", "echo", "ok>", marker]);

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
        using var target = new WindowsLaunchWaitTarget(own.ProcessName + ".exe", []);

        target.IsRunning().ShouldBeTrue();
    }

    [Fact]
    public void SaysWhyAMissingProgramCouldNotStart()
    {
        using var target = new WindowsLaunchWaitTarget(Path.Combine(_folder, "missing.exe"), []);

        target.Name.ShouldBe("missing.exe");
        target.Start().ShouldNotBeNullOrWhiteSpace();
    }

    // Section 9 of ADR 0017: Playnite may open itself again and end; the game then descends from the copy that ended.
    [Fact]
    public async Task WindowsStillSaysWhoStartedACopyThatEndedUntilTheGateLeaves()
    {
        string program = CopyOfCmd();
        var target = new WindowsLaunchWaitTarget(program, ["/c", "ping", "-n", "2", "127.0.0.1", ">nul"]);
        target.Start().ShouldBeNull();
        int id = IdOf(program);

        (await EndedAsync(target)).ShouldBeTrue();
        ProcessAncestry.EndedParentOf(id).ShouldBe(Environment.ProcessId);

        target.Dispose();
        (await EventuallyAsync(() => ProcessAncestry.EndedParentOf(id) != Environment.ProcessId)).ShouldBeTrue();
    }

    [Fact]
    public async Task ACopyTheGateOnlySawIsKeptToo()
    {
        string program = CopyOfCmd();
        using var target = new WindowsLaunchWaitTarget(program, []);
        int id;
        using (Process other = Process.Start(new ProcessStartInfo(program, "/c ping -n 2 127.0.0.1 >nul") { CreateNoWindow = true })!)
        {
            id = other.Id;
            target.IsRunning().ShouldBeTrue();
        }

        (await EndedAsync(target)).ShouldBeTrue();
        ProcessAncestry.EndedParentOf(id).ShouldBe(Environment.ProcessId);
    }

    private static Task<bool> EndedAsync(WindowsLaunchWaitTarget target) => EventuallyAsync(() => !target.IsRunning());

    private static async Task<bool> EventuallyAsync(Func<bool> condition)
    {
        var limit = Stopwatch.StartNew();
        while (!condition())
        {
            if (limit.Elapsed > TimeSpan.FromSeconds(30))
            {
                return false;
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        return true;
    }

    private static int IdOf(string program)
    {
        using Process running = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(program)).ShouldHaveSingleItem();
        return running.Id;
    }

    /// <summary>A copy of cmd.exe under a name nothing else on the machine uses.</summary>
    private string CopyOfCmd()
    {
        string program = Path.Combine(_folder, $"ShGate{Guid.NewGuid():N}.exe");
        File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), program);
        return program;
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
