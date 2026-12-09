using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Controls;

/// <summary>
/// Fonts, sizes and colours of a <see cref="SpineRow"/>. Set on one row through
/// <see cref="SpineRow.StyleOptions"/>, or app-wide as a resource keyed
/// <c>DefaultSpineRowStyleOptions</c>; see <see cref="SpineStyleOptions{TSelf}"/> for the chain.
/// </summary>
/// <remarks>
/// A colour left <see langword="null"/> follows the theme. Sizes default to each platform's own
/// list rows: on iOS 26 the 52-point rows of Settings (44 before) and 17-point text; on Android the
/// Material 3 list item, 56 dp for one line and 72 dp for two, 16 and 14 sp text; on Windows the settings card,
/// 14 and 12 point text, a 20-point glyph in the text colour and the status as a dot before the detail.
/// <para>
/// A row's icon is a grey glyph without a badge. A row that names a colour of its own
/// (<see cref="SpineRow.IconBackground"/>) gets the glyph in white on a badge of that colour, unless
/// <see cref="ShowIconBadges"/> is off. <see cref="IconBadgeColor"/> gives every row a badge.
/// </para>
/// </remarks>
public class SpineRowStyleOptions : SpineStyleOptions<SpineRowStyleOptions>
{
    static readonly bool IsAndroid = DeviceInfo.Platform == DevicePlatform.Android;
    static readonly bool IsWindows = DeviceInfo.Platform == DevicePlatform.WinUI;
    static readonly bool IsModernApple = OperatingSystem.IsIOSVersionAtLeast(26) || OperatingSystem.IsMacCatalystVersionAtLeast(26);
    // The Mac idiom draws 1:1, so the Mac gets the rows of its System Settings: 13- and 11-point text, a 22-point badge.
    static readonly bool IsMac = PlatformValue.IsMacIdiom;
    static readonly Color SystemGrey = Color.FromArgb("#8E8E93");

    /// <summary>Font of the row's text. <see langword="null"/> = the app's default font.</summary>
    public string? FontFamily { get; set; }

    public double TitleFontSize { get; set; } = SpineMetrics.BodyFontSize;
    public double DetailFontSize { get; set; } = SpineMetrics.FontSize(SpineTextStyle.Footnote);
    public double ValueFontSize { get; set; } = SpineMetrics.BodyFontSize;
    public FontAttributes TitleFontAttributes { get; set; }

    /// <summary>
    /// Size of the icon when it has no <see cref="SpineRow.IconBackground"/>. A size above a badge's glyph, so a plain
    /// glyph holds its own beside the title.
    /// </summary>
    public double IconSize { get; set; } = IsWindows ? 26 : IsMac ? 25 : 32;

    /// <summary>
    /// Margin of the SVG inside the icon's square when it has no badge. <see langword="null"/> = the canvas' own (5);
    /// 1 on Windows (in a 26-point square), so the glyph is as large as the 20-point icons of its Settings.
    /// </summary>
    public double? IconPadding { get; set; } = IsWindows ? 1 : null;

    /// <summary>
    /// Stroke of the icon when it has no badge, relative to the glyph's own. <see langword="null"/> = as drawn. Half
    /// as heavy again by default, so a grey glyph reads beside the title; a quarter on Windows, whose larger glyph is
    /// drawn in the text colour.
    /// </summary>
    public double? IconLineWidthScale { get; set; } = IsWindows ? 1.25 : 1.5;

    /// <summary>
    /// Whether a row's own <see cref="SpineRow.IconBackground"/> draws a badge behind its icon. Off on Windows, whose
    /// settings draw a plain glyph in the text colour (<see cref="IconColor"/>); the background colour is then not
    /// used. A row without a colour has no badge either way.
    /// </summary>
    public bool ShowIconBadges { get; set; } = !IsWindows;

    /// <summary>Space between the icon's square and the text: on Windows 15, so the text starts 60 points into the card as in its Settings.</summary>
    public double IconSpacing { get; set; } = IsAndroid ? 16 : IsWindows ? 15 : IsMac ? 9 : 12;

    /// <summary>
    /// Shows <see cref="SpineRow.Status"/> as a small dot before the detail line, the way macOS and Windows mark a
    /// network or a device as connected, rather than a mark at the end of the row. On by default on the Mac and
    /// Windows; iOS keeps the mark, and so does a row without a detail.
    /// </summary>
    public bool StatusAsDot { get; set; } = IsWindows || DeviceInfo.Platform == DevicePlatform.MacCatalyst;

    /// <summary>
    /// Whether a <see cref="SpineRow.Detail"/> that does not fit rolls instead of being cut with an ellipsis. On by
    /// default; a row's own <see cref="SpineRow.DetailMarquee"/> wins. Each rolling detail is a Skia canvas of its
    /// own, so an app with many long details in view at once, on Windows above all, may want it off: set it to
    /// <see langword="false"/> on the app's <c>DefaultSpineRowStyleOptions</c>.
    /// </summary>
    public bool DetailMarquee { get; set; } = true;

    /// <summary>
    /// Writes "On" or "Off" (<c>Spine.Row.On</c> / <c>Spine.Row.Off</c>) before a <see cref="Switch"/> accessory, in the
    /// title's font, as Windows Settings does. On by default on Windows; a row with a <see cref="SpineRow.Value"/> keeps it.
    /// </summary>
    public bool ShowSwitchState { get; set; } = IsWindows;

    /// <summary>
    /// Shows a <see cref="SpineRow.Menu"/> row's choice in a combo box (<see cref="DropDownColor"/>, a chevron pointing down)
    /// instead of the value and the up-and-down chevron, as Windows Settings does. On by default on Windows.
    /// </summary>
    public bool MenuAsDropDown { get; set; } = IsWindows;

    /// <summary>Fill of the combo box (<see cref="MenuAsDropDown"/>): Windows' ControlFillColorDefault.</summary>
    public Color? DropDownColor { get; set; }

    /// <summary>Stroke of the combo box: Windows' ControlStrokeColorDefault.</summary>
    public Color? DropDownBorderColor { get; set; }

    /// <summary>Diameter of the status dot (<see cref="StatusAsDot"/>).</summary>
    public double StatusDotSize { get; set; } = IsWindows ? 7 : 8;

    /// <summary>Size of the filled shape behind the icon when the row has an <see cref="SpineRow.IconBackground"/>.</summary>
    public double IconBadgeSize { get; set; } = IsAndroid ? 40 : IsMac ? 22 : 30;

    /// <summary>Size of the icon on its badge. It may be larger than the badge: the icon set draws with a margin, and the row gives up that margin rather than draw outside the badge.</summary>
    public double IconBadgeGlyphSize { get; set; } = IsAndroid ? 32 : IsMac ? 25 : 34;

    /// <summary>Corner radius of the badge: a rounded square on iOS and Windows, a circle on Android.</summary>
    public double IconBadgeCornerRadius { get; set; } = IsAndroid ? 20 : IsMac ? 5 : 7;

    /// <summary>Height of a row with one line of text.</summary>
    public double MinimumHeight { get; set; } = IsWindows ? 69 : SpineMetrics.RowHeight;

    /// <summary>Height of a row with a second line (a detail, or the value under the title).</summary>
    public double TwoLineMinimumHeight { get; set; } = IsAndroid ? 72 : IsWindows ? 69 : IsMac ? 44 : IsModernApple ? 52 : 44;

    public Thickness Padding { get; set; } = IsMac ? new(12, 6) : new(16, 8);
    public double Spacing { get; set; } = SpineMetrics.Spacing;

    /// <summary>
    /// Stroke of the chevron and the check mark, relative to the glyph's own. Heavier than an icon,
    /// like the system's <c>chevron.forward</c>.
    /// </summary>
    public double GlyphLineWidthScale { get; set; } = 2;

    /// <summary>
    /// Stroke of a <see cref="SpineRow.Menu"/> row's up-and-down chevron, relative to the glyph's own.
    /// <see langword="null"/> = a quarter heavier than <see cref="GlyphLineWidthScale"/>: the glyph is drawn smaller
    /// (Windows). Elsewhere 1.2, which reads as heavy as the chevron beside it.
    /// </summary>
    public double? MenuGlyphLineWidthScale { get; set; } = IsWindows ? null : 1.2;

    /// <summary>Opacity of a disabled row's content.</summary>
    public double DisabledOpacity { get; set; } = 0.4;

    public Color? TitleColor { get; set; }
    public Color? DetailColor { get; set; }
    public Color? ValueColor { get; set; }

    /// <summary>
    /// Tint of the icon without a badge: the system grey, the text colour on Windows.
    /// <see cref="Colors.Transparent"/> keeps the SVG's own colours.
    /// </summary>
    public Color? IconColor { get; set; }

    /// <summary>
    /// A badge colour for every row that has an icon and no <see cref="SpineRow.IconBackground"/> of its own.
    /// <see langword="null"/> (the default) = no badge: a grey glyph. Set it on the app's
    /// <c>DefaultSpineRowStyleOptions</c> to give every row a badge, Spine's own rows (the purchases section) too.
    /// </summary>
    public Color? IconBadgeColor { get; set; }

    /// <summary>Tint of the icon on its <see cref="SpineRow.IconBackground"/>.</summary>
    public Color? IconBadgeGlyphColor { get; set; }

    /// <summary>Colour of the chevron: the grey of the icons, the text colour on Windows.</summary>
    public Color? ChevronColor { get; set; }

    /// <summary>Colour of the check mark of a selected row.</summary>
    public Color? CheckColor { get; set; }

    /// <summary>Title colour of a row with <see cref="SpineRow.IsDestructive"/>: the system red, the error colour on Android.</summary>
    public Color? DestructiveColor { get; set; }

    /// <summary>Diameter of the <see cref="SpineRow.Status"/> mark.</summary>
    public double StatusSize { get; set; } = IsAndroid ? 24 : IsMac ? 17 : 22;

    /// <summary>Fill of the <see cref="SpineRowStatus.Ok"/> mark: the system green.</summary>
    public Color? StatusOkColor { get; set; }

    /// <summary>Fill of the <see cref="SpineRowStatus.NeedsAttention"/> mark: the system orange.</summary>
    public Color? StatusAttentionColor { get; set; }

    /// <summary>Colour of the check and the "!" on the status mark.</summary>
    public Color? StatusGlyphColor { get; set; }

    protected override void InheritColorsFrom(SpineRowStyleOptions source)
    {
        TitleColor ??= source.TitleColor;
        DetailColor ??= source.DetailColor;
        ValueColor ??= source.ValueColor;
        IconColor ??= source.IconColor;
        IconBadgeColor ??= source.IconBadgeColor;
        IconBadgeGlyphColor ??= source.IconBadgeGlyphColor;
        ChevronColor ??= source.ChevronColor;
        CheckColor ??= source.CheckColor;
        DestructiveColor ??= source.DestructiveColor;
        StatusOkColor ??= source.StatusOkColor;
        StatusAttentionColor ??= source.StatusAttentionColor;
        StatusGlyphColor ??= source.StatusGlyphColor;
        DropDownColor ??= source.DropDownColor;
        DropDownBorderColor ??= source.DropDownBorderColor;
    }

    protected override void ApplyThemeDefaults(AppTheme theme)
    {
        bool dark = theme == AppTheme.Dark;
        var accent = SpineColors.Accent(theme);

        // The system label colours, opaque: secondary for detail and value. Icons and the chevron share the system
        // grey, which reads on the light and the dark grouped background: the fainter tertiary grey beside a menu
        // row's up-and-down chevron (in the value's colour) read as a different colour.
        TitleColor ??= dark ? Colors.White : Colors.Black;
        if (IsWindows)
        {
            // Windows' text fill colours: secondary text, and glyphs in the text colour; success and caution fills.
            ChevronColor ??= TitleColor;
            IconColor ??= TitleColor;
            StatusOkColor ??= Color.FromArgb(dark ? "#6CCB5F" : "#0F7B0F");
            StatusAttentionColor ??= Color.FromArgb(dark ? "#FCE100" : "#9D5D00");
        }

        DetailColor ??= SpineColors.SecondaryText(theme);
        ValueColor ??= DetailColor;
        ChevronColor ??= SystemGrey;
        IconColor ??= SystemGrey;
        IconBadgeGlyphColor ??= Colors.White;
        CheckColor ??= accent;
        DestructiveColor ??= SpineColors.Destructive(theme);
        StatusOkColor ??= Color.FromArgb(dark ? "#30D158" : "#34C759");
        StatusAttentionColor ??= Color.FromArgb(dark ? "#FF9F0A" : "#FF9500");
        StatusGlyphColor ??= Colors.White;
        DropDownColor ??= Color.FromArgb(dark ? "#0FFFFFFF" : "#B3FFFFFF");
        DropDownBorderColor ??= Color.FromArgb(dark ? "#12FFFFFF" : "#0F000000");
    }
}
