using Plugin.Maui.Spine.Extensions;
using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

public class PullStretchTransformTests
{
    const double Width = 400;
    const double Height = 300;

    // Where a view's edges are drawn: MAUI scales a view round its middle, then moves it.
    static (double Left, double Top, double Right, double Bottom) Drawn(PullStretchMode mode, PullStretchAnchor anchor, double pull)
    {
        var (scale, scaleY, x, y) = PullStretchTransform.For(mode, anchor, Width, Height, pull);
        var width = Width * scale;
        var height = Height * scale * scaleY;
        var left = (Width - width) / 2 + x;
        var top = (Height - height) / 2 + y;

        return (left, top, left + width, top + height);
    }

    [Theory]
    [InlineData(PullStretchMode.None)]
    [InlineData(PullStretchMode.Uniform)]
    [InlineData(PullStretchMode.Vertical)]
    [InlineData(PullStretchMode.Pinned)]
    public void AtRestNothingIsTransformed(PullStretchMode mode)
    {
        Assert.Equal((1, 1, 0, 0), PullStretchTransform.For(mode, PullStretchAnchor.Right, Width, Height, 0));
        Assert.Equal((1, 1, 0, 0), PullStretchTransform.For(mode, PullStretchAnchor.Right, Width, Height, -40));
    }

    [Fact]
    public void WithoutAModeThePullChangesNothing() =>
        Assert.Equal((1, 1, 0, 0), PullStretchTransform.For(PullStretchMode.None, PullStretchAnchor.Center, Width, Height, 60));

    [Theory]
    [InlineData(PullStretchMode.Uniform)]
    [InlineData(PullStretchMode.Vertical)]
    public void TheTopEdgeRisesByThePullAndTheBottomEdgeStays(PullStretchMode mode)
    {
        var drawn = Drawn(mode, PullStretchAnchor.Center, 60);

        Assert.Equal(-60, drawn.Top, 6);
        Assert.Equal(Height, drawn.Bottom, 6);
    }

    [Fact]
    public void APictureKeepsItsProportions()
    {
        var drawn = Drawn(PullStretchMode.Uniform, PullStretchAnchor.Center, 60);

        Assert.Equal(Width / Height, (drawn.Right - drawn.Left) / (drawn.Bottom - drawn.Top), 6);
    }

    [Fact]
    public void ASurfaceKeepsItsWidth()
    {
        var drawn = Drawn(PullStretchMode.Vertical, PullStretchAnchor.Right, 60);

        Assert.Equal(0, drawn.Left, 6);
        Assert.Equal(Width, drawn.Right, 6);
    }

    [Fact]
    public void CentredAsMuchIsOffEachSide()
    {
        var drawn = Drawn(PullStretchMode.Uniform, PullStretchAnchor.Center, 60);

        Assert.Equal(-40, drawn.Left, 6);
        Assert.Equal(Width + 40, drawn.Right, 6);
    }

    [Fact]
    public void AnchoredRightTheRightEdgeStaysOnThePagesEdge()
    {
        var drawn = Drawn(PullStretchMode.Uniform, PullStretchAnchor.Right, 60);

        Assert.Equal(Width, drawn.Right, 6);
        Assert.Equal(-80, drawn.Left, 6);
    }

    [Fact]
    public void AnchoredLeftTheLeftEdgeStaysOnThePagesEdge()
    {
        var drawn = Drawn(PullStretchMode.Uniform, PullStretchAnchor.Left, 60);

        Assert.Equal(0, drawn.Left, 6);
        Assert.Equal(Width + 80, drawn.Right, 6);
    }

    [Fact]
    public void PinnedItKeepsItsSizeAndMovesUpByThePull() =>
        Assert.Equal((1, 1, 0, -60), PullStretchTransform.For(PullStretchMode.Pinned, PullStretchAnchor.Right, Width, Height, 60));

    [Fact]
    public void AViewWithoutAHeightIsLeftAlone() =>
        Assert.Equal((1, 1, 0, 0), PullStretchTransform.For(PullStretchMode.Uniform, PullStretchAnchor.Center, Width, -1, 60));
}
