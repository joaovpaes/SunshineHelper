using System.Reflection;
using Shouldly;
using SunshineHelper.App.Services;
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

    /// <summary>What is on the screen is asked to the owner. The windows once asked one another, each through a function wired by
    /// hand when the app starts, and every new question needed one more (REF9d).</summary>
    [Fact]
    public void No_window_is_wired_to_another_to_know_what_is_on_the_screen()
    {
        const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        Type[] hosts = [.. typeof(AppHost).Assembly.GetTypes().Where(type => type.Name.EndsWith("Host", StringComparison.Ordinal))];
        hosts.ShouldContain(typeof(CurtainHost));

        var wired =
            from host in hosts
            from needs in host.GetFields(Own).Select(field => field.FieldType)
                .Concat(host.GetConstructors(Own).SelectMany(constructor => constructor.GetParameters()).Select(parameter => parameter.ParameterType))
            where needs == typeof(Func<bool>) || (needs != typeof(AppHost) && hosts.Contains(needs))
            select host.Name + " needs " + needs.Name;

        wired.ShouldBeEmpty();
    }
}
