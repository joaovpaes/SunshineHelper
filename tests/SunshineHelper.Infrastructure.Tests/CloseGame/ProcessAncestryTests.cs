using System.Diagnostics;
using Shouldly;
using SunshineHelper.Infrastructure.CloseGame;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.CloseGame;

public sealed class ProcessAncestryTests
{
    private static readonly Dictionary<int, (int ParentId, string Name)> _healthy = new()
    {
        [4] = (0, "System"),
        [77] = (4, "sunshine"),
        [900] = (77, "Playnite.FullscreenApp"),
        [1234] = (900, "bravo"),
    };

    private static long? Start(int id) => id switch
    {
        4 => 1,
        77 => 10,
        900 => 20,
        1234 => 30,
        5000 => 40,
        _ => null,
    };

    [Fact]
    public void Walks_up_to_sunshine()
    {
        ProcessAncestry.Describe(1234, _healthy, Start)
            .ShouldBe("ancestry: bravo 1234 <- Playnite.FullscreenApp 900 <- sunshine 77");
    }

    [Fact]
    public void Says_where_a_parent_is_gone()
    {
        var all = new Dictionary<int, (int ParentId, string Name)>(_healthy) { [1234] = (5678, "bravo") };

        ProcessAncestry.Describe(1234, all, Start).ShouldBe("ancestry: bravo 1234 <- 5678 (gone)");
    }

    // Section 9 of ADR 0017: the first Playnite (900) opened the second (950) and ended; the gate still holds it.
    [Fact]
    public void Follows_a_parent_that_ended_while_Windows_still_tells()
    {
        var all = new Dictionary<int, (int ParentId, string Name)>(_healthy) { [950] = (900, "Playnite.FullscreenApp"), [1234] = (950, "bravo") };
        all.Remove(900);

        ProcessAncestry.Describe(1234, all, id => id == 950 ? 25 : Start(id), id => id == 900 ? 77 : null)
            .ShouldBe("ancestry: bravo 1234 <- Playnite.FullscreenApp 950 <- 900 (ended) <- sunshine 77");
    }

    [Fact]
    public void An_ended_parent_newer_than_its_child_is_not_the_real_one()
    {
        var all = new Dictionary<int, (int ParentId, string Name)>(_healthy) { [1234] = (5000, "bravo") };

        ProcessAncestry.Describe(1234, all, Start, id => id == 5000 ? 77 : null)
            .ShouldBe("ancestry: bravo 1234 <- 5000 (ended) (started after its child: not the real parent)");
    }

    [Fact]
    public void Only_a_process_that_ended_and_is_still_held_has_an_ended_parent()
    {
        ProcessAncestry.EndedParentOf(Environment.ProcessId).ShouldBeNull();
        ProcessAncestry.EndedParentOf(int.MaxValue - 3).ShouldBeNull();
        using var held = Process.Start(new ProcessStartInfo("cmd.exe", "/c exit") { CreateNoWindow = true })!;
        held.WaitForExit(10_000).ShouldBeTrue();

        ProcessAncestry.EndedParentOf(held.Id).ShouldBe(Environment.ProcessId);
    }

    [Fact]
    public void A_parent_newer_than_its_child_is_not_the_real_one()
    {
        var all = new Dictionary<int, (int ParentId, string Name)>(_healthy) { [1234] = (5000, "bravo"), [5000] = (4, "notepad") };

        ProcessAncestry.Describe(1234, all, Start)
            .ShouldBe("ancestry: bravo 1234 <- notepad 5000 (started after its child: not the real parent)");
    }

    [Fact]
    public void A_launcher_started_by_hand_shows_its_real_family()
    {
        var all = new Dictionary<int, (int ParentId, string Name)>(_healthy) { [900] = (300, "Playnite.FullscreenApp"), [300] = (4, "explorer") };

        ProcessAncestry.Describe(1234, all, _ => null)
            .ShouldBe("ancestry: bravo 1234 <- Playnite.FullscreenApp 900 <- explorer 300 <- System 4 <- no parent");
    }

    [Fact]
    public void An_unknown_process_has_no_line()
    {
        ProcessAncestry.Describe(42, _healthy, Start).ShouldBeNull();
    }

    [Fact]
    public void Reads_the_real_list_for_this_process()
    {
        ProcessAncestry.Describe(Environment.ProcessId).ShouldNotBeNull().ShouldStartWith("ancestry: ");
    }
}
