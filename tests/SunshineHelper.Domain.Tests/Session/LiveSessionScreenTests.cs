using Shouldly;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Session;

/// <summary>REF9d (ADR 0069): how long the store that came to the front, and what the app itself shows, are known.</summary>
public class LiveSessionScreenTests
{
    private static LiveSession Streaming() => LiveSessionRule.StreamStarting(LiveSession.Empty, "Tablet", "Sofá", curtain: true);

    private static LiveSession SteamInFront() => LiveSessionRule.StoreInFront(Streaming(), CurtainLauncher.Steam, 3000);

    private static LiveSession SteamHidden() => LiveSessionRule.StoreHidden(Streaming(), CurtainLauncher.Steam, 3000);

    private static LiveSession Showing(LiveScreens screens) => LiveSessionRule.ScreenChanged(Streaming(), screens, shown: true);

    [Fact]
    public void Before_the_first_stream_no_store_was_seen_and_the_app_shows_nothing()
    {
        LiveSession.Empty.Store.ShouldBeNull();
        LiveSession.Empty.Screens.ShouldBe(LiveScreens.None);
    }

    [Fact]
    public void A_store_in_front_says_which_one_and_its_window()
    {
        SteamInFront().ShouldBe(Streaming() with { Store = new LiveStoreFacts(CurtainLauncher.Steam, 3000, LiveStorePlace.InFront) });
    }

    [Fact]
    public void A_store_the_curtain_hid_keeps_its_window_to_be_brought_back()
    {
        LiveSession hidden = Streaming() with { Store = new LiveStoreFacts(CurtainLauncher.Steam, 3000, LiveStorePlace.Hidden) };

        SteamHidden().ShouldBe(hidden);
        LiveSessionRule.StoreHidden(SteamInFront(), CurtainLauncher.Steam, 3000).ShouldBe(hidden);
        LiveSessionRule.StoreInFront(hidden, CurtainLauncher.Steam, 3000).ShouldBe(SteamInFront());
    }

    [Fact]
    public void The_store_known_is_the_last_one_that_came()
    {
        LiveSessionRule.StoreInFront(SteamHidden(), CurtainLauncher.Ea, 3100).Store
            .ShouldBe(new LiveStoreFacts(CurtainLauncher.Ea, 3100, LiveStorePlace.InFront));
    }

    // Rule 6 of the ADR: the person closed it, minimized it, or something else came over it. Nobody knows.
    [Theory]
    [InlineData("store left the front")]
    [InlineData("curtain gone")]
    public void A_store_that_was_in_front_can_be_anywhere_after(string what)
    {
        LiveSessionEvents.After(SteamInFront(), what).Store.ShouldBe(new LiveStoreFacts(CurtainLauncher.Steam, 3000, Place: null));
    }

    [Theory]
    [InlineData("store left the front")]
    [InlineData("curtain gone")]
    public void A_hidden_store_stays_hidden_after(string what)
    {
        LiveSessionEvents.After(SteamHidden(), what).ShouldBe(SteamHidden());
    }

    [Fact]
    public void Only_the_curtain_looks_at_the_stores()
    {
        LiveSession both = LiveSessionRule.ScreenChanged(SteamInFront(), LiveScreens.Overlay, shown: true);

        LiveSessionRule.ScreenChanged(both, LiveScreens.Overlay, shown: false).ShouldBe(SteamInFront());
    }

    [Fact]
    public void No_store_in_front_says_nothing_when_none_was_seen()
    {
        LiveSessionRule.StoreLeftFront(Streaming()).ShouldBe(Streaming());
    }

    [Fact]
    public void The_store_is_known_until_the_stream_ends_or_another_starts()
    {
        LiveSessionEvents.Where(SteamHidden(), known => known.Store is null).ShouldBe(["stream starting", "stream ended"]);
    }

    [Fact]
    public void Several_screens_can_be_up_and_each_one_leaves_on_its_own()
    {
        LiveSession both = LiveSessionRule.ScreenChanged(Showing(LiveScreens.Curtain), LiveScreens.Overlay, shown: true);
        both.Screens.ShouldBe(LiveScreens.Curtain | LiveScreens.Overlay);

        LiveSessionRule.ScreenChanged(both, LiveScreens.Curtain, shown: false).Screens.ShouldBe(LiveScreens.Overlay);
        LiveSessionRule.ScreenChanged(both, LiveScreens.Overlay, shown: false).Screens.ShouldBe(LiveScreens.Curtain);
    }

    [Fact]
    public void The_same_answer_again_changes_nothing()
    {
        LiveSession curtain = Showing(LiveScreens.Curtain);

        LiveSessionRule.ScreenChanged(curtain, LiveScreens.Curtain, shown: true).ShouldBe(curtain);
        LiveSessionRule.ScreenChanged(curtain, LiveScreens.CloseGameAlert, shown: false).ShouldBe(curtain);
    }

    // The curtain of an ending session and the card with its result are still up when the stream is over.
    [Fact]
    public void Only_who_shows_a_screen_says_it_went()
    {
        const LiveScreens All = LiveScreens.Curtain | LiveScreens.Overlay | LiveScreens.CloseGameAlert | LiveScreens.ControllerWait;

        LiveSessionEvents.Where(Showing(All), known => known.Screens != All).ShouldBe(["curtain gone", "overlay gone"]);
    }
}
