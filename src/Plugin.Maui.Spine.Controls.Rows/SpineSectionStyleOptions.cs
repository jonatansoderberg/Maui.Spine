using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Controls;

/// <summary>
/// Look of a <see cref="SpineSection"/>. Set on one section through
/// <see cref="SpineSection.StyleOptions"/>, or app-wide as a resource keyed
/// <c>DefaultSpineSectionStyleOptions</c>; see <see cref="SpineStyleOptions{TSelf}"/> for the chain.
/// </summary>
/// <remarks>
/// The defaults follow each platform's settings screen. iOS: a filled group with continuous
/// 26-point corners (10 before iOS 26), separators from the text to 16 points before the edge
/// (1 point thick from iOS 26 as UIKit's lists, a hairline before), a bold 17-point grey header (13 points before iOS 26) and a 13-point footer; the page behind should be
/// <see cref="SpineSection.PageBackgroundLight"/> / <see cref="SpineSection.PageBackgroundDark"/>.
/// Android: no group and no separators, a header in the accent colour, as in Android's settings.
/// Windows: each row a card of its own, 4 points apart, under a bold header in the text colour, as in Windows'
/// Settings (<see cref="SeparateRows"/>).
/// </remarks>
public class SpineSectionStyleOptions : SpineStyleOptions<SpineSectionStyleOptions>
{
    static readonly bool IsAndroid = DeviceInfo.Platform == DevicePlatform.Android;
    static readonly bool IsWindows = DeviceInfo.Platform == DevicePlatform.WinUI;
    static readonly bool IsModernApple = OperatingSystem.IsIOSVersionAtLeast(26) || OperatingSystem.IsMacCatalystVersionAtLeast(26);
    // iOS and iPadOS 26, not the Mac: OperatingSystem.IsIOS is also true on Mac Catalyst.
    static readonly bool IsModernPhone = OperatingSystem.IsIOSVersionAtLeast(26) && !OperatingSystem.IsMacCatalyst();
    // The Mac idiom draws 1:1: the groups of the Mac's System Settings, a 13-point bold header and 11-point footer.
    static readonly bool IsMac = PlatformValue.IsMacIdiom;

    /// <summary>Font of the header and the footer. <see langword="null"/> = the app's default font.</summary>
    public string? FontFamily { get; set; }

    // iOS 26 Settings: the header as large as a row's title, bold, in the secondary label colour.
    public double HeaderFontSize { get; set; } = IsAndroid ? 14 : IsWindows ? 14 : IsMac ? 13 : IsModernApple ? 17 : 13;
    public FontAttributes HeaderFontAttributes { get; set; } = IsAndroid || IsWindows || IsModernApple ? FontAttributes.Bold : FontAttributes.None;
    public double FooterFontSize { get; set; } = IsAndroid ? 14 : IsWindows ? 12 : IsMac ? 11 : 13;

    /// <summary>Corner radius of the group, or of each row's card with <see cref="SeparateRows"/>.</summary>
    public double CornerRadius { get; set; } = IsAndroid ? 0 : IsWindows ? 4 : IsMac ? 14 : IsModernApple ? 26 : 10;

    /// <summary>
    /// Draws each row as a card of its own, <see cref="RowSpacing"/> apart and without separators, as Windows'
    /// Settings does. On by default on Windows.
    /// </summary>
    public bool SeparateRows { get; set; } = IsWindows;

    /// <summary>Space between the rows' cards (<see cref="SeparateRows"/>).</summary>
    public double RowSpacing { get; set; } = 4;

    /// <summary>A 1-point stroke around the group or each card; <see langword="null"/> = none (the default except on Windows).</summary>
    public Color? BorderColor { get; set; }

    /// <summary>Whether separators are drawn between the rows. Android's lists use none.</summary>
    public bool ShowSeparators { get; set; } = !IsAndroid;

    /// <summary>
    /// Space between a separator's end and the group's trailing edge: 16 points, as iOS 26's Settings and inset
    /// grouped <c>UITableView</c>s (measured in the simulator), 12 on the Mac.
    /// </summary>
    public double SeparatorTrailingInset { get; set; } = IsMac ? 12 : 16;

    /// <summary>
    /// Thickness of the separators, in points, rounded up to whole physical pixels. <see langword="null"/> =
    /// <see cref="DefaultSeparatorThickness"/>.
    /// </summary>
    public double? SeparatorThickness { get; set; }

    /// <summary>
    /// 1 point on iOS 26 and later, as UIKit's own lists and Settings draw them; one physical pixel (a hairline)
    /// elsewhere and before iOS 26.
    /// </summary>
    public static double DefaultSeparatorThickness => IsModernPhone ? 1 : 1 / SpineSection.PixelScale;

    /// <summary>Space before the header and footer text, from the group's edge. On Windows the text lines up with the cards.</summary>
    public double TextInset { get; set; } = IsWindows ? 1 : IsMac ? 12 : 16;

    /// <summary>Fill of the group. <see cref="Colors.Transparent"/> on Android: the rows sit on the page.</summary>
    public Color? BackgroundColor { get; set; }

    /// <summary>
    /// Colour of the separators, opaque: an alpha colour on a BoxView paints over black on iOS. iOS 26's on white and
    /// <c>#1C1C1E</c> by default (<c>#C6C6C8</c> in light mode before iOS 26).
    /// </summary>
    public Color? SeparatorColor { get; set; }

    public Color? HeaderColor { get; set; }
    public Color? FooterColor { get; set; }

    protected override void InheritColorsFrom(SpineSectionStyleOptions source)
    {
        BackgroundColor ??= source.BackgroundColor;
        BorderColor ??= source.BorderColor;
        SeparatorColor ??= source.SeparatorColor;
        SeparatorThickness ??= source.SeparatorThickness;
        HeaderColor ??= source.HeaderColor;
        FooterColor ??= source.FooterColor;
    }

    protected override void ApplyThemeDefaults(AppTheme theme)
    {
        bool dark = theme == AppTheme.Dark;
        var secondary = Color.FromArgb(dark ? "#8D8D93" : "#6D6D72");

        // secondarySystemGroupedBackground and opaqueSeparator on Apple. Windows' card fill
        // (CardBackgroundFillColorDefault) is translucent, so the window's Mica shows through it as in Settings. Its
        // stroke (CardStrokeColorDefault, 10 % black) lies outside WinUI's fill but over MAUI's, where 10 % only
        // cancels the fill; 20 % and 9 % give the same dark edge on Mica.
        BackgroundColor ??= IsAndroid ? Colors.Transparent
            : IsWindows ? Color.FromArgb(dark ? "#0DFFFFFF" : "#B3FFFFFF")
            : Color.FromArgb(dark ? "#1C1C1E" : "#FFFFFF");
        if (IsWindows)
            BorderColor ??= Color.FromArgb(dark ? "#33000000" : "#17000000");
        // iOS 26 draws its 1-point separators lighter than the old hairlines: #E8E8E8 on white, measured in Settings.
        SeparatorColor ??= Color.FromArgb(dark ? "#38383A" : IsModernPhone ? "#E8E8E8" : "#C6C6C8");
        HeaderColor ??= IsAndroid ? SpineTheme.GetAccent(theme) ?? secondary
            : IsWindows ? (dark ? Colors.White : Colors.Black)
            : secondary;
        FooterColor ??= secondary;
    }
}
