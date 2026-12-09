namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// The header bar's measurements per platform, public so a page that draws something in line with
/// the bar (a large title, a hand-drawn row) uses Spine's numbers instead of copies.
/// </summary>
public static class HeaderBarConstants
{
    /// <summary>The back button's glyph, an embedded SVG; a row's chevron is the same glyph turned around.</summary>
    public const string BackGlyph = "chevronleft.svg";

    /// <summary>Width that lets a header button size to its text when it has no icon.</summary>
    public const double Auto = -1;

    /// <summary>How long a header bar action takes to fade in, in milliseconds.</summary>
    public const uint FadeInDuration = 60;
    /// <summary>How long a header bar action takes to fade out, in milliseconds.</summary>
    public const uint FadeOutDuration = 90;

    /// <summary>
    /// The side margin a page's content lines up with, the same as the header bar's outermost
    /// buttons: UIKit's system layout margin on iOS and Mac Catalyst (16 points on iPhones narrower
    /// than 414 points, 20 on the Plus and Pro Max and on iPad), 16 dp on Android (Material 3), 16
    /// on Windows. Spine does not pad page content itself, since photos, maps and lists often run
    /// edge to edge; give the content <see cref="PagePadding"/>.
    /// </summary>
    public static double PageMargin { get; } = ComputePageMargin();

    /// <summary>
    /// <see cref="PageMargin"/> on the left and right, for a page's content:
    /// <c>Padding="{x:Static HeaderBarConstants.PagePadding}"</c>. With a top or a bottom as well:
    /// <c>Padding="{PagePadding Top=12, Bottom=24}"</c> (<see cref="Extensions.PagePaddingExtension"/>).
    /// </summary>
    public static Thickness PagePadding { get; } = new(PageMargin, 0);

    static double ComputePageMargin()
    {
#if IOS || MACCATALYST
        var bounds = UIKit.UIScreen.MainScreen.Bounds;
        return Math.Min(bounds.Width, bounds.Height) >= 414 ? 20 : 16;
#else
        return 16;
#endif
    }

    /// <summary>
    /// Where a <see cref="Core.NavigableAttribute.LargeTitle"/> page puts its large title, as the
    /// first thing in its scroll content: the <see cref="PageMargin"/> on either side, and nothing
    /// above (the scroll inset already starts it under the bar).
    /// </summary>
    public static Thickness LargeTitleMargin { get; } = new(PageMargin, 0, PageMargin, 0);

    /// <summary>
    /// Scroll distance over which the header bar's title fades in, ending at the collapse distance
    /// (by default <see cref="LargeTitleCollapseDistance"/>): the large title's text passing under
    /// the bar.
    /// </summary>
    public const double LargeTitleFadeLength = 20;

    /// <summary>
    /// Scroll distance over which the bar background goes from transparent to solid once content
    /// starts passing under it.
    /// </summary>
    public const double ScrollEdgeFadeLength = 12;

    /// <summary>
    /// A compact bar's buttons, as a Mac toolbar's items beside the window buttons (<c>SpineOptions.MacOS.UnifiedTitleBar</c>):
    /// shorter than the row, which keeps its <see cref="Height"/> so the title stays centred on them. A toolbar item is
    /// 28 points on screen: with the Mac idiom (<c>UIDeviceFamily</c> 6) UIKit points are the screen's, while an app
    /// scaled to match iPad draws its 34 at 77 %.
    /// </summary>
    public static double CompactButtonHeight { get; } = Core.PlatformValue.IsMacIdiom ? 28 : 34;

    /// <summary>The glyph in a compact button.</summary>
    public static double CompactGlyphSize { get; } = Core.PlatformValue.IsMacIdiom ? 18 : 20;

    /// <summary>The back button's chevron in a compact button, larger than the other glyphs as the bar's own is.</summary>
    public static double CompactBackGlyphSize { get; } = Core.PlatformValue.IsMacIdiom ? 24 : 20;


#if ANDROID

    // Button height (shared across sheet and region presentations)
    /// <summary>Height of the header bar's item row and of its buttons.</summary>
    public const double Height = 48;

    // Sheet presentation button size
    /// <summary>Width of a header bar button in a sheet.</summary>
    public const double SheetButtonWidth = 48;
    // The icon's inset inside the 40-point circle comes from GlyphSize.
    /// <summary>Padding inside a header bar button in a sheet.</summary>
    public const double SheetButtonPadding = 0;

    // Region presentation button size
    /// <summary>Width of a header bar button on a region page.</summary>
    public const double RegionButtonWidth = 48;
    /// <summary>Padding inside a header bar button on a region page.</summary>
    public const double RegionButtonPadding = 0;

    // Material 3's icon button: a 24-point Material Symbols icon, weight 400, whose lines are 2 points
    // wide; Spine's 2-unit lines in a 50-unit view box are 0.96 points at that size. Spine stops at about
    // 1.45 points, between its own weight and Material's, with round ends as Material has.
    /// <summary>Size of the square a header bar button's SVG glyph is drawn in.</summary>
    public const double GlyphSize = 24;
    /// <summary>
    /// Stroke multiplier for a header bar button's SVG glyph, so it has the weight of the platform's
    /// own bar icons (<see cref="Svg.SvgImageSourceBehavior.LineWidthScale"/>).
    /// </summary>
    public const double GlyphLineWidthScale = 1.5;
    // Material's back arrow is an ordinary 24-point icon.
    /// <summary>Size of the square the back button's glyph (<see cref="BackGlyph"/>) is drawn in.</summary>
    public const double BackGlyphSize = GlyphSize;
    /// <summary>Stroke multiplier for the back button's glyph.</summary>
    public const double BackGlyphLineWidthScale = GlyphLineWidthScale;

    // Material 3's top app bar: 4 points to the 48-point touch target, whose 40-point circle starts at 8
    // and whose icon lines up with the content at PageMargin.
    /// <summary>Space between the screen edge and the outermost header bar button on a region page.</summary>
    public const double RegionSideMargin = 4;
    // Further in than on a page, clear of the sheet's rounded corners: the circle's edge lines up with the
    // sheet's content at PageMargin, as a glass button's does on iOS.
    /// <summary>Space between the sheet edge and the outermost header bar button in a sheet.</summary>
    public const double SheetSideMargin = 12;
    // The drag handle (8 dp above a 4 dp pill) is drawn over the sheet's content, so the content
    // and the header bar start below it unless the page runs to the edge.
    /// <summary>Space between a sheet's top edge and its header bar.</summary>
    public const double SheetTopPadding = 12;
    // Material 3: the title starts 56 dp in, just past the navigation icon's 48 dp slot.
    /// <summary>Space between a header bar action's slot and the title beside it.</summary>
    public const double TitleActionGap = 4;

    // Material 3 medium top app bar: headline small (24 sp, regular) below the 48-point row.
    /// <summary>Font size of a page's large title.</summary>
    public const double LargeTitleFontSize = 24;
    /// <summary>Weight of a page's large title.</summary>
    public const FontAttributes LargeTitleFontAttributes = FontAttributes.None;
    /// <summary>Height of the large title's row.</summary>
    public const double LargeTitleHeight = 56;
    /// <summary>Left and right margin of the large title; the laid-out value is <see cref="PageMargin"/>.</summary>
    public const double LargeTitleSideMargin = 16;

#elif IOS || MACCATALYST

    // The UINavigationBar item size: a 44-point row, and 44-point circles for icon actions. The
    // bar itself can be taller, see BarHeight. With the Mac idiom, drawn 1:1, a Mac toolbar's: a 32-point row and
    // circles, 18-point glyphs.
    /// <summary>Height of the header bar's item row and of its buttons.</summary>
    public static double Height { get; } = Core.PlatformValue.IsMacIdiom ? 32 : 44;

    // Sheet presentation button size
    /// <summary>Width of a header bar button in a sheet.</summary>
    public static double SheetButtonWidth { get; } = Core.PlatformValue.IsMacIdiom ? 32 : 44;
    /// <summary>Padding inside a header bar button in a sheet.</summary>
    public const double SheetButtonPadding = 0;

    // Region presentation button size
    /// <summary>Width of a header bar button on a region page.</summary>
    public static double RegionButtonWidth { get; } = Core.PlatformValue.IsMacIdiom ? 36 : 48;
    /// <summary>Padding inside a header bar button on a region page.</summary>
    public const double RegionButtonPadding = 0;

    // Measured against a UINavigationBar on iOS 26: its SF Symbols (paintpalette 22 points tall, xmark
    // 17) have lines 2 points wide, where Spine's 2-unit lines in a 50-unit view box are 1 point wide
    // in a 25-point square, the square that gives Spine's glyphs the same height. Spine stops at 1.5
    // points, between its own weight and the symbols', with round ends as the symbols have.
    /// <summary>Size of the square a header bar button's SVG glyph is drawn in.</summary>
    public static double GlyphSize { get; } = Core.PlatformValue.IsMacIdiom ? 18 : 25;
    /// <summary>
    /// Stroke multiplier for a header bar button's SVG glyph, so it has the weight of the platform's
    /// own bar icons (<see cref="Svg.SvgImageSourceBehavior.LineWidthScale"/>).
    /// </summary>
    public const double GlyphLineWidthScale = 1.5;
    // The navigation bar's back chevron is larger and heavier than the symbols beside it: 11 by 19
    // points with lines 2.5 points wide; Spine's is about 1.9.
    /// <summary>Size of the square the back button's glyph (<see cref="BackGlyph"/>) is drawn in.</summary>
    public static double BackGlyphSize { get; } = Core.PlatformValue.IsMacIdiom ? 26 : 34;
    /// <summary>Stroke multiplier for the back button's glyph.</summary>
    public const double BackGlyphLineWidthScale = 1.4;

    /// <summary>Space between the screen edge and the outermost header bar button on a region page.</summary>
    public const double RegionSideMargin = 8;
    /// <summary>Space between the sheet edge and the outermost header bar button in a sheet.</summary>
    public static double SheetSideMargin { get; } = Core.PlatformValue.IsMacIdiom ? 12 : 16;

    // Space below the UISheetPresentationController grabber handle
    /// <summary>Space between a sheet's top edge and its header bar.</summary>
    public static double SheetTopPadding { get; } = Core.PlatformValue.IsMacIdiom ? 12 : 20;
    /// <summary>Space between a header bar action's slot and the title beside it.</summary>
    public const double TitleActionGap = 8;

    // UINavigationBar's large title: 34-point bold in a 52-point row below the bar.
    /// <summary>Font size of a page's large title.</summary>
    public static double LargeTitleFontSize { get; } = Core.PlatformValue.IsMacIdiom ? 26 : 34;
    /// <summary>Weight of a page's large title.</summary>
    public const FontAttributes LargeTitleFontAttributes = FontAttributes.Bold;
    /// <summary>Height of the large title's row.</summary>
    public static double LargeTitleHeight { get; } = Core.PlatformValue.IsMacIdiom ? 40 : 52;
    /// <summary>Left and right margin of the large title; the laid-out value is <see cref="PageMargin"/>.</summary>
    public const double LargeTitleSideMargin = 16;

#else

    // Button height (shared across sheet and region presentations)
    /// <summary>Height of the header bar's item row and of its buttons.</summary>
    public const double Height = 32;

    // Sheet presentation button size
    /// <summary>Width of a header bar button in a sheet.</summary>
    public const double SheetButtonWidth = 32;
    /// <summary>Padding inside a header bar button in a sheet.</summary>
    public const double SheetButtonPadding = 0;

    // A region page's header bar on Windows is in the caption row, beside minimise, maximise and close, or its actions
    // are in the title bar beside them: as wide as a caption button, so the hover shades match.
    /// <summary>Width of a header bar button on a region page.</summary>
    public const double RegionButtonWidth = 46;
    /// <summary>Padding inside a header bar button on a region page.</summary>
    public const double RegionButtonPadding = 0;

    // The glyph a 32-point button has always drawn, at the SVG's own weight: Segoe Fluent Icons are
    // drawn with 1-pixel lines at 16 pixels, close to Spine's at this size.
    /// <summary>Size of the square a header bar button's SVG glyph is drawn in.</summary>
    public const double GlyphSize = 22;
    /// <summary>
    /// Stroke multiplier for a header bar button's SVG glyph, so it has the weight of the platform's
    /// own bar icons (<see cref="Svg.SvgImageSourceBehavior.LineWidthScale"/>).
    /// </summary>
    public const double GlyphLineWidthScale = 1;
    /// <summary>Size of the square the back button's glyph (<see cref="BackGlyph"/>) is drawn in.</summary>
    public const double BackGlyphSize = GlyphSize;
    /// <summary>Stroke multiplier for the back button's glyph.</summary>
    public const double BackGlyphLineWidthScale = GlyphLineWidthScale;

    /// <summary>Space between the screen edge and the outermost header bar button on a region page.</summary>
    public const double RegionSideMargin = 0;
    /// <summary>Space between the sheet edge and the outermost header bar button in a sheet.</summary>
    public const double SheetSideMargin = 16;
    /// <summary>Space between a sheet's top edge and its header bar.</summary>
    public const double SheetTopPadding = 0;
    /// <summary>Space between a header bar action's slot and the title beside it.</summary>
    public const double TitleActionGap = 8;

    // WinUI's title-large text style.
    /// <summary>Font size of a page's large title.</summary>
    public const double LargeTitleFontSize = 28;
    /// <summary>Weight of a page's large title.</summary>
    public const FontAttributes LargeTitleFontAttributes = FontAttributes.Bold;
    /// <summary>Height of the large title's row.</summary>
    public const double LargeTitleHeight = 48;
    /// <summary>Left and right margin of the large title; the laid-out value is <see cref="PageMargin"/>.</summary>
    public const double LargeTitleSideMargin = 16;

#endif

    /// <summary>
    /// The header bar's height below the status bar: the <see cref="Height"/> row that holds the
    /// title and the actions, plus, on iOS and Mac Catalyst 26 and later, 10 points of bar below
    /// it. That is a <c>UINavigationBar</c> there: 54 points with its 44-point items at the top
    /// (44 points on earlier versions, in a sheet as well). Content below the bar, the scroll
    /// inset of content under a floating bar, a solid bar background and the scroll edge effect
    /// all start or end this far below the status bar. Equal to <see cref="Height"/> elsewhere.
    /// </summary>
    public static double BarHeight { get; } =
#if IOS || MACCATALYST
        Core.PlatformValue.IsMacIdiom ? Height + 8 : OperatingSystem.IsIOSVersionAtLeast(26) || OperatingSystem.IsMacCatalystVersionAtLeast(26) ? 54 : Height;
#else
        Height;
#endif

    /// <summary>
    /// The height of the row a page's search field takes below the header bar (see
    /// <see cref="Core.PageSearch"/>): a <c>UISearchController</c>'s stacked search bar on iOS and Mac
    /// Catalyst, 52 points, or 60 from 26, whose field is taller; Material 3's 56-point search bar
    /// centred in 64 points on Android; a 32-point <c>AutoSuggestBox</c> with room around it on Windows.
    /// </summary>
    public static double SearchRowHeight { get; } =
#if IOS || MACCATALYST
        Core.PlatformValue.IsMacIdiom ? 44 : OperatingSystem.IsIOSVersionAtLeast(26) || OperatingSystem.IsMacCatalystVersionAtLeast(26) ? 60 : 52;
#elif ANDROID
        64;
#else
        48;
#endif

    /// <summary>
    /// The scroll offset at which a large title laid out with these constants has gone under the
    /// bar: its text is centred in the row, so the text's lower edge is half a row plus half a font
    /// size down. The default <c>HeaderBar.CollapseDistance</c>.
    /// </summary>
    public static double LargeTitleCollapseDistance { get; } = (LargeTitleHeight + LargeTitleFontSize) / 2;
}
