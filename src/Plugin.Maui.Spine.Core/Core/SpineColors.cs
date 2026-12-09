namespace Plugin.Maui.Spine.Core;

/// <summary>
/// The colours Spine's controls share, by what they are for, with the platform's value for the light and the
/// dark theme. In XAML the same colours are application resources under the names in <see cref="Keys"/>
/// (<c>{DynamicResource SecondaryText}</c>), kept up to date by the main package's theme service.
/// </summary>
/// <remarks>
/// The values are the platform's own where Spine knows one: Apple's system colours on iOS and the Mac, Windows'
/// text and card fills, Material's error colours on Android. A control paints with them inside its
/// <see cref="SpineTheme.Track"/> callback, with the theme in effect.
/// </remarks>
public static class SpineColors
{
    static readonly bool IsAndroid = DeviceInfo.Platform == DevicePlatform.Android;
    static readonly bool IsWindows = DeviceInfo.Platform == DevicePlatform.WinUI;
    static readonly bool IsApple = DeviceInfo.Platform == DevicePlatform.iOS || DeviceInfo.Platform == DevicePlatform.MacCatalyst;
    static readonly bool IsModernPhone = OperatingSystem.IsIOSVersionAtLeast(26) && !OperatingSystem.IsMacCatalyst();

    /// <summary>The resource keys the colours have in XAML.</summary>
    public static class Keys
    {
        /// <summary>The key of <see cref="SpineColors.SecondaryText"/>.</summary>
        public const string SecondaryText = nameof(SecondaryText);

        /// <summary>The key of <see cref="SpineColors.Separator"/>.</summary>
        public const string Separator = nameof(Separator);

        /// <summary>The key of <see cref="SpineColors.Destructive"/>.</summary>
        public const string Destructive = nameof(Destructive);

        /// <summary>The key of <see cref="SpineColors.GroupedBackground"/>.</summary>
        public const string GroupedBackground = nameof(GroupedBackground);

        /// <summary>The key of <see cref="SpineColors.RaisedSurface"/>.</summary>
        public const string RaisedSurface = nameof(RaisedSurface);

        /// <summary>The key of <see cref="SpineColors.PrimaryText"/>.</summary>
        public const string PrimaryText = nameof(PrimaryText);

        /// <summary>The key of <see cref="SpineColors.ControlFill"/>.</summary>
        public const string ControlFill = nameof(ControlFill);

        /// <summary>The key of <see cref="SpineColors.AccentSubtle"/>.</summary>
        public const string AccentSubtle = nameof(AccentSubtle);
    }

    /// <summary>
    /// The app's accent for <paramref name="theme"/> (<see cref="SpineTheme.GetAccent"/>), or the system blue
    /// when the app declares none. The one fallback for every control that paints with the accent.
    /// </summary>
    public static Color Accent(AppTheme theme) =>
        SpineTheme.GetAccent(theme) ?? Color.FromArgb(theme == AppTheme.Dark ? "#0A84FF" : "#007AFF");

    /// <summary>
    /// The accent as a background that carries text in the accent itself: a tonal button, a selected chip.
    /// The accent at 15 % in light mode and 24 % in dark, over whatever is behind it.
    /// </summary>
    public static Color AccentSubtle(AppTheme theme) => Accent(theme).WithAlpha(theme == AppTheme.Dark ? 0.24f : 0.15f);

    /// <summary>The main text: black in light mode, white in dark.</summary>
    public static Color PrimaryText(AppTheme theme) => theme == AppTheme.Dark ? Colors.White : Colors.Black;

    /// <summary>
    /// The neutral fill of a control that is not the main one: a secondary button, a chip, a field. A
    /// translucent grey (Apple's tertiary fill), so it reads on the page and on a raised surface alike.
    /// </summary>
    public static Color ControlFill(AppTheme theme) => Color.FromArgb(theme == AppTheme.Dark ? "#3D767680" : "#1F767680");

    /// <summary>
    /// Text that explains or accompanies the main text: a row's detail and value, a caption, an axis label.
    /// The platform's secondary label colour, as it reads on <see cref="RaisedSurface"/>.
    /// </summary>
    public static Color SecondaryText(AppTheme theme)
    {
        var dark = theme == AppTheme.Dark;
        return Color.FromArgb(IsWindows ? (dark ? "#CFCFCF" : "#616161") : (dark ? "#98989F" : "#8A8A8E"));
    }

    /// <summary>A hairline between rows or blocks.</summary>
    public static Color Separator(AppTheme theme) =>
        Color.FromArgb(theme == AppTheme.Dark ? "#38383A" : IsModernPhone ? "#E8E8E8" : "#C6C6C8");

    /// <summary>What deletes, removes or cannot be undone, and an error: the platform's red.</summary>
    public static Color Destructive(AppTheme theme)
    {
        var dark = theme == AppTheme.Dark;
        return Color.FromArgb(IsAndroid ? (dark ? "#F2B8B5" : "#B3261E") : (dark ? "#FF453A" : "#FF3B30"));
    }

    /// <summary>
    /// The background of a page made of sections or cards. Apple's grouped background on iOS and the Mac;
    /// transparent on Android and Windows, where such a page keeps the page's own background.
    /// </summary>
    public static Color GroupedBackground(AppTheme theme) =>
        !IsApple ? Colors.Transparent : Color.FromArgb(theme == AppTheme.Dark ? "#000000" : "#F2F2F7");

    /// <summary>
    /// The background of what sits on the page as a block of its own: a card, a section, a panel. White over
    /// the grouped background on Apple's platforms, Windows' card fill, a neutral Material container on Android.
    /// </summary>
    public static Color RaisedSurface(AppTheme theme)
    {
        var dark = theme == AppTheme.Dark;
        return Color.FromArgb(
            IsWindows ? (dark ? "#0DFFFFFF" : "#B3FFFFFF")
            : IsAndroid ? (dark ? "#1F1F1F" : "#F4F4F4")
            : (dark ? "#1C1C1E" : "#FFFFFF"));
    }

    /// <summary>Every colour with its key, for the dictionary the theme service merges into the application resources.</summary>
    internal static IEnumerable<KeyValuePair<string, Color>> Resources(AppTheme theme) =>
    [
        new(Keys.SecondaryText, SecondaryText(theme)),
        new(Keys.Separator, Separator(theme)),
        new(Keys.Destructive, Destructive(theme)),
        new(Keys.GroupedBackground, GroupedBackground(theme)),
        new(Keys.RaisedSurface, RaisedSurface(theme)),
        new(Keys.PrimaryText, PrimaryText(theme)),
        new(Keys.ControlFill, ControlFill(theme)),
        new(Keys.AccentSubtle, AccentSubtle(theme)),
    ];
}
