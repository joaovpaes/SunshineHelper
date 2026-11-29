using Shouldly;
using SunshineHelper.Domain.Keyboard;
using Xunit;

namespace SunshineHelper.Domain.Tests.Keyboard;

public class KeyCatalogTests
{
    [Theory]
    [InlineData("Ctrl", 0x11)]
    [InlineData("alt", 0x12)]
    [InlineData("Shift", 0x10)]
    [InlineData("Win", 0x5B)]
    [InlineData("F4", 0x73)]
    [InlineData("F1", 0x70)]
    [InlineData("F24", 0x87)]
    [InlineData("d", 0x44)]
    [InlineData("7", 0x37)]
    [InlineData("Esc", 0x1B)]
    [InlineData("Tab", 0x09)]
    public void Teclas_conhecidas_tem_o_codigo_do_windows(string name, int code)
    {
        KeyCatalog.VirtualKey(name).ShouldBe(code);
        KeyCatalog.IsKnown(name).ShouldBeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Hyper")]
    [InlineData("F25")]
    public void Tecla_desconhecida_nao_tem_codigo(string? name)
    {
        KeyCatalog.IsKnown(name).ShouldBeFalse();
        KeyCatalog.VirtualKey(name).ShouldBeNull();
        KeyCatalog.Canonical(name).ShouldBeNull();
    }

    [Fact]
    public void Canonical_acerta_a_caixa()
    {
        KeyCatalog.Canonical("alt").ShouldBe("Alt");
        KeyCatalog.Canonical("PAGEUP").ShouldBe("PageUp");
        KeyCatalog.Canonical("f4").ShouldBe("F4");
    }

    [Fact]
    public void So_ctrl_alt_shift_e_win_sao_modificadoras()
    {
        KeyCatalog.IsModifier("ctrl").ShouldBeTrue();
        KeyCatalog.IsModifier("Alt").ShouldBeTrue();
        KeyCatalog.IsModifier("Shift").ShouldBeTrue();
        KeyCatalog.IsModifier("Win").ShouldBeTrue();
        KeyCatalog.IsModifier("Tab").ShouldBeFalse();
        KeyCatalog.IsModifier(null).ShouldBeFalse();
    }

    [Fact]
    public void Lista_de_nomes_tem_todas_as_teclas_sem_repetir()
    {
        KeyCatalog.Names.Count.ShouldBe(20 + 26 + 10 + 24);
        KeyCatalog.Names.Distinct().Count().ShouldBe(KeyCatalog.Names.Count);
    }

    [Fact]
    public void Ordem_de_apertar_poe_as_modificadoras_primeiro()
    {
        KeyCatalog.ToPressOrder(["F4", "Alt"]).ShouldBe([0x12, 0x73]);
        KeyCatalog.ToPressOrder(["Ctrl", "Shift", "Esc"]).ShouldBe([0x11, 0x10, 0x1B]);
        KeyCatalog.ToPressOrder(["Esc"]).ShouldBe([0x1B]);
    }

    [Fact]
    public void Ordem_de_apertar_com_tecla_desconhecida_e_nula()
    {
        KeyCatalog.ToPressOrder(["Alt", "Nope"]).ShouldBeNull();
    }

    [Fact]
    public void Setas_e_win_levam_a_marca_de_tecla_estendida()
    {
        KeyCatalog.IsExtended(KeyCatalog.VirtualKey("Left")!.Value).ShouldBeTrue();
        KeyCatalog.IsExtended(KeyCatalog.VirtualKey("Win")!.Value).ShouldBeTrue();
        KeyCatalog.IsExtended(KeyCatalog.VirtualKey("Delete")!.Value).ShouldBeTrue();
        KeyCatalog.IsExtended(KeyCatalog.VirtualKey("A")!.Value).ShouldBeFalse();
        KeyCatalog.IsExtended(KeyCatalog.VirtualKey("Alt")!.Value).ShouldBeFalse();
    }

    [Theory]
    [InlineData(0x12, "Alt")]
    [InlineData(0xA4, "Alt")]
    [InlineData(0xA5, "Alt")]
    [InlineData(0xA2, "Ctrl")]
    [InlineData(0xA3, "Ctrl")]
    [InlineData(0xA0, "Shift")]
    [InlineData(0xA1, "Shift")]
    [InlineData(0x5B, "Win")]
    [InlineData(0x5C, "Win")]
    [InlineData(0x73, "F4")]
    [InlineData(0x44, "D")]
    public void Codigo_volta_para_o_nome_da_tecla(int code, string name)
    {
        KeyCatalog.NameOf(code).ShouldBe(name);
    }

    [Fact]
    public void Codigo_desconhecido_nao_tem_nome()
    {
        KeyCatalog.NameOf(0xE8).ShouldBeNull();
    }

    [Fact]
    public void Teclas_principais_nao_trazem_modificadoras()
    {
        KeyCatalog.MainKeys.ShouldNotContain("Ctrl");
        KeyCatalog.MainKeys.ShouldNotContain("Win");
        KeyCatalog.MainKeys.ShouldContain("F4");
        KeyCatalog.MainKeys.Count.ShouldBe(KeyCatalog.Names.Count - 4);
    }
}
