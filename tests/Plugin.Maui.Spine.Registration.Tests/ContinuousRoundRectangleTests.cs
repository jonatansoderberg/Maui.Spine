using Microsoft.Maui;
using Microsoft.Maui.Graphics;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Presentation;
using Xunit;

namespace Plugin.Maui.Spine.Registration.Tests;

public class ContinuousRoundRectangleTests
{
    static PathF Path(double width, double height, CornerRadius radius) =>
        ((IShape)new ContinuousRoundRectangle { CornerRadius = radius }).PathForBounds(new Rect(0, 0, width, height));

    static void Same(double expected, double actual) => Assert.InRange(actual, expected - 0.02, expected + 0.02);

    [Fact]
    public void The_bend_begins_a_radius_and_a_half_from_the_corner()
    {
        var start = Path(200, 100, 20).Points.First();

        Same(0, start.X);
        Same(20 * ContinuousRoundRectangle.Reach, start.Y);
    }

    [Fact]
    public void It_fills_its_bounds()
    {
        var bounds = Path(200, 100, 20).GetBoundsByFlattening(0.1f);

        Same(0, bounds.Left);
        Same(0, bounds.Top);
        Same(200, bounds.Right);
        Same(100, bounds.Bottom);
    }

    [Fact]
    public void A_radius_of_half_the_height_is_a_capsule()
    {
        // The left end is a half circle: every point of it as far from the middle.
        var end = Path(200, 40, 20).GetFlattenedPath(0.001f).Points.Where(point => point.X < 20).ToList();

        Assert.NotEmpty(end);
        // Flattened to short straight pieces, whose middles lie a few hundredths inside the curve.
        foreach (var point in end)
            Assert.InRange(Math.Sqrt(Math.Pow(point.X - 20, 2) + Math.Pow(point.Y - 20, 2)), 19.95, 20.01);
    }

    [Fact]
    public void Too_large_a_radius_shrinks_to_what_there_is_room_for() =>
        Assert.Equal(Path(200, 40, 20).Points.Count(), Path(200, 40, 300).Points.Count());

    [Fact]
    public void Corners_of_their_own()
    {
        var path = Path(200, 100, new CornerRadius(20, 0, 0, 0));

        Assert.Contains(path.Points, point => point is { X: 200, Y: 0 });
        Assert.Contains(path.Points, point => point is { X: 200, Y: 100 });
        Assert.DoesNotContain(path.Points, point => point is { X: 0, Y: 0 });
    }

    [Fact]
    public void Nothing_to_draw_in_no_room() => Assert.Empty(Path(0, 40, 20).Points);

    [Fact]
    public void Its_corners_are_read_as_a_round_rectangles() =>
        Assert.Equal(new CornerRadius(12), Corners.Of((IShape)new ContinuousRoundRectangle { CornerRadius = 12 }));
}
