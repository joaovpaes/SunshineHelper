using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

public class ShortcutsModelTests
{
    private static ShortcutsModel Model() => new(ShortcutsSettings.FactoryDefaults);

    [Fact]
    public void Starts_on_the_first_shortcut()
    {
        Model().SelectedIndex.ShouldBe(0);
    }

    [Fact]
    public void Down_and_up_move_and_stop_at_the_ends()
    {
        var model = Model();

        model.Handle(NavInput.Up).ShouldBe(ShortcutsRequest.None);
        model.SelectedIndex.ShouldBe(0);

        for (int i = 0; i < 10; i++)
        {
            model.Handle(NavInput.Down);
        }

        model.SelectedIndex.ShouldBe(3);
        model.Handle(NavInput.Up);
        model.SelectedIndex.ShouldBe(2);
    }

    [Fact]
    public void A_asks_to_send_the_selected_shortcut()
    {
        var model = Model();
        model.Handle(NavInput.Down);

        model.Handle(NavInput.Confirm).ShouldBe(ShortcutsRequest.Send);

        model.ToSend.ShouldNotBeNull();
        model.ToSend.Id.ShouldBe("switchWindow");
    }

    [Fact]
    public void The_next_press_clears_what_was_asked()
    {
        var model = Model();
        model.Handle(NavInput.Confirm);

        model.Handle(NavInput.Down);

        model.ToSend.ShouldBeNull();
    }

    [Fact]
    public void B_goes_back()
    {
        Model().Handle(NavInput.Back).ShouldBe(ShortcutsRequest.Back);
    }

    [Fact]
    public void With_an_empty_list_A_and_the_arrows_do_nothing()
    {
        var model = new ShortcutsModel([]);

        model.Handle(NavInput.Confirm).ShouldBe(ShortcutsRequest.None);
        model.Handle(NavInput.Down).ShouldBe(ShortcutsRequest.None);
        model.Handle(NavInput.Up).ShouldBe(ShortcutsRequest.None);
        model.SelectedIndex.ShouldBe(0);
        model.ToSend.ShouldBeNull();
    }

    [Fact]
    public void Other_presses_do_nothing()
    {
        Model().Handle(NavInput.Left).ShouldBe(ShortcutsRequest.None);
    }
}
