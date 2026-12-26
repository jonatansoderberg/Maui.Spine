using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// A rectangle with the corners iOS draws, for a <see cref="Border"/>'s <see cref="Border.StrokeShape"/>. The bend begins
/// further out than the radius and tightens evenly, so there is no joint to see between the straight side and the
/// corner, as there is with a quarter of a circle (<see cref="Microsoft.Maui.Controls.Shapes.RoundRectangle"/>).
/// </summary>
/// <remarks>
/// Drawn the same on every platform. Where there is not room for the longer bend the corner goes over to a circle's, a
/// little at a time, so a radius of half the height is a true capsule. What Spine draws over a view (the material, a
/// pressed row, a focus ring, a skeleton) follows it as it follows a
/// <see cref="Microsoft.Maui.Controls.Shapes.RoundRectangle"/>.
/// <see cref="Plugin.Maui.Spine.Extensions.ContinuousCornersExtension"/> is the short way to write it in XAML.
/// </remarks>
/// <example>
/// <code>
/// &lt;Border StrokeShape="{ContinuousCorners 22}" /&gt;
///
/// &lt;Border&gt;
///     &lt;Border.StrokeShape&gt;
///         &lt;ContinuousRoundRectangle CornerRadius="22,22,0,0" /&gt;
///     &lt;/Border.StrokeShape&gt;
/// &lt;/Border&gt;
/// </code>
/// </example>
public sealed class ContinuousRoundRectangle : VisualElement, IShape, IRoundedShape
{
    // Not a Shape: a border in MAUI 11 asks a Shape for its path without telling how large it is (GetPath, by way of an
    // interface that is not open), and gets nothing from one that has never been laid out. A VisualElement still gets
    // the border's binding context, and the border hears when the radius changes.

    /// <summary>Bindable property for <see cref="CornerRadius"/>.</summary>
    public static readonly BindableProperty CornerRadiusProperty = BindableProperty.Create(
        nameof(CornerRadius), typeof(CornerRadius), typeof(ContinuousRoundRectangle), new CornerRadius());

    /// <summary>The radius of the corners: one for all, or one for each.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    PathF IShape.PathForBounds(Rect bounds) => PathIn(bounds, CornerRadius);

    /// <summary>How far from the corner the bend begins, in radii, when it has all the room it wants. Measured from SwiftUI's.</summary>
    internal const double Reach = 1.52866;

    // One corner of radius 1 with the corner itself in 0,0, from the side it comes in on to the one it leaves by: where
    // it starts, then three curves of two control points and an end each. Once as iOS draws it and once as the same
    // three curves on a circle.
    static readonly (double Out, double In)[] Continuous =
    [
        (0, 1.52866),
        (0, 1.08849), (0, 0.86841), (0.07491, 0.63149),
        (0.16906, 0.37282), (0.37282, 0.16906), (0.63149, 0.07491),
        (0.86841, 0), (1.08849, 0), (1.52866, 0),
    ];

    static readonly (double Out, double In)[] Circular = OnCircle(Math.Asin(1 - 0.63149));

    /// <summary>A quarter of a circle as three curves, the first and the last of them <paramref name="angle"/> long.</summary>
    static (double, double)[] OnCircle(double angle)
    {
        var points = new List<(double, double)> { (0, 1) };
        double[] stops = [0, angle, Math.PI / 2 - angle, Math.PI / 2];
        for (var i = 0; i < 3; i++)
        {
            var (from, to) = (stops[i], stops[i + 1]);
            var pull = 4.0 / 3 * Math.Tan((to - from) / 4);
            points.Add((1 - Math.Cos(from) + pull * Math.Sin(from), 1 - Math.Sin(from) - pull * Math.Cos(from)));
            points.Add((1 - Math.Cos(to) - pull * Math.Sin(to), 1 - Math.Sin(to) + pull * Math.Cos(to)));
            points.Add((1 - Math.Cos(to), 1 - Math.Sin(to)));
        }

        return [.. points];
    }

    /// <summary>The rectangle <paramref name="bounds"/> with these corners, clockwise from the top left.</summary>
    internal static PathF PathIn(Rect bounds, CornerRadius radius)
    {
        var path = new PathF();
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return path;

        // Clockwise: the corner, and the directions from it back along the side the line comes in on and out along the next.
        (double X, double Y, double InX, double InY, double OutX, double OutY)[] corners =
        [
            (bounds.Left, bounds.Top, 0, 1, 1, 0),
            (bounds.Right, bounds.Top, -1, 0, 0, 1),
            (bounds.Right, bounds.Bottom, 0, -1, -1, 0),
            (bounds.Left, bounds.Bottom, 1, 0, 0, -1),
        ];
        double[] sides = [bounds.Width, bounds.Height, bounds.Width, bounds.Height];   // the side after each corner
        double[] radii = [radius.TopLeft, radius.TopRight, radius.BottomRight, radius.BottomLeft];

        // Radii that do not fit on a side shrink together, as CSS and UIKit have it.
        var fit = 1.0;
        for (var i = 0; i < 4; i++)
        {
            radii[i] = Math.Max(0, radii[i]);
            fit = Math.Min(fit, sides[i] / Math.Max(1e-6, radii[i] + Math.Max(0, radii[(i + 1) % 4])));
        }

        for (var i = 0; i < 4; i++)
        {
            var r = radii[i] * Math.Min(1, fit);
            var c = corners[i];
            if (r <= 0)
            {
                if (i == 0)
                    path.MoveTo((float)c.X, (float)c.Y);
                else
                    path.LineTo((float)c.X, (float)c.Y);
                continue;
            }

            // The room for the bend: this corner's share of the sides that meet in it.
            double Share(double side, double neighbour) => side * radii[i] / (radii[i] + neighbour);
            var room = Math.Min(Share(sides[i], radii[(i + 1) % 4]), Share(sides[(i + 3) % 4], radii[(i + 3) % 4]));
            var smooth = Math.Clamp((room / r - 1) / (Reach - 1), 0, 1);

            PointF At(int point)
            {
                var out_ = Circular[point].Out + (Continuous[point].Out - Circular[point].Out) * smooth;
                var in_ = Circular[point].In + (Continuous[point].In - Circular[point].In) * smooth;
                return new((float)(c.X + r * (out_ * c.OutX + in_ * c.InX)), (float)(c.Y + r * (out_ * c.OutY + in_ * c.InY)));
            }

            if (i == 0)
                path.MoveTo(At(0));
            else
                path.LineTo(At(0));
            for (var point = 1; point < 10; point += 3)
                path.CurveTo(At(point), At(point + 1), At(point + 2));
        }

        path.Close();
        return path;
    }
}
