using Shouldly;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Launcher;
using Xunit;

namespace SunshineHelper.Application.Tests.DesktopWindows;

/// <summary>E19f: the icon of a line of the Windows screen and whether it says "Frozen".</summary>
public class WindowRowLookTests
{
    private static readonly ProcessIdentity _game = new(10, "ashen_keep", DateTimeOffset.UnixEpoch);

    [Fact]
    public void The_game_this_app_froze_looks_like_a_game_and_says_so()
    {
        var look = WindowRowLook.Of(Window(_game), WindowTags.None, _game);

        look.ShouldBe(new WindowRowLook(WindowKind.Game, Frozen: true));
    }

    [Fact]
    public void A_frozen_game_is_known_by_its_process_id_and_name()
    {
        var other = _game with { Name = "Discord" };

        WindowRowLook.Of(Window(other), WindowTags.None, _game).ShouldBe(new WindowRowLook(WindowKind.Program, Frozen: false));
        WindowRowLook.Of(Window(null), WindowTags.Unknown, _game).ShouldBe(new WindowRowLook(WindowKind.Program, Frozen: false));
        WindowRowLook.Of(Window(_game), WindowTags.None, null).ShouldBe(new WindowRowLook(WindowKind.Program, Frozen: false));
    }

    [Theory]
    [InlineData(WindowTags.Launcher, WindowKind.Launcher)]
    [InlineData(WindowTags.Elevated, WindowKind.Administrator)]
    [InlineData(WindowTags.Elevated | WindowTags.Launcher, WindowKind.Administrator)]
    [InlineData(WindowTags.Minimized, WindowKind.Program)]
    public void The_icon_follows_the_marks_of_the_line(WindowTags tags, WindowKind kind) =>
        WindowRowLook.Of(Window(_game), tags, null).Kind.ShouldBe(kind);

    private static DesktopWindow Window(ProcessIdentity? process) => new(1, "Ashen Keep", process, false, false);
}
