using Shouldly;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Transitions;

/// <summary>E25c (addendum E25 of docs/adr/0034-transicoes-sem-windows.md). The records are the ones Windows 11
/// (build 26300) wrote on 2026-12-12 while the box "Quando estiver jogando" was unchecked and checked again.</summary>
public class GameDoNotDisturbRuleTests
{
    private const string Untouched = "43 42 01 00 0A 02 01 00 2A 2A 00 00 00";

    private const string UncheckedByUser =
        "43 42 01 00 0A 02 01 00 2A 06 BB CF F6 D8 06 2A 2B 0E 5E 43 42 01 00 C2 0A 01 D2 1E 28 4D 00 69 00 63 00 72 00 "
        + "6F 00 73 00 6F 00 66 00 74 00 2E 00 51 00 75 00 69 00 65 00 74 00 48 00 6F 00 75 00 72 00 73 00 50 00 72 00 6F "
        + "00 66 00 69 00 6C 00 65 00 2E 00 50 00 72 00 69 00 6F 00 72 00 69 00 74 00 79 00 4F 00 6E 00 6C 00 79 00 CA 50 "
        + "00 00 00 00 00";

    private const string CheckedByUser =
        "43 42 01 00 0A 02 01 00 2A 06 BF CF F6 D8 06 2A 2B 0E 61 43 42 01 00 C2 0A 01 C2 14 01 D2 1E 28 4D 00 69 00 63 "
        + "00 72 00 6F 00 73 00 6F 00 66 00 74 00 2E 00 51 00 75 00 69 00 65 00 74 00 48 00 6F 00 75 00 72 00 73 00 50 00 "
        + "72 00 6F 00 66 00 69 00 6C 00 65 00 2E 00 50 00 72 00 69 00 6F 00 72 00 69 00 74 00 79 00 4F 00 6E 00 6C 00 79 "
        + "00 CA 50 00 00 00 00 00";

    [Theory]
    [InlineData(Untouched, GameDoNotDisturbState.OnByDefault)]
    [InlineData(UncheckedByUser, GameDoNotDisturbState.Off)]
    [InlineData(CheckedByUser, GameDoNotDisturbState.On)]
    public void Le_o_registro_do_Windows(string hex, GameDoNotDisturbState expected) =>
        GameDoNotDisturbRule.Read(Bytes(hex)).ShouldBe(expected);

    [Theory]
    [InlineData("")]
    [InlineData("01 02 03")]
    [InlineData("43 42 01 00 0A 02 01 00 2A 06 01")] // No inner record.
    [InlineData("43 42 01 00 0E 43 42 01 00")] // Inner record cut off.
    [InlineData("43 42 01 00 0E 43 42 01 00 C9 05 00")] // A field type this reader does not skip.
    public void Formato_estranho_fica_desconhecido(string hex) =>
        GameDoNotDisturbRule.Read(Bytes(hex)).ShouldBe(GameDoNotDisturbState.Unknown);

    [Fact]
    public void Sem_registro_fica_desconhecido() =>
        GameDoNotDisturbRule.Read(null).ShouldBe(GameDoNotDisturbState.Unknown);

    private static byte[] Bytes(string hex) => Convert.FromHexString(hex.Replace(" ", "", StringComparison.Ordinal));
}
