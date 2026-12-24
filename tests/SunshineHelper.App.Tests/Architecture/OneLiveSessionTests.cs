using Shouldly;
using SunshineHelper.Application.Session;
using Xunit;

namespace SunshineHelper.App.Tests.Architecture;

/// <summary>What the app knows about the stream in progress has one owner (docs/adr/0069-um-so-dono-do-estado-da-sessao.md). A
/// second one would answer the same question differently, and nothing else would notice.</summary>
public sealed class OneLiveSessionTests
{
    [Fact]
    public void The_app_makes_a_single_owner_and_hands_it_to_everyone() =>
        SourceCode.FilesThatMake<LiveSessionOwner>().ShouldBe(["AppHost.cs"]);
}
