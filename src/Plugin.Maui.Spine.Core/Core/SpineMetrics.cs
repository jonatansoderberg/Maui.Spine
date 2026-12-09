namespace Plugin.Maui.Spine.Core;

/// <summary>
/// The sizes Spine's controls share, each with the platform's value: the type scale, the height of a row and
/// of a control, corner radii and spacing. The style option classes take their defaults from here, so a
/// row, a markdown paragraph and a chat message are the same size on the same device.
/// </summary>
/// <remarks>
/// Lengths are device-independent units. The Mac idiom draws 1:1 and has the Mac's own, smaller sizes. The
/// page's side margin is not here: it depends on the window and is <c>HeaderBarConstants.PageMargin</c> in the
/// main package.
/// </remarks>
public static class SpineMetrics
{
    static readonly bool IsAndroid = DeviceInfo.Platform == DevicePlatform.Android;
    static readonly bool IsWindows = DeviceInfo.Platform == DevicePlatform.WinUI;
    static readonly bool IsMac = PlatformValue.IsMacIdiom;
    static readonly bool IsModernApple = OperatingSystem.IsIOSVersionAtLeast(26) || OperatingSystem.IsMacCatalystVersionAtLeast(26);

    /// <summary>The font size of <paramref name="style"/> on this platform.</summary>
    public static double FontSize(SpineTextStyle style) => style switch
    {
        SpineTextStyle.Title => IsAndroid ? 22 : IsWindows ? 20 : IsMac ? 17 : 22,
        SpineTextStyle.Headline or SpineTextStyle.Body => IsAndroid ? 16 : IsWindows ? 14 : IsMac ? 13 : 17,
        SpineTextStyle.Subheadline => IsAndroid ? 14 : IsWindows ? 13 : IsMac ? 12 : 15,
        SpineTextStyle.Footnote => IsAndroid ? 14 : IsWindows ? 12 : IsMac ? 11 : 13,
        _ => IsMac ? 10 : 12,
    };

    /// <summary>
    /// The weight of <paramref name="style"/>: bold for <see cref="SpineTextStyle.Headline"/>, and for
    /// <see cref="SpineTextStyle.Title"/> everywhere but on Android, where Material's titles are regular.
    /// </summary>
    public static FontAttributes FontAttributes(SpineTextStyle style) => style switch
    {
        SpineTextStyle.Title when !IsAndroid => Microsoft.Maui.Controls.FontAttributes.Bold,
        SpineTextStyle.Headline => Microsoft.Maui.Controls.FontAttributes.Bold,
        _ => Microsoft.Maui.Controls.FontAttributes.None,
    };

    /// <summary>The size of running text and of a row's title: 17 on iOS, 13 on the Mac, 16 on Android, 14 on Windows.</summary>
    public static double BodyFontSize => FontSize(SpineTextStyle.Body);

    /// <summary>
    /// The least height of a row in a list or a table: 52 on iOS 26 (44 before it), 38 on the Mac and 56 on
    /// Android and Windows.
    /// </summary>
    public static double RowHeight { get; } = IsAndroid || IsWindows ? 56 : IsMac ? 38 : IsModernApple ? 52 : 44;

    /// <summary>
    /// The height of a button or a field, and the least size of anything tapped: 44 on iOS, 48 on Android, 40
    /// on Windows. The Mac, with a pointer, has 32.
    /// </summary>
    public static double ControlHeight { get; } = IsAndroid ? 48 : IsWindows ? 40 : IsMac ? 32 : 44;

    /// <summary>
    /// The corners of a button: a capsule on iOS 26 and macOS 26 (half of <see cref="ControlHeight"/>) and on
    /// Android, 12 on earlier iOS, 6 on an earlier Mac, 4 on Windows.
    /// </summary>
    public static double ButtonCornerRadius { get; } =
        IsWindows ? 4 : IsAndroid || IsModernApple ? ControlHeight / 2 : IsMac ? 6 : 12;

    /// <summary>The size of a button's text: the body's, and Material's 14 on Android.</summary>
    public static double ButtonFontSize { get; } = IsAndroid ? 14 : FontSize(SpineTextStyle.Body);

    /// <summary>The corners of a section of rows: 26 on iOS 26 (10 before it), 14 on the Mac, 4 on Windows, square on Android.</summary>
    public static double SectionCornerRadius { get; } = IsAndroid ? 0 : IsWindows ? 4 : IsMac ? 14 : IsModernApple ? 26 : 10;

    /// <summary>The corners of a card: a section's on Apple's platforms and Windows, so the two sit together; Material's 12 on Android.</summary>
    public static double CardCornerRadius { get; } = IsAndroid ? 12 : SectionCornerRadius;

    /// <summary>The corners of a small block inside a page: a code block, a field, a thumbnail.</summary>
    public static double ControlCornerRadius { get; } = 10;

    /// <summary>The gap between the parts of a row and between neighbours in a line: 12, 16 on Android and 9 on the Mac.</summary>
    public static double Spacing { get; } = IsAndroid ? 16 : IsMac ? 9 : 12;
}
