using System.Diagnostics;
using System.Runtime.InteropServices;
using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Infrastructure.Launcher;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Launcher;

/// <summary>Who holds the stream (addendum 13 of ADR 0062), over real programs. The gate asking about its own group is proven by
/// <c>scripts/ci-smoke-launchwait.ps1</c>, with the published program.</summary>
public sealed partial class WindowsStreamGroupTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("sh-streamgroup-").FullName;
    private readonly Process _program = Process.Start(new ProcessStartInfo("ping.exe", "-n 60 127.0.0.1") { CreateNoWindow = true, RedirectStandardOutput = true })!;

    private string ListPath => Path.Combine(_folder, "new", StreamGroupFile.FileName);

    [Fact]
    public void Windows_lists_the_programs_of_a_group()
    {
        nint job = CreateJobObjectW(0, 0);
        try
        {
            WindowsStreamGroupReport.Members(job).ShouldBe([]);
            AssignProcessToJobObject(job, _program.Handle).ShouldBeTrue();

            WindowsStreamGroupReport.Members(job).ShouldBe([_program.Id]);
        }
        finally
        {
            CloseHandle(job);
        }
    }

    // The gate holds a Playnite that ended (section 9 of ADR 0017): it must not look like one that holds the stream.
    [Fact]
    public void A_program_that_ended_is_not_in_the_group_even_while_someone_holds_it()
    {
        nint job = CreateJobObjectW(0, 0);
        try
        {
            AssignProcessToJobObject(job, _program.Handle).ShouldBeTrue();
            _program.Kill();
            _program.WaitForExit(10_000).ShouldBeTrue();

            WindowsStreamGroupReport.Members(job).ShouldNotBeNull().ShouldNotContain(_program.Id);
            WindowsStreamGroup.Identify([_program.Id], DateTimeOffset.Now.AddMinutes(-1)).ShouldBeEmpty();
        }
        finally
        {
            CloseHandle(job);
        }
    }

    [Fact]
    public void The_list_goes_through_the_file_and_is_taken_away()
    {
        var report = new WindowsStreamGroupReport(ListPath);

        report.Write([5604, 27856]).ShouldBeTrue();
        report.Write([27856]).ShouldBeTrue();

        StreamGroupFile.Parse(File.ReadAllText(ListPath)).ShouldBe([27856]);
        report.Clear();
        report.Clear();
        File.Exists(ListPath).ShouldBeFalse();
    }

    [Fact]
    public void A_program_of_the_stream_is_identified_and_one_without_a_window_has_none()
    {
        StreamGroupMember member = WindowsStreamGroup.Identify([_program.Id], DateTimeOffset.Now.AddMinutes(-1)).ShouldHaveSingleItem();

        member.Process.Id.ShouldBe(_program.Id);
        member.Process.Name.ShouldBe("ping", StringCompareShould.IgnoreCase);
        member.Elevated.ShouldBeFalse();
        member.Window.ShouldBe(0);
    }

    // P2: a forged or old list never points at what was open before the stream.
    [Fact]
    public void A_program_older_than_the_gate_is_dropped() =>
        WindowsStreamGroup.Identify([_program.Id], DateTimeOffset.Now.AddMinutes(1)).ShouldBeEmpty();

    [Fact]
    public void An_id_nobody_has_is_dropped() => WindowsStreamGroup.Identify([int.MaxValue], DateTimeOffset.MinValue.AddDays(1)).ShouldBeEmpty();

    [Fact]
    public void Without_a_gate_opened_by_Sunshine_nothing_is_asked_and_there_is_no_answer()
    {
        var group = new WindowsStreamGroup(ListPath);

        group.Read().ShouldBeNull();
        group.Ask().ShouldBeFalse();
    }

    public void Dispose()
    {
        _program.Kill();
        _program.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    [LibraryImport("kernel32.dll")]
    private static partial nint CreateJobObjectW(nint attributes, nint name);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AssignProcessToJobObject(nint job, nint process);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);
}
