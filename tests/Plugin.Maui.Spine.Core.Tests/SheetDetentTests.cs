using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

/// <summary>The strings a sheet names its detents with, and the app's defaults behind a sheet that names none.</summary>
public class SheetDetentTests
{
    [Theory]
    [InlineData("Compact", 0.25)]
    [InlineData("Medium", 0.5)]
    [InlineData("Expanded", 0.85)]
    [InlineData("FullScreen", 1.0)]
    [InlineData("75%", 0.75)]
    [InlineData(" 45% ", 0.45)]
    public void A_name_or_a_percentage_is_a_share_of_the_height(string spec, double share)
    {
        Assert.True(SheetDetent.TryParse(spec, out var detent));
        Assert.Equal(share, detent!.Percentage);
        Assert.False(detent.IsFitContent);
    }

    [Fact]
    public void Pixels_are_an_absolute_height()
    {
        Assert.True(SheetDetent.TryParse("300px", out var detent));
        Assert.Equal(300, detent!.AbsoluteHeight);
    }

    [Fact]
    public void FitContent_is_neither_a_share_nor_a_height()
    {
        Assert.True(SheetDetent.TryParse(SheetDetent.FitContent, out var detent));
        Assert.Same(SheetDetent.FitContentDetent, detent);
        Assert.True(detent!.IsFitContent);
        Assert.False(detent.IsPercentage);
        Assert.False(detent.IsAbsolute);
        Assert.Equal("FitContent", detent.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Tall")]
    [InlineData("0%")]
    [InlineData("101%")]
    [InlineData("-5px")]
    public void Anything_else_does_not_parse(string? spec) =>
        Assert.False(SheetDetent.TryParse(spec, out _));

    [Fact]
    public void A_sheet_and_an_app_that_say_nothing_give_medium()
    {
        var (allowed, initial) = SheetDetent.WithDefaults([], "", [], "");
        var (detents, selected) = SheetDetent.Resolve(allowed, initial);

        Assert.Equal([SheetDetent.MediumDetent], detents);
        Assert.Same(SheetDetent.MediumDetent, selected);
    }

    [Fact]
    public void A_sheet_that_says_nothing_takes_the_apps_detents_and_initial_detent()
    {
        var (allowed, initial) = SheetDetent.WithDefaults([], "", [SheetDetent.Medium, SheetDetent.FullScreen], SheetDetent.FullScreen);
        var (detents, selected) = SheetDetent.Resolve(allowed, initial);

        Assert.Equal([SheetDetent.MediumDetent, SheetDetent.FullScreenDetent], detents);
        Assert.Same(SheetDetent.FullScreenDetent, selected);
    }

    [Fact]
    public void A_sheet_with_its_own_detents_does_not_take_the_apps_initial_detent()
    {
        var (allowed, initial) = SheetDetent.WithDefaults([SheetDetent.FitContent], "", [SheetDetent.Medium, SheetDetent.FullScreen], SheetDetent.FullScreen);
        var (detents, selected) = SheetDetent.Resolve(allowed, initial);

        Assert.Equal([SheetDetent.FitContentDetent], detents);
        Assert.Same(SheetDetent.FitContentDetent, selected);
    }

    [Fact]
    public void A_sheets_own_initial_detent_wins_over_the_apps()
    {
        var (allowed, initial) = SheetDetent.WithDefaults([], SheetDetent.Medium, [SheetDetent.Medium, SheetDetent.FullScreen], SheetDetent.FullScreen);

        Assert.Equal([SheetDetent.Medium, SheetDetent.FullScreen], allowed);
        Assert.Equal(SheetDetent.Medium, initial);
    }

    [Fact]
    public void Entries_that_do_not_parse_are_left_out_and_the_first_is_selected()
    {
        var (detents, selected) = SheetDetent.Resolve(["Tall", "75%", SheetDetent.Expanded], "nonsense");

        Assert.Equal(2, detents.Count);
        Assert.Equal(0.75, detents[0].Percentage);
        Assert.Same(detents[0], selected);
    }
}
