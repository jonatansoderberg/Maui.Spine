using Plugin.Maui.Spine.Presentation;
using Plugin.Maui.Spine.Svg;

namespace Plugin.Maui.Spine.Core;

/// <summary>The standard sizes of an icon button: an <see cref="ImageButton"/> that shows one SVG glyph.</summary>
public enum SpineIconButtonSize
{
    /// <summary>The header bar's button: its touch size (<see cref="HeaderBarConstants.Height"/>) and its glyph (<see cref="HeaderBarConstants.GlyphSize"/>).</summary>
    Regular,

    /// <summary>
    /// The header bar's compact button, a toolbar item's size (<see cref="HeaderBarConstants.CompactButtonHeight"/>,
    /// <see cref="HeaderBarConstants.CompactGlyphSize"/>): for a bar of the app's own, where the buttons sit close.
    /// </summary>
    Compact,

    /// <summary>
    /// A button inside a row or a card, one or several side by side: the platform's touch target (44 points on iOS,
    /// 48 dp on Android, 28 with the Mac idiom, 32 on Windows) around a smaller glyph than the header bar's (22
    /// points; 18 with the Mac idiom, 20 on Windows).
    /// </summary>
    Row,
}

/// <summary>
/// Styles for an <see cref="ImageButton"/> with an SVG glyph, one per <see cref="SpineIconButtonSize"/>. In XAML they
/// are application resources under the names in <see cref="Keys"/> (<c>Style="{StaticResource IconButton}"</c>),
/// which the theme service adds beside the label and button styles of <see cref="SpineStyles"/> unless the app has a
/// resource of that name; in code, <see cref="Style"/>.
/// </summary>
/// <remarks>
/// A style turns SVG on (<c>SvgImageSource.EnableSvg</c>), gives the button a transparent background, the touch size
/// and glyph size of its <see cref="SpineIconButtonSize"/>, the header bar's stroke weight, and a glyph in the text
/// colour (<see cref="SpineColors.Keys.PrimaryText"/>, read as a dynamic resource, so it follows the theme). A pressed
/// button dims where the platform has no ripple, and a disabled one is dimmed as a disabled row is. Anything set on
/// the button itself wins: <c>SvgImageSource.TintColor</c> for another colour, <c>BackgroundColor</c> for a fill,
/// which takes the header bar's shape (a circle; a rounded rectangle on Windows).
/// <para>
/// The styles are merged after the app's own resources have loaded, so an app's style cannot name one in
/// <c>BasedOn</c>: put what differs on the button, or write the app's own style with <see cref="Size"/> and
/// <see cref="GlyphSize"/>.
/// </para>
/// </remarks>
public static class SpineIconButtonStyles
{
    static readonly Dictionary<SpineIconButtonSize, Style> Styles = [];

    /// <summary>The resource names of the styles.</summary>
    public static class Keys
    {
        /// <summary><see cref="SpineIconButtonSize.Regular"/>: the header bar's button.</summary>
        public const string IconButton = nameof(IconButton);

        /// <summary><see cref="SpineIconButtonSize.Compact"/>: the header bar's compact button.</summary>
        public const string CompactIconButton = nameof(CompactIconButton);

        /// <summary><see cref="SpineIconButtonSize.Row"/>: a button inside a row.</summary>
        public const string RowIconButton = nameof(RowIconButton);
    }

    /// <summary>The side of the button's square, which is its touch target.</summary>
    public static double Size(SpineIconButtonSize size) => size switch
    {
        // The compact button belongs to bars taller than itself; on Windows the bar's own button is already smaller.
        SpineIconButtonSize.Compact => Math.Min(HeaderBarConstants.CompactButtonHeight, HeaderBarConstants.Height),
        SpineIconButtonSize.Row => PlatformValue.IsMacIdiom ? 28
            : DeviceInfo.Platform == DevicePlatform.WinUI ? 32
            : DeviceInfo.Platform == DevicePlatform.Android ? 48
            : 44,
        _ => HeaderBarConstants.Height,
    };

    /// <summary>The side of the square the glyph is drawn in, centred in the button.</summary>
    public static double GlyphSize(SpineIconButtonSize size) => size switch
    {
        SpineIconButtonSize.Compact => Math.Min(HeaderBarConstants.CompactGlyphSize, HeaderBarConstants.GlyphSize),
        SpineIconButtonSize.Row => PlatformValue.IsMacIdiom ? 18 : DeviceInfo.Platform == DevicePlatform.WinUI ? 20 : 22,
        _ => HeaderBarConstants.GlyphSize,
    };

    /// <summary>The style of an icon button of the given size.</summary>
    public static Style Style(SpineIconButtonSize size)
    {
        if (Styles.TryGetValue(size, out var cached))
            return cached;

        var android = DeviceInfo.Platform == DevicePlatform.Android;
        var side = Size(size);

        var style = new Style(typeof(ImageButton))
        {
            Setters =
            {
                new Setter { Property = SvgImageSource.EnableSvgProperty, Value = true },
                new Setter { Property = SvgImageSource.TintColorProperty, Value = new Microsoft.Maui.Controls.Internals.DynamicResource(SpineColors.Keys.PrimaryText) },
                new Setter { Property = SvgImageSource.PaddingProperty, Value = new Thickness((side - GlyphSize(size)) / 2) },
                new Setter { Property = SvgImageSource.LineWidthScaleProperty, Value = HeaderBarConstants.GlyphLineWidthScale },
                new Setter { Property = SvgImageSource.RoundLineEndsProperty, Value = true },
                new Setter { Property = VisualElement.BackgroundColorProperty, Value = Colors.Transparent },
                new Setter { Property = VisualElement.WidthRequestProperty, Value = side },
                new Setter { Property = VisualElement.HeightRequestProperty, Value = side },
                new Setter { Property = ImageButton.PaddingProperty, Value = Thickness.Zero },
                new Setter { Property = ImageButton.BorderWidthProperty, Value = 0d },
                new Setter { Property = VisualStateManager.VisualStateGroupsProperty, Value = SpineStyles.ButtonStates(dimPressed: !android) },
            },
        };

        // The header bar's shape, which a fill, Android's ripple and Windows' hover take: a circle, and WinUI's
        // rounded rectangle on Windows.
        style.Setters.Add(new Setter
        {
            Property = ImageButton.CornerRadiusProperty,
            Value = DeviceInfo.Platform == DevicePlatform.WinUI ? 4 : (int)(side / 2),
        });

        return Styles[size] = style;
    }

    /// <summary>Every style with its key, for the dictionary the theme service merges into the application resources.</summary>
    internal static IEnumerable<KeyValuePair<string, Style>> Resources() =>
    [
        new(Keys.IconButton, Style(SpineIconButtonSize.Regular)),
        new(Keys.CompactIconButton, Style(SpineIconButtonSize.Compact)),
        new(Keys.RowIconButton, Style(SpineIconButtonSize.Row)),
    ];
}
