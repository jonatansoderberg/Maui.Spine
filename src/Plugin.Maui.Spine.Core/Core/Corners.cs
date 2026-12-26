using Microsoft.Maui.Controls.Shapes;

namespace Plugin.Maui.Spine.Core;

/// <summary>A shape of Spine's own that is a rectangle with rounded corners.</summary>
internal interface IRoundedShape
{
    CornerRadius CornerRadius { get; }
}

/// <summary>What Spine draws over a view (a highlight, a ring, a skeleton) follows the view's corners; this reads them.</summary>
internal static class Corners
{
    /// <summary>The corners of a rounded rectangle, MAUI's or Spine's; <see langword="null"/> for any other shape.</summary>
    public static CornerRadius? Of(IShape? shape) => shape switch
    {
        RoundRectangle round => round.CornerRadius,
        IRoundedShape rounded => rounded.CornerRadius,
        _ => null,
    };

    /// <summary>The corners of a <see cref="Border"/> with a rounded rectangle as its shape.</summary>
    public static CornerRadius? Of(VisualElement view) => view is Border { StrokeShape: { } shape } ? Of(shape) : null;

    /// <summary>Whether <paramref name="view"/> is a <see cref="Border"/> with the corners iOS draws, not a circle's.</summary>
    public static bool AreContinuous(VisualElement view) => view is Border { StrokeShape: IRoundedShape };
}
