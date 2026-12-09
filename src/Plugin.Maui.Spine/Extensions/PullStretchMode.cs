namespace Plugin.Maui.Spine.Extensions;

/// <summary>What a view does while its page is pulled past its top (<see cref="PullStretch"/>).</summary>
public enum PullStretchMode
{
    /// <summary>The view moves down with the content, as every view does.</summary>
    None,

    /// <summary>Grows in both directions, so a picture keeps its proportions.</summary>
    Uniform,

    /// <summary>Grows in height only: a gradient or a plain surface.</summary>
    Vertical,

    /// <summary>Keeps its size and its place on the screen while the content moves down under it.</summary>
    Pinned,
}

/// <summary>
/// The side of a <see cref="PullStretchMode.Uniform"/> picture that stays on the page's edge while
/// the picture is wider than the page.
/// </summary>
public enum PullStretchAnchor
{
    /// <summary>As much goes out of view on the left as on the right.</summary>
    Center,

    /// <summary>The left edge stays; the picture's right side goes out of view.</summary>
    Left,

    /// <summary>The right edge stays; the picture's left side goes out of view.</summary>
    Right,
}

/// <summary>The transform that fills a pull of a given distance. No MAUI types, so a plain test can run it.</summary>
internal static class PullStretchTransform
{
    public static (double Scale, double ScaleY, double TranslationX, double TranslationY) For(
        PullStretchMode mode, PullStretchAnchor anchor, double width, double height, double pull)
    {
        if (pull <= 0 || mode is PullStretchMode.None)
            return (1, 1, 0, 0);

        if (mode is PullStretchMode.Pinned)
            return (1, 1, 0, -pull);

        if (height <= 0)
            return (1, 1, 0, 0);

        // The transform grows the view from its middle; half the pull back up leaves the bottom
        // edge on the content below it.
        var scale = (height + pull) / height;

        if (mode is PullStretchMode.Vertical)
            return (1, scale, 0, -pull / 2);

        // Half of what the picture gained in width is off each side; moving it by that half puts
        // all of it off the side that is not anchored.
        var gained = width * (scale - 1) / 2;

        return (scale, 1, anchor switch
        {
            PullStretchAnchor.Left => gained,
            PullStretchAnchor.Right => -gained,
            _ => 0,
        }, -pull / 2);
    }
}
