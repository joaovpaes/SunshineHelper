using Shouldly;
using SunshineHelper.Application.Shortcuts;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Shortcuts;

public class ShortcutsEditorTests
{
    private static KeyShortcut Item(string id, params string[] keys) => new() { Id = id, Keys = keys };

    [Fact]
    public void Keys_come_out_in_the_written_order()
    {
        ShortcutsEditor.KeysFrom(ctrl: true, alt: true, shift: true, win: true, "f4").ShouldBe(["Ctrl", "Alt", "Shift", "Win", "F4"]);
        ShortcutsEditor.KeysFrom(ctrl: false, alt: true, shift: false, win: false, "Tab").ShouldBe(["Alt", "Tab"]);
    }

    [Fact]
    public void Without_a_main_key_only_the_modifiers_remain()
    {
        ShortcutsEditor.KeysFrom(ctrl: true, alt: false, shift: false, win: false, null).ShouldBe(["Ctrl"]);
        ShortcutsEditor.KeysFrom(ctrl: false, alt: false, shift: false, win: false, "Nope").ShouldBeEmpty();
    }

    [Fact]
    public void New_id_skips_the_ones_in_use()
    {
        ShortcutsEditor.NewId([]).ShouldBe("custom1");
        ShortcutsEditor.NewId([Item("custom1", "A"), Item("custom3", "B")]).ShouldBe("custom2");
    }

    [Fact]
    public void Upsert_adds_a_new_one_at_the_end()
    {
        var result = ShortcutsEditor.Upsert([Item("a", "A")], Item("b", "B"));

        result.Select(s => s.Id).ShouldBe(["a", "b"]);
    }

    [Fact]
    public void Upsert_replaces_the_one_with_the_same_id()
    {
        var result = ShortcutsEditor.Upsert([Item("a", "A"), Item("b", "B")], Item("a", "Ctrl", "Z"));

        result.Count.ShouldBe(2);
        result[0].Keys.ShouldBe(["Ctrl", "Z"]);
    }

    [Fact]
    public void Remove_drops_only_that_id()
    {
        ShortcutsEditor.Remove([Item("a", "A"), Item("b", "B")], "a").Select(s => s.Id).ShouldBe(["b"]);
        ShortcutsEditor.Remove([Item("a", "A")], "zzz").Count.ShouldBe(1);
    }

    [Fact]
    public void Move_swaps_with_the_neighbour_and_stops_at_the_ends()
    {
        var list = new[] { Item("a", "A"), Item("b", "B"), Item("c", "C") };

        ShortcutsEditor.Move(list, "b", -1).Select(s => s.Id).ShouldBe(["b", "a", "c"]);
        ShortcutsEditor.Move(list, "b", 1).Select(s => s.Id).ShouldBe(["a", "c", "b"]);
        ShortcutsEditor.Move(list, "a", -1).Select(s => s.Id).ShouldBe(["a", "b", "c"]);
        ShortcutsEditor.Move(list, "c", 1).Select(s => s.Id).ShouldBe(["a", "b", "c"]);
        ShortcutsEditor.Move(list, "x", 1).Select(s => s.Id).ShouldBe(["a", "b", "c"]);
    }

    [Fact]
    public void A_typed_name_is_trimmed_and_kept()
    {
        ShortcutsEditor.NameToStore("  Tarefas ", "custom1", out bool missing).ShouldBe("Tarefas");
        missing.ShouldBeFalse();
    }

    [Fact]
    public void A_blank_name_on_a_factory_shortcut_goes_back_to_the_factory_name()
    {
        ShortcutsEditor.NameToStore("   ", "escape", out bool missing).ShouldBeNull();
        missing.ShouldBeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void A_blank_name_on_another_shortcut_is_missing(string? typed)
    {
        ShortcutsEditor.NameToStore(typed, "custom1", out bool missing).ShouldBeNull();
        missing.ShouldBeTrue();
    }

    [Fact]
    public void Factory_ids_are_recognised()
    {
        ShortcutsEditor.IsFactoryId("closeWindow").ShouldBeTrue();
        ShortcutsEditor.IsFactoryId("custom1").ShouldBeFalse();
    }
}
