using Plugin.Maui.Spine.Services;
using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

/// <summary>The way back from a tab that code switched to.</summary>
public class TabReturnTests
{
    private sealed class Home;
    private sealed class Map;
    private sealed class Settings;

    [Fact]
    public void A_switch_in_code_remembers_the_tab_it_left()
    {
        var back = new TabReturn();
        back.Switched(typeof(Home), typeof(Map));

        Assert.Equal(typeof(Home), back.Target(typeof(Map)));
    }

    [Fact]
    public void There_is_no_way_back_from_another_tab_than_the_one_switched_to()
    {
        var back = new TabReturn();
        back.Switched(typeof(Home), typeof(Map));

        Assert.Null(back.Target(typeof(Settings)));
        Assert.Null(back.Target(typeof(Home)));
        Assert.Null(back.Target(null));
    }

    [Fact]
    public void Nothing_is_remembered_before_a_switch_or_after_it_was_used()
    {
        var back = new TabReturn();
        Assert.Null(back.Target(typeof(Map)));

        back.Switched(typeof(Home), typeof(Map));
        back.Clear();

        Assert.Null(back.Target(typeof(Map)));
    }

    [Fact]
    public void A_switch_to_the_tab_already_shown_keeps_the_way_back()
    {
        var back = new TabReturn();
        back.Switched(typeof(Home), typeof(Map));
        back.Switched(typeof(Map), typeof(Map));

        Assert.Equal(typeof(Home), back.Target(typeof(Map)));
    }

    [Fact]
    public void A_second_switch_goes_back_one_step()
    {
        var back = new TabReturn();
        back.Switched(typeof(Home), typeof(Map));
        back.Switched(typeof(Map), typeof(Settings));

        Assert.Equal(typeof(Map), back.Target(typeof(Settings)));
        Assert.Null(back.Target(typeof(Map)));
    }

    [Fact]
    public void A_switch_without_a_tab_host_before_it_remembers_nothing()
    {
        var back = new TabReturn();
        back.Switched(null, typeof(Map));

        Assert.Null(back.Target(typeof(Map)));
    }
}
