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
        [1234] = (900, "wonder"),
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
            .ShouldBe("ancestry: wonder 1234 <- Playnite.FullscreenApp 900 <- sunshine 77");
    }

    [Fact]
    public void Says_where_a_parent_is_gone()
    {
        var all = new Dictionary<int, (int ParentId, string Name)>(_healthy) { [1234] = (5678, "wonder") };

        ProcessAncestry.Describe(1234, all, Start).ShouldBe("ancestry: wonder 1234 <- 5678 (gone)");
    }

    [Fact]
    public void A_parent_newer_than_its_child_is_not_the_real_one()
    {
        var all = new Dictionary<int, (int ParentId, string Name)>(_healthy) { [1234] = (5000, "wonder"), [5000] = (4, "notepad") };

        ProcessAncestry.Describe(1234, all, Start)
            .ShouldBe("ancestry: wonder 1234 <- notepad 5000 (started after its child: not the real parent)");
    }

    [Fact]
    public void A_launcher_started_by_hand_shows_its_real_family()
    {
        var all = new Dictionary<int, (int ParentId, string Name)>(_healthy) { [900] = (300, "Playnite.FullscreenApp"), [300] = (4, "explorer") };

        ProcessAncestry.Describe(1234, all, _ => null)
            .ShouldBe("ancestry: wonder 1234 <- Playnite.FullscreenApp 900 <- explorer 300 <- System 4 <- no parent");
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
