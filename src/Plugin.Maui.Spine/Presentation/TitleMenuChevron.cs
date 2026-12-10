using Plugin.Maui.Spine.Svg;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// The chevron after a title that opens a <see cref="Core.ViewModelBase.TitleMenu"/>: Spine's chevron-down glyph, sized
/// to the title's font. Its SVG is cropped close to the stroke, so the image is the glyph and the gap is real room.
/// </summary>
internal static class TitleMenuChevron
{
    /// <summary>The glyph: the path of Spine's <c>ChevronDown.svg</c>, moved into a view box just around its stroke.</summary>
    public const string Glyph = "titlemenuchevron.svg";

    // The view box is 30 × 17.5 units and the chevron's path 25 × 12.5 of them.
    private const double ViewBoxWidth = 30, ViewBoxHeight = 17.5, PathHeight = 12.5;

    /// <summary>The chevron's height as a share of the title's capitals, as UIKit's title menu chevron stands.</summary>
    private const double CapShare = 0.5;

    /// <summary>A capital's height as a share of the font size, close enough for San Francisco, Roboto and Segoe.</summary>
    private const double CapHeight = 0.7;

    /// <summary>The image's size for a title of <paramref name="fontSize"/>.</summary>
    public static Size Size(double fontSize)
    {
        var unit = CapShare * CapHeight * fontSize / PathHeight;
        return new(Math.Round(ViewBoxWidth * unit, 1), Math.Round(ViewBoxHeight * unit, 1));
    }

    /// <summary>The room between the title's text and the chevron.</summary>
    public static double Gap(double fontSize) => Math.Round(0.2 * fontSize, 1);

    /// <summary>
    /// What the chevron's stroke is multiplied by: about a ninth of the font size for a bold title, as heavy as its
    /// letters' stems, and lighter for a regular one.
    /// </summary>
    public static float LineWidthScale(double fontSize, FontAttributes attributes)
    {
        var unit = CapShare * CapHeight * fontSize / PathHeight;
        var stroke = (attributes.HasFlag(FontAttributes.Bold) ? 0.11 : 0.08) * fontSize;
        return (float)(stroke / (2 * unit));
    }

    /// <summary>
    /// The chevron as a PNG at the screen's scale, for a title drawn by the platform's own label (the large title):
    /// <see cref="Size"/> points, in <paramref name="tint"/>.
    /// </summary>
    public static byte[]? Png(IServiceProvider services, double fontSize, FontAttributes attributes, Color tint)
    {
        var size = Size(fontSize);
        var name = services.GetService<ResourceNameCache>()?.Resolve(Glyph) ?? Glyph;
        if (SvgBitmapLoader.LoadFromEmbedded(name, size.Width, size.Height, tint, Thickness.Zero,
                lineWidthScale: LineWidthScale(fontSize, attributes), roundLineEnds: true) is not IStreamImageSource source)
            return null;

        // The rendered PNG is already in memory; the task is complete.
        using var stream = source.GetStreamAsync(CancellationToken.None).GetAwaiter().GetResult();
        if (stream is null)
            return null;

        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    /// <summary>How much the title is dimmed while the finger is on it, as a UIKit bar button is.</summary>
    public const double PressedOpacity = 0.35;
}
