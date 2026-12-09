using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

/// <summary>Which pages scroll under the bottom bar by default: those that leave their bottom edge to Spine.</summary>
public class BottomBarDefaultTests
{
    const PageEdges WithoutBottom = PageEdges.Top | PageEdges.Left | PageEdges.Right;

    static bool Leaves(PageEdges edges, PageEdges inset, bool edgesOnPage = false, bool insetOnPage = false,
        bool on = true) =>
        BottomBarDefault.LeavesBottomToSpine(on, edgesOnPage, edges, insetOnPage, inset);

    [Fact]
    public void A_page_that_says_nothing_scrolls_under_the_bar() =>
        Assert.True(Leaves(PageEdges.All, PageEdges.None));

    [Fact]
    public void Defaults_that_remove_only_the_bottom_edge_keep_it_on() =>
        Assert.True(Leaves(WithoutBottom, PageEdges.None));

    [Fact]
    public void Defaults_that_also_ask_for_the_bottom_inset_keep_it_on() =>
        Assert.True(Leaves(WithoutBottom, PageEdges.Bottom));

    [Fact]
    public void A_page_that_writes_what_Spine_does_keeps_it_on() =>
        Assert.True(Leaves(WithoutBottom, PageEdges.Bottom, edgesOnPage: true, insetOnPage: true));

    [Fact]
    public void A_bottom_inset_alone_keeps_it_on() =>
        Assert.True(Leaves(PageEdges.All, PageEdges.Bottom, insetOnPage: true));

    [Fact]
    public void All_edges_written_on_the_page_turn_it_off() =>
        Assert.False(Leaves(PageEdges.All, PageEdges.None, edgesOnPage: true));

    [Fact]
    public void An_empty_inset_written_on_the_page_turns_it_off() =>
        Assert.False(Leaves(WithoutBottom, PageEdges.None, edgesOnPage: true, insetOnPage: true));

    [Theory]
    [InlineData(PageEdges.None)]
    [InlineData(PageEdges.Top)]
    [InlineData(PageEdges.Left | PageEdges.Right)]
    [InlineData(PageEdges.Top | PageEdges.Bottom)]
    public void Any_other_set_of_edges_keeps_what_it_says(PageEdges edges)
    {
        Assert.False(Leaves(edges, PageEdges.None));
        Assert.False(Leaves(edges, PageEdges.Bottom, edgesOnPage: true, insetOnPage: true));
    }

    [Theory]
    [InlineData(PageEdges.Top)]
    [InlineData(PageEdges.Top | PageEdges.Bottom)]
    [InlineData(PageEdges.All)]
    public void An_inset_on_other_edges_keeps_what_it_says(PageEdges inset) =>
        Assert.False(Leaves(WithoutBottom, inset));

    [Fact]
    public void The_option_turns_it_off() =>
        Assert.False(Leaves(PageEdges.All, PageEdges.None, on: false));
}
