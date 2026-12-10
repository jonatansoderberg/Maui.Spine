using Plugin.Maui.Spine.Presentation;
using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

/// <summary>Where the header bar's background starts to fade in over an overlay page.</summary>
public class HeaderBarCollapseTests
{
    const double Fade = 12;

    [Fact]
    public void A_page_with_rows_under_the_bar_gets_it_at_the_first_point() =>
        Assert.Equal(0, HeaderBarCollapse.ScrollEdgeStart(isSet: false, start: 0, collapseDistance: 150, Fade, waitsForCollapse: false));

    [Fact]
    public void A_hero_or_a_photo_gets_it_as_the_collapse_ends() =>
        Assert.Equal(138, HeaderBarCollapse.ScrollEdgeStart(isSet: false, start: 0, collapseDistance: 150, Fade, waitsForCollapse: true));

    [Fact]
    public void The_pages_own_start_wins() =>
        Assert.Equal(40, HeaderBarCollapse.ScrollEdgeStart(isSet: true, start: 40, collapseDistance: 150, Fade, waitsForCollapse: true));

    [Fact]
    public void A_collapse_shorter_than_the_fade_starts_at_the_top() =>
        Assert.Equal(0, HeaderBarCollapse.ScrollEdgeStart(isSet: false, start: 0, collapseDistance: 8, Fade, waitsForCollapse: true));
}
