using Xunit;

namespace Plugin.Maui.Spine.Controls.Tests;

public class HeroCollapseTests
{
    [Fact]
    public void CompactHeight_is_the_default_without_a_header_bar() =>
        Assert.Equal(42, HeroCollapse.CompactHeight(isSet: false, minHeight: 42, headerBarHeight: null));

    [Fact]
    public void CompactHeight_follows_the_header_bar() =>
        Assert.Equal(106, HeroCollapse.CompactHeight(isSet: false, minHeight: 42, headerBarHeight: 106));

    [Fact]
    public void CompactHeight_set_by_the_page_wins() =>
        Assert.Equal(60, HeroCollapse.CompactHeight(isSet: true, minHeight: 60, headerBarHeight: 106));

    [Fact]
    public void CompactHeight_ignores_a_bar_without_height() =>
        Assert.Equal(42, HeroCollapse.CompactHeight(isSet: false, minHeight: 42, headerBarHeight: 0));

    [Theory]
    [InlineData(320, 320, 0)]
    [InlineData(320, 213, 0.5)]
    [InlineData(320, 106, 1)]
    [InlineData(320, 400, 0)]   // pulled past the top
    [InlineData(320, 50, 1)]
    [InlineData(320, -1, 0)]    // before the first layout
    public void Progress_runs_from_open_to_compact(double max, double current, double expected) =>
        Assert.Equal(expected, HeroCollapse.Progress(max, current, collapseZone: 214));

    [Fact]
    public void Progress_is_zero_without_a_collapse_zone() =>
        Assert.Equal(0, HeroCollapse.Progress(100, 100, collapseZone: 0));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(0.5, 1)]
    [InlineData(0.85, 0)]
    [InlineData(1, 0)]
    public void Title_is_out_before_the_bars_title_arrives(double progress, double expected) =>
        Assert.Equal(expected, HeroCollapse.TitleOpacity(progress, underHeaderBar: true), 3);

    [Fact]
    public void Title_stays_without_a_header_bar() =>
        Assert.Equal(1, HeroCollapse.TitleOpacity(1, underHeaderBar: false));
}
