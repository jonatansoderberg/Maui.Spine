using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Controls;

/// <summary>
/// Sizes and colours of a <see cref="ColorSwatches"/>. Set on one control through
/// <see cref="ColorSwatches.StyleOptions"/>, or app-wide as a resource keyed
/// <c>DefaultColorSwatchesStyleOptions</c>; see <see cref="SpineStyleOptions{TSelf}"/> for the chain.
/// </summary>
/// <remarks>
/// The sizes go with the rows the discs stand under: a 32-point disc in a 44-point tap target beside iOS's
/// 52-point rows, a 48 dp target on Android, and a 20-point disc beside the Mac's 38-point rows.
/// </remarks>
public class ColorSwatchesStyleOptions : SpineStyleOptions<ColorSwatchesStyleOptions>
{
    static readonly bool IsAndroid = DeviceInfo.Platform == DevicePlatform.Android;
    static readonly bool IsMac = PlatformValue.IsMacIdiom;

    /// <summary>Diameter of a disc.</summary>
    public double DiscSize { get; set; } = IsMac ? 20 : 32;

    /// <summary>Outer diameter of the ring around the selected disc.</summary>
    public double RingSize { get; set; } = IsMac ? 28 : 42;

    /// <summary>Stroke of the ring.</summary>
    public double RingThickness { get; set; } = IsMac ? 1.5 : 2;

    /// <summary>Side of the square a disc is tapped in. Never smaller than the ring.</summary>
    public double TargetSize { get; set; } = IsAndroid ? 48 : IsMac ? 30 : 44;

    /// <summary>Space between two tap targets on a line.</summary>
    public double Spacing { get; set; } = IsMac ? 2 : 4;

    /// <summary>Space between two lines of discs.</summary>
    public double LineSpacing { get; set; } = IsMac ? 2 : 4;

    /// <summary>Space above the first line and under the last.</summary>
    public double VerticalPadding { get; set; } = IsMac ? 6 : 10;

    /// <summary>Stroke of the hairline around each disc, which keeps a disc of the background's colour visible. 0 = none.</summary>
    public double OutlineThickness { get; set; } = 0.5;

    /// <summary>Opacity of the discs while the control is disabled.</summary>
    public double DisabledOpacity { get; set; } = 0.4;

    /// <summary>Colour of the ring: the text colour, so it shows around a disc of any colour.</summary>
    public Color? RingColor { get; set; }

    /// <summary>Colour of the hairline around each disc.</summary>
    public Color? OutlineColor { get; set; }

    protected override void InheritColorsFrom(ColorSwatchesStyleOptions source)
    {
        RingColor ??= source.RingColor;
        OutlineColor ??= source.OutlineColor;
    }

    protected override void ApplyThemeDefaults(AppTheme theme)
    {
        bool dark = theme == AppTheme.Dark;
        RingColor ??= dark ? Colors.White : Color.FromArgb("#1C1C1E");
        OutlineColor ??= Color.FromArgb(dark ? "#22FFFFFF" : "#22000000");
    }
}
