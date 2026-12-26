using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Maui.Devices;
using System.Collections.ObjectModel;

namespace Plugin.Maui.Spine.Core;

// Shared base for region and sheet defaults — holds the properties common to both.
/// <summary>
/// Shared default values applied to all region or sheet pages when the corresponding
/// attribute property is not explicitly set.
/// Exposed via <see cref="SpineOptions.RegionDefaults"/> and <see cref="SpineOptions.SheetDefaults"/>.
/// </summary>
public abstract class NavigableDefaults
{
    // A desktop keeps the title in the window's title bar. The Mac is not one here: MAUI calls a Catalyst app with the
    // Mac idiom a desktop (one scaled to match iPad a tablet), and Spine's Mac pages have their header bar, in the title
    // bar's row with SpineOptions.MacOS.UnifiedTitleBar.
    private protected static bool IsWindowsDesktop() => DeviceInfo.Idiom == DeviceIdiom.Desktop && !OperatingSystem.IsMacCatalyst();

    // Where the platform puts a page's title: at the leading edge in a Windows title bar, a Material top app bar and a
    // Mac toolbar, centred in an iOS navigation bar.
    private protected static TitleAlignment PlatformTitleAlignment() =>
        IsWindowsDesktop() || OperatingSystem.IsAndroid() || OperatingSystem.IsMacCatalyst() ? TitleAlignment.Left : TitleAlignment.Center;

    // The header bar's buttons on the Mac lie in the title bar row, where a toolbar's icons have no surface until the
    // pointer is over them. A phone's navigation bar has glass buttons.
    private protected static HeaderBarGlass PlatformHeaderBarGlass() =>
        OperatingSystem.IsMacCatalyst() ? HeaderBarGlass.Transient : HeaderBarGlass.Regular;

    /// <summary>Default <see cref="TitlePlacement"/> applied when the attribute does not override it.</summary>
    public TitlePlacement TitlePlacement { get; set; }

    /// <summary>Default <see cref="TitleAlignment"/> applied when the attribute does not override it.</summary>
    public TitleAlignment TitleAlignment { get; set; }

    /// <summary>Default visibility of Spine's in-page header bar.</summary>
    public bool IsHeaderBarVisible { get; set; }

    /// <summary>Default visibility of the back button in the header bar.</summary>
    public bool IsBackButtonVisible { get; set; }

    /// <summary>Default <see cref="HeaderBarMode"/>: <see cref="HeaderBarMode.Normal"/>.</summary>
    public HeaderBarMode HeaderBar { get; set; } = HeaderBarMode.Normal;

    /// <summary>Default for a large title that collapses into the header bar: <see langword="false"/>.</summary>
    public bool LargeTitle { get; set; }

    /// <summary>Default <see cref="Core.HeaderBarBackground"/>: <see cref="HeaderBarBackground.Auto"/>.</summary>
    public HeaderBarBackground HeaderBarBackground { get; set; } = HeaderBarBackground.Auto;

    /// <summary>
    /// Default colour of the header bar's title and action icons as a hex string, or
    /// <see langword="null"/> to follow the theme.
    /// </summary>
    public string? HeaderBarForeground { get; set; }

    /// <summary>
    /// Default <see cref="Core.HeaderBarGlass"/>: <see cref="HeaderBarGlass.Regular"/>, and on the Mac
    /// <see cref="HeaderBarGlass.Transient"/> for region and tab pages.
    /// </summary>
    public HeaderBarGlass HeaderBarGlass { get; set; } = HeaderBarGlass.Regular;

    /// <summary>Default <see cref="StatusBarStyle"/>: <see cref="StatusBarStyle.Auto"/>.</summary>
    public StatusBarStyle StatusBarStyle { get; set; } = StatusBarStyle.Auto;

    /// <summary>Default for <see cref="NavigableAttribute.KeyboardAvoidance"/>: <see langword="true"/>.</summary>
    public bool KeyboardAvoidance { get; set; } = true;

    /// <summary>
    /// Whether a page whose scroll source (<see cref="ScrollView"/> or <see cref="CollectionView"/>) reaches its bottom
    /// edge scrolls under the bottom bar — the home indicator, Android's gesture bar, the floating tab bar — the way a
    /// list does under a navigation controller: Spine leaves <see cref="PageEdges.Bottom"/> out of the page's safe
    /// area and gives the scroll source a bottom scroll inset and
    /// <see cref="Presentation.HeaderBarConstants.PageBottomSpace"/> after its last row, so the page ends the same
    /// distance above the bar everywhere. For a page that leaves its bottom edge to Spine: one that sets neither
    /// <c>SafeAreaEdges</c> nor <c>ScrollInset</c>, or sets what Spine would (the edges without
    /// <see cref="PageEdges.Bottom"/>, the inset empty or <see cref="PageEdges.Bottom"/>), on its attribute or in
    /// these defaults. Any other set, <see cref="PageEdges.All"/> written on the page's own attribute, or
    /// <c>SafeArea.ScrollInset</c> on the view, keeps what it says. Defaults to <see langword="true"/>.
    /// </summary>
    public bool ScrollUnderBottomBar { get; set; } = true;
}

/// <summary>
/// Configuration options for the Spine navigation framework.
/// Pass an <c>Action&lt;SpineOptions&gt;</c> to <see cref="Plugin.Maui.Spine.SpineAppBuilderExtensions.UseSpine"/> to customise
/// assembly scanning, title bar behaviour, platform-specific window settings, and shortcuts.
/// </summary>
public sealed class SpineOptions
{
    /// <summary>
    /// The assemblies Spine will scan for <see cref="NavigableAttribute"/>-decorated pages, embedded
    /// SVGs and string files. The app's own assembly is always among them; add a library with pages
    /// of its own via <see cref="AddAssembly"/>.
    /// </summary>
    public IList<Assembly> Assemblies { get; } = new List<Assembly>();

    /// <summary>
    /// When <see langword="true"/> (default) Spine auto-discovers and registers all
    /// <see cref="INavigable"/> pages found in <see cref="Assemblies"/>.
    /// Set to <see langword="false"/> to register pages manually.
    /// </summary>
    public bool DiscoverNavigables { get; set; } = true;

    /// <summary>
    /// Application title shown in the native window title bar on desktop platforms, and the tray
    /// icon's tooltip. The app's name (<c>ApplicationTitle</c> in the project file) unless set.
    /// </summary>
    public string AppTitle
    {
        get => _appTitle ??= AppInfo.Current.Name ?? string.Empty;
        set => _appTitle = value;
    }

    private string? _appTitle;

    /// <summary>Default values applied to all region pages unless overridden per-page.</summary>
    public RegionDefaultsConfig RegionDefaults { get; } = new RegionDefaultsConfig();

    /// <summary>Default values applied to all sheet pages unless overridden per-page.</summary>
    public SheetDefaultsConfig SheetDefaults { get; } = new SheetDefaultsConfig();

    /// <summary>Default values applied to all tab root pages unless overridden per-page.</summary>
    public TabDefaultsConfig TabDefaults { get; } = new TabDefaultsConfig();

    /// <summary>
    /// Host-level tab bar settings. Tabs themselves are declared by decorating pages with
    /// <see cref="NavigableTabAttribute"/> — discovery of one or more tab pages activates the tab host.
    /// </summary>
    public SpineTabsOptions Tabs { get; } = new SpineTabsOptions();

    /// <summary>
    /// The routes of the links that open the app, of a notification's route and of a widget's link: patterns
    /// such as <c>/game/{id:int}</c>, each pointing at a handler or a page.
    /// </summary>
    public SpineLinkOptions Links { get; } = new SpineLinkOptions();

    /// <summary>Theme persistence and token dictionaries; see <see cref="IThemeService"/>.</summary>
    public SpineThemeOptions Theme { get; } = new SpineThemeOptions();

    /// <summary>User-facing text: providers and the stored culture; see <see cref="Plugin.Maui.Spine.Common.ISpineStrings"/>.</summary>
    public SpineStringsOptions Strings { get; } = new SpineStringsOptions();

    /// <summary>Haptics Spine plays by itself, on a tab switch or a sheet detent; all off by default. See <see cref="Extensions.Haptics"/>.</summary>
    public SpineHapticsOptions Haptics { get; } = new SpineHapticsOptions();

    /// <summary>What a press does on its way to another page. See <see cref="Extensions.PressMotion"/>.</summary>
    public SpinePressOptions Press { get; } = new SpinePressOptions();

    /// <summary>
    /// Adds <paramref name="assembly"/> to the list of assemblies Spine will scan for navigable pages:
    /// a library with pages of its own. The app's own assembly needs no call.
    /// Returns <see langword="this"/> for fluent chaining.
    /// </summary>
    /// <param name="assembly">The assembly to scan.</param>
    public SpineOptions AddAssembly(Assembly assembly)
    {
        Assemblies.Add(assembly);
        return this;
    }

    private readonly Dictionary<Type, List<Delegate>> _packageSettings = [];

    /// <summary>
    /// Keeps settings for a Spine package that <c>UseSpine</c> registers, so the package is configured inside
    /// <c>UseSpine(o => …)</c>. A package wraps this in an extension of its own, such as <c>o.AddAuthentication(…)</c>,
    /// and reads the settings back with <see cref="ApplyConfiguration{TOptions}"/> when it registers.
    /// </summary>
    /// <typeparam name="TOptions">The package's options type.</typeparam>
    /// <param name="configure">Changes the package's options.</param>
    /// <returns>The same options, for chaining.</returns>
    public SpineOptions Configure<TOptions>(Action<TOptions> configure) where TOptions : class
    {
        ArgumentNullException.ThrowIfNull(configure);

        if (!_packageSettings.TryGetValue(typeof(TOptions), out var list))
            _packageSettings[typeof(TOptions)] = list = [];

        list.Add(configure);
        return this;
    }

    /// <summary>
    /// Runs every <see cref="Configure{TOptions}"/> given for <typeparamref name="TOptions"/> on <paramref name="options"/>,
    /// in order, and forgets them, so a package that registers twice applies them once.
    /// </summary>
    /// <typeparam name="TOptions">The package's options type.</typeparam>
    /// <param name="options">The package's options instance.</param>
    /// <returns>Whether any settings were given.</returns>
    public bool ApplyConfiguration<TOptions>(TOptions options) where TOptions : class
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!_packageSettings.Remove(typeof(TOptions), out var list)) return false;

        foreach (var configure in list) ((Action<TOptions>)configure)(options);
        return true;
    }

    /// <summary>
    /// Default values applied to region pages decorated with <see cref="NavigableRegionAttribute"/>
    /// when individual attribute properties are not explicitly set.
    /// The defaults are platform-aware: mobile shows the header bar while desktop shows the title bar.
    /// </summary>
    public sealed class RegionDefaultsConfig : NavigableDefaults
    {
        /// <summary>Initializes defaults tuned to the current platform and device idiom.</summary>
        public RegionDefaultsConfig()
        {
            var isDesktop = IsWindowsDesktop();

            IsHeaderBarVisible = !isDesktop;
            IsTitleBarVisible = isDesktop;
            IsBackButtonVisible = true;
            TitlePlacement = isDesktop ? TitlePlacement.TitleBar : TitlePlacement.HeaderBar;
            TitleAlignment = PlatformTitleAlignment();
            HeaderBarGlass = PlatformHeaderBarGlass();
        }

        /// <summary>Default visibility of the native window title bar (desktop only).</summary>
        public bool IsTitleBarVisible { get; set; }

        /// <summary>
        /// Default edges on which Spine applies system-bar padding for region pages.
        /// Edges included are managed by the content host; excluded edges cause content to
        /// render edge-to-edge behind that bar — use
        /// <see cref="Plugin.Maui.Spine.Core.ViewModelBase.SafeAreaInsets"/> to offset your content.
        /// Defaults to <see cref="PageEdges.All"/> (all bars padded).
        /// </summary>
        public PageEdges SafeAreaEdges { get; set; } = PageEdges.All;

        /// <summary>
        /// Default edges on which a page's first scrolling view takes the safe-area inset as a
        /// native content inset (the same as setting <c>SafeArea.ScrollInset</c> on that view).
        /// Defaults to <see cref="PageEdges.None"/>.
        /// </summary>
        public PageEdges ScrollInset { get; set; } = PageEdges.None;

        /// <summary>
        /// Default for <see cref="NavigableRegionAttribute.HidesTabBar"/>: whether a page pushed in a tab's
        /// stack takes the tab bar away while it shows. Defaults to <see langword="false"/>.
        /// </summary>
        public bool HidesTabBar { get; set; }
    }

    /// <summary>
    /// Default values applied to sheet pages decorated with <see cref="NavigableSheetAttribute"/>
    /// when individual attribute properties are not explicitly set.
    /// </summary>
    public sealed class SheetDefaultsConfig : NavigableDefaults
    {
        /// <summary>Initializes defaults suitable for a modal bottom sheet.</summary>
        public SheetDefaultsConfig()
        {
            IsHeaderBarVisible = true;
            IsBackButtonVisible = true;
            TitlePlacement = TitlePlacement.HeaderBar;
            TitleAlignment = TitleAlignment.Center;
            BackgroundPageOverlay = BackgroundPageOverlay.Dimmed;
        }

        /// <summary>Default overlay shown behind an open sheet. Defaults to <see cref="BackgroundPageOverlay.Dimmed"/>.</summary>
        public BackgroundPageOverlay BackgroundPageOverlay { get; set; }

        /// <summary>
        /// The detents of a sheet that lists none, in the format of <see cref="NavigableSheetAttribute.AllowedDetents"/>:
        /// <c>[SheetDetent.Medium, SheetDetent.FullScreen]</c>. Empty by default: such a sheet has
        /// <see cref="SheetDetent.Medium"/> alone.
        /// </summary>
        public string[] AllowedDetents { get; set; } = [];

        /// <summary>
        /// The detent a sheet that takes <see cref="AllowedDetents"/> opens at, unless it names its own. Empty by
        /// default: the first of the allowed detents.
        /// </summary>
        public string InitialDetent { get; set; } = string.Empty;

        /// <summary>
        /// Default edges on which Spine applies system-bar padding for sheet pages.
        /// Edges included are managed by the content host; excluded edges cause content to
        /// render edge-to-edge behind that bar — use
        /// <see cref="Plugin.Maui.Spine.Core.ViewModelBase.SafeAreaInsets"/> to offset your content.
        /// Defaults to <see cref="PageEdges.All"/> (all bars padded).
        /// </summary>
        public PageEdges SafeAreaEdges { get; set; } = PageEdges.All;

        /// <summary>
        /// Default edges on which a page's first scrolling view takes the safe-area inset as a
        /// native content inset (the same as setting <c>SafeArea.ScrollInset</c> on that view).
        /// Defaults to <see cref="PageEdges.None"/>.
        /// </summary>
        public PageEdges ScrollInset { get; set; } = PageEdges.None;
    }

    /// <summary>
    /// Default values applied to tab root pages decorated with <see cref="NavigableTabAttribute"/>
    /// when individual attribute properties are not explicitly set.
    /// Mirrors <see cref="RegionDefaultsConfig"/> — a tab root behaves as a region page inside its stack.
    /// </summary>
    public sealed class TabDefaultsConfig : NavigableDefaults
    {
        /// <summary>Initializes defaults tuned to the current platform and device idiom.</summary>
        public TabDefaultsConfig()
        {
            var isDesktop = IsWindowsDesktop();

            IsHeaderBarVisible = !isDesktop;
            IsTitleBarVisible = isDesktop;
            IsBackButtonVisible = true;
            TitlePlacement = isDesktop ? TitlePlacement.TitleBar : TitlePlacement.HeaderBar;
            TitleAlignment = PlatformTitleAlignment();
            HeaderBarGlass = PlatformHeaderBarGlass();
        }

        /// <summary>Default visibility of the native window title bar (desktop only).</summary>
        public bool IsTitleBarVisible { get; set; }

        /// <summary>
        /// Default edges on which Spine applies system-bar padding for tab root pages.
        /// Inside the tab host the bottom inset includes the native tab bar.
        /// Defaults to <see cref="PageEdges.All"/>.
        /// </summary>
        public PageEdges SafeAreaEdges { get; set; } = PageEdges.All;

        /// <summary>
        /// Default edges on which a page's first scrolling view takes the safe-area inset as a
        /// native content inset (the same as setting <c>SafeArea.ScrollInset</c> on that view).
        /// Defaults to <see cref="PageEdges.None"/>.
        /// </summary>
        public PageEdges ScrollInset { get; set; } = PageEdges.None;
    }

    /// <summary>
    /// Windows-specific window chrome and behaviour settings for Spine.
    /// All properties take effect only when running on Windows.
    /// </summary>
    public sealed class WindowsPlatformOptions
    {
        internal int? InitialWidthSet, InitialHeightSet, MinWidthSet, MinHeightSet;
        internal bool? CloseToBackgroundSet, ShowTrayIconSet;

        /// <summary>
        /// Initial window width in effective pixels (points, scaled with the display). Used as the default size on first run.
        /// Not set, it is <see cref="DesktopOptions.InitialWidth"/>, and without that 500.
        /// </summary>
        public int InitialWidth { get => InitialWidthSet ?? 500; set => InitialWidthSet = value; }

        /// <summary>
        /// Initial window height in effective pixels (points, scaled with the display). Used as the default size on first run.
        /// Not set, it is <see cref="DesktopOptions.InitialHeight"/>, and without that 800.
        /// </summary>
        public int InitialHeight { get => InitialHeightSet ?? 800; set => InitialHeightSet = value; }

        /// <summary>Minimum window width in effective pixels. 0 means no minimum. Not set, it is <see cref="DesktopOptions.MinWidth"/>.</summary>
        public int MinWidth { get => MinWidthSet ?? 0; set => MinWidthSet = value; }

        /// <summary>Minimum window height in effective pixels. 0 means no minimum. Not set, it is <see cref="DesktopOptions.MinHeight"/>.</summary>
        public int MinHeight { get => MinHeightSet ?? 0; set => MinHeightSet = value; }

        /// <summary>When false the window is hidden from the taskbar and Alt+Tab switcher.</summary>
        public bool ShowInTaskbar { get; set; } = true;

        /// <summary>
        /// When true, closing the window hides it to the background instead of exiting.
        /// Intended to be used together with a tray icon to restore the window.
        /// Not set, it is <see cref="DesktopOptions.CloseToBackground"/>.
        /// </summary>
        public bool CloseToBackground { get => CloseToBackgroundSet ?? false; set => CloseToBackgroundSet = value; }

        /// <summary>
        /// When true, the app starts with its window hidden, as <see cref="CloseToBackground"/> leaves it: only the
        /// tray icon shows, and a click on it (or starting the app again) brings the window. Meant for a start at
        /// login, so set it from the command line the login entry passes, e.g.
        /// <c>Environment.GetCommandLineArgs().Contains("--background")</c>; a start by the user should show the window.
        /// Needs <see cref="ShowTrayIcon"/>.
        /// </summary>
        public bool StartInBackground { get; set; } = false;

        /// <summary>
        /// The window opens where it was closed, at the size it had (WinUIEx keeps both between sessions);
        /// <see cref="StartupPosition"/> places it on the first run. Defaults to true; false opens it at
        /// <see cref="StartupPosition"/> every time.
        /// </summary>
        public bool PersistWindowPosition { get; set; } = true;

        /// <summary>
        /// Initial window placement on screen. When <see cref="PersistWindowPosition"/> is enabled
        /// this is only applied on the very first run; subsequent runs restore the saved position.
        /// </summary>
        public WindowStartupPosition StartupPosition { get; set; } = WindowStartupPosition.Center;

        /// <summary>
        /// When true, a system tray icon is shown. Pair with <see cref="CloseToBackground"/> to
        /// allow the user to restore or exit the app from the tray.
        /// Not set, it is <see cref="DesktopOptions.ShowTrayIcon"/>.
        /// </summary>
        public bool ShowTrayIcon { get => ShowTrayIconSet ?? false; set => ShowTrayIconSet = value; }

        /// <summary>
        /// Short SVG file name (e.g. <c>"app_icon.svg"</c>) used to generate the tray icon
        /// at runtime via <c>ISvgIconService</c>. The SVG must be an embedded resource in one
        /// of the assemblies registered via <see cref="SpineOptions.AddAssembly"/>.
        /// Takes precedence over <see cref="TrayIconPath"/>
        /// when set. Not set, it is <see cref="DesktopOptions.TrayIconSvg"/>.
        /// </summary>
        public string? TrayIconSvg { get; set; }

        /// <summary>Icon path for the tray icon (relative to the app package).</summary>
        public string TrayIconPath { get; set; } = "Resources/Raw/light_theme.ico";

        /// <summary>Tooltip text shown when hovering over the tray icon. Empty, it is <see cref="DesktopOptions.TrayIconTooltip"/>.</summary>
        public string TrayIconTooltip { get; set; } = string.Empty;

        /// <summary>When true, the window is always displayed on top of other windows.</summary>
        public bool IsAlwaysOnTop { get; set; } = false;

        /// <summary>
        /// Whether the maximize button is shown and the window can be maximized. Defaults to true; false suits a
        /// window of one size, such as a small tool window.
        /// </summary>
        public bool IsMaximizable { get; set; } = true;

        /// <summary>When true, the minimize button is shown and the window can be minimized.</summary>
        public bool IsMinimizable { get; set; } = true;

        /// <summary>When true, the window border can be dragged to resize it.</summary>
        public bool IsResizable { get; set; } = true;

        /// <summary>
        /// When false (default), only a single app instance is allowed to run at a time.
        /// A second launch will redirect activation to the existing instance and then exit.
        /// Set to true to allow multiple instances to run simultaneously.
        /// </summary>
        public bool AllowMultipleInstances { get; set; } = false;

        /// <summary>
        /// The system backdrop material applied to the app window.
        /// <see cref="WindowBackdrop.Mica"/> and <see cref="WindowBackdrop.Acrylic"/> adapt
        /// automatically to the current light/dark theme.
        /// <see langword="null"/> (default) takes <see cref="DesktopOptions.Backdrop"/>, and without that
        /// <see cref="WindowBackdrop.Mica"/>.
        /// </summary>
        public WindowBackdrop? Backdrop { get; set; }

        /// <summary>
        /// At launch, when the first page's content does not fit the window, the window takes the size the page
        /// suggests for its width (<see cref="ViewModelBase.SuggestWindowSizes"/>): the widest suggestion that is no
        /// wider than the window, or the narrowest. It happens once; after that the size is the user's.
        /// <see langword="null"/> (default) takes <see cref="DesktopOptions.FitWindowToContent"/>, and without that false.
        /// </summary>
        public bool? FitWindowToContent { get; set; }

        /// <summary>
        /// The backdrop material applied to the bottom sheet surface on Windows.
        /// <see cref="WindowBackdrop.Acrylic"/> gives a translucent frosted-glass look;
        /// <see cref="WindowBackdrop.None"/> (default) uses a solid theme-appropriate background.
        /// </summary>
        public WindowBackdrop BottomSheetBackdrop { get; set; } = WindowBackdrop.None;

        /// <summary>
        /// When true (default), the search field of the root region's page that shows the title bar
        /// (<see cref="ViewModelBase.IsTitleBarVisible"/>) goes in the title bar's centre,
        /// <c>TitleBar.Content</c>, in place of whatever the app has put there, which comes back once
        /// no page searches. Set to false to leave <c>TitleBar.Content</c> to the app; the field then
        /// goes in a row below the header bar, as on the other platforms.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <b>Behaviour change:</b> before this option, a <see cref="PageSearchAttribute"/> page with the
        /// desktop defaults (title bar shown, header bar hidden) showed no field on Windows, since the
        /// row needs a header bar. With the default <see langword="true"/> such a page now shows a field
        /// in the title bar, and a page with both bars has its field move from the row to the title bar.
        /// Set it to false to keep the earlier layout.
        /// </para>
        /// <para>
        /// If the app replaces <c>Window.TitleBar</c> with its own, Spine logs an error naming the page
        /// and this option and shows the field in the row instead.
        /// </para>
        /// </remarks>
        public bool SearchInTitleBar { get; set; } = true;
    }

    /// <summary>Windows-specific window chrome and behaviour settings.</summary>
    public WindowsPlatformOptions Windows { get; } = new WindowsPlatformOptions();

    /// <summary>Settings that apply to the app's window on every desktop: Windows and Mac Catalyst.</summary>
    public sealed class DesktopOptions
    {
        /// <summary>
        /// The window's backdrop on Windows and on the Mac, unless the platform's own option
        /// (<see cref="WindowsPlatformOptions.Backdrop"/>, <see cref="MacOSPlatformOptions.Backdrop"/>) is set.
        /// <see langword="null"/> (default) leaves each platform its own default: Mica on Windows, an opaque
        /// window on the Mac.
        /// </summary>
        public WindowBackdrop? Backdrop { get; set; }

        /// <summary>
        /// At launch, when the first page's content does not fit the window, the window takes the size the page
        /// suggests (<see cref="ViewModelBase.SuggestWindowSizes"/>), on Windows and on the Mac, unless the platform's
        /// own option says otherwise (<see cref="WindowsPlatformOptions.FitWindowToContent"/>; on the Mac
        /// <see cref="MacOSPlatformOptions.FitWindowToContent"/> can only turn it on). <see langword="null"/> (default) is false.
        /// </summary>
        public bool? FitWindowToContent { get; set; }

        /// <summary>
        /// Shows the app's icon in the Windows tray and in the Mac's menu bar, unless the platform's own
        /// <c>ShowTrayIcon</c> is set. Pair it with <see cref="CloseToBackground"/>. <see langword="null"/> (default) is false.
        /// </summary>
        public bool? ShowTrayIcon { get; set; }

        /// <summary>
        /// The tray and menu-bar icon: the short name of an SVG embedded in one of the assemblies registered with
        /// <see cref="SpineOptions.AddAssembly"/> (<c>"app_icon.svg"</c>), unless the platform's own
        /// <c>TrayIconSvg</c> is set. Windows draws it for the light and the dark taskbar; the Mac shows it as a
        /// template image.
        /// </summary>
        public string? TrayIconSvg { get; set; }

        /// <summary>
        /// The text shown when the pointer rests on the tray or menu-bar icon, unless the platform's own
        /// <c>TrayIconTooltip</c> is set. Without any, the app's name.
        /// </summary>
        public string? TrayIconTooltip { get; set; }

        /// <summary>
        /// Closing the window hides it and leaves the app running, on Windows and on the Mac, unless the platform's
        /// own <c>CloseToBackground</c> is set. Meant for an app with a tray icon. <see langword="null"/> (default) is false.
        /// </summary>
        public bool? CloseToBackground { get; set; }

        /// <summary>
        /// The window's width the first time the app starts, in points, unless the platform's own
        /// <c>InitialWidth</c> is set. After that the window opens at the size the user left it: both Windows
        /// (<see cref="WindowsPlatformOptions.PersistWindowPosition"/>) and macOS remember it.
        /// <see langword="null"/> (default) is 500 on Windows and the system's own size on the Mac. Give it together
        /// with <see cref="InitialHeight"/>.
        /// </summary>
        public int? InitialWidth { get; set; }

        /// <summary>The window's height the first time the app starts, in points. See <see cref="InitialWidth"/>.</summary>
        public int? InitialHeight { get; set; }

        /// <summary>
        /// The narrowest the window can be made, in points, unless the platform's own <c>MinWidth</c> is set.
        /// <see langword="null"/> (default) and 0 leave the platform's own minimum.
        /// </summary>
        public int? MinWidth { get; set; }

        /// <summary>The lowest the window can be made, in points. See <see cref="MinWidth"/>.</summary>
        public int? MinHeight { get; set; }
    }

    /// <summary>Settings that apply to the app's window on every desktop: Windows and Mac Catalyst.</summary>
    public DesktopOptions Desktop { get; } = new DesktopOptions();

    // What each desktop applies: its own option when the app set it, else the desktop's, else the platform's default.
    internal bool WindowsShowTrayIcon => DesktopSetting.Resolve(Windows.ShowTrayIconSet, Desktop.ShowTrayIcon, false);
    internal bool WindowsCloseToBackground => DesktopSetting.Resolve(Windows.CloseToBackgroundSet, Desktop.CloseToBackground, false);
    internal string? WindowsTrayIconSvg => DesktopSetting.Resolve(Windows.TrayIconSvg, Desktop.TrayIconSvg) is { Length: > 0 } svg ? svg : null;
    internal string WindowsTrayIconTooltip => DesktopSetting.Resolve(Windows.TrayIconTooltip, Desktop.TrayIconTooltip);
    internal int WindowsInitialWidth => DesktopSetting.Resolve(Windows.InitialWidthSet, Desktop.InitialWidth, 500);
    internal int WindowsInitialHeight => DesktopSetting.Resolve(Windows.InitialHeightSet, Desktop.InitialHeight, 800);
    internal int WindowsMinWidth => DesktopSetting.Resolve(Windows.MinWidthSet, Desktop.MinWidth, 0);
    internal int WindowsMinHeight => DesktopSetting.Resolve(Windows.MinHeightSet, Desktop.MinHeight, 0);

    internal bool MacShowTrayIcon => DesktopSetting.Resolve(MacOS.ShowTrayIconSet, Desktop.ShowTrayIcon, false);
    internal bool MacCloseToBackground => DesktopSetting.Resolve(MacOS.CloseToBackgroundSet, Desktop.CloseToBackground, false);
    internal string? MacTrayIconSvg => DesktopSetting.Resolve(MacOS.TrayIconSvg, Desktop.TrayIconSvg) is { Length: > 0 } svg ? svg : null;
    internal string MacTrayIconTooltip => DesktopSetting.Resolve(MacOS.TrayIconTooltip, Desktop.TrayIconTooltip);
    internal int? MacInitialWidth => DesktopSetting.Resolve(MacOS.InitialWidth, Desktop.InitialWidth);
    internal int? MacInitialHeight => DesktopSetting.Resolve(MacOS.InitialHeight, Desktop.InitialHeight);
    internal int MacMinWidth => DesktopSetting.Resolve(MacOS.MinWidth, Desktop.MinWidth, 0);
    internal int MacMinHeight => DesktopSetting.Resolve(MacOS.MinHeight, Desktop.MinHeight, 0);

    /// <summary>The backdrop Windows applies: its own option, the desktop's, or Mica.</summary>
    internal WindowBackdrop WindowsBackdrop => Windows.Backdrop ?? Desktop.Backdrop ?? WindowBackdrop.Mica;

    /// <summary>The backdrop the Mac applies: its own option, the desktop's, or none (an opaque window).</summary>
    internal WindowBackdrop MacBackdrop => MacOS.Backdrop ?? Desktop.Backdrop ?? WindowBackdrop.None;

    /// <summary>Whether the window fits the first page's content at launch on Windows: the platform, the desktop, false.</summary>
    internal bool WindowsFitWindowToContent => Windows.FitWindowToContent ?? Desktop.FitWindowToContent ?? false;

    /// <summary>The same on the Mac.</summary>
    internal bool MacFitWindowToContent => MacOS.FitWindowToContent || Desktop.FitWindowToContent == true;

    /// <summary>
    /// Android-specific settings for Spine.
    /// </summary>
    public sealed class AndroidPlatformOptions
    {
        /// <summary>
        /// How <see cref="Extensions.Haptics"/> plays on Android. Defaults to <see cref="AndroidHapticEngine.View"/>.
        /// </summary>
        public AndroidHapticEngine HapticEngine { get; set; } = AndroidHapticEngine.View;

        /// <summary>
        /// Lays Spine's Material colours over the app's Android theme when an activity is created: the accent roles
        /// (<c>colorPrimary</c>, <c>colorSecondary</c>, <c>colorControlActivated</c> and the rest) from the app's
        /// <c>colorAccent</c>, and neutral grey surfaces, so no Material baseline lilac or MAUI template indigo shows on
        /// tab bars, sheets, menus, dialogs, switches or pickers. Default <see langword="true"/>.
        /// <see langword="false"/> leaves the app's own theme as it is.
        /// </summary>
        public bool MaterialColours { get; set; } = true;
    }

    /// <summary>Android-specific settings.</summary>
    public AndroidPlatformOptions Android { get; } = new AndroidPlatformOptions();

    /// <summary>Options that apply on iOS and Mac Catalyst.</summary>
    public sealed class ApplePlatformOptions
    {
        /// <summary>
        /// Renders the header bar's back button and page actions as Liquid Glass on iOS 26 and
        /// Mac Catalyst 26, the way a <c>UINavigationBar</c> shows its items. Default <see langword="true"/>;
        /// no effect on earlier versions or other platforms.
        /// </summary>
        public bool GlassHeaderActions { get; set; } = true;

        /// <summary>
        /// With <see cref="GlassHeaderActions"/>, lets UIKit morph a header action's glass when the
        /// action is replaced (Back into Cancel, an icon into a text capsule): one glass button whose
        /// content and size change inside a spring animation, as a <c>UINavigationBar</c>'s items do.
        /// <see langword="false"/> crossfades two buttons instead. Default <see langword="true"/>.
        /// </summary>
        public bool MorphHeaderActions { get; set; } = true;

        /// <summary>
        /// With <see cref="GlassHeaderActions"/>, puts two or more trailing header actions side by side on one glass
        /// capsule, as a <c>UINavigationBar</c> groups its bar button items on iOS 26: each button shows glass of its
        /// own only while it is pressed. A prominent action (a confirm, a selected action) keeps its own glass, and the
        /// actions beside it then keep theirs. <see langword="false"/> gives every action its own circle.
        /// Default <see langword="true"/>.
        /// </summary>
        public bool GroupHeaderActions { get; set; } = true;
    }

    /// <summary>Options that apply on iOS and Mac Catalyst.</summary>
    public ApplePlatformOptions Apple { get; } = new ApplePlatformOptions();

    /// <summary>
    /// macOS-specific menu-bar icon and window behaviour settings for Spine.
    /// All properties take effect only when running on macOS (Mac Catalyst).
    /// </summary>
    public sealed class MacOSPlatformOptions
    {
        /// <summary>
        /// The window's backdrop on Mac Catalyst. <see cref="WindowBackdrop.Acrylic"/> blurs the desktop behind the window,
        /// clearly translucent, as System Settings' sidebar is; <see cref="WindowBackdrop.Mica"/> is the subtler material
        /// AppKit uses under a window's content. As with <see cref="WindowsPlatformOptions.Backdrop"/>, the host page's
        /// background is cleared and pages show the material where they have no background of their own; cards and rows
        /// keep theirs. A page with no opaque background moves over the material during navigation, not on a colour.
        /// <see langword="null"/> (default) takes <see cref="DesktopOptions.Backdrop"/>, and without that
        /// <see cref="WindowBackdrop.None"/>: an opaque window. Reduce Transparency keeps it opaque.
        /// </summary>
        public WindowBackdrop? Backdrop { get; set; }

        /// <summary>
        /// Puts a region page's header bar in the window's title bar row, beside the close, minimise and zoom
        /// buttons, as a unified toolbar does and as the header bar sits beside the caption buttons on Windows.
        /// The window gets one row instead of a title bar with the header bar under it; the title starts after
        /// the window buttons, so a leading <c>TitleAlignment</c> reads like a Mac toolbar's title. Sheets and pages
        /// without a header bar are unchanged. Defaults to true; false gives the window its title bar with the header
        /// bar under it.
        /// </summary>
        public bool UnifiedTitleBar { get; set; } = true;

        /// <summary>
        /// At launch, when the first page's content does not fit the window, the window takes the size the page
        /// suggests for its width (<see cref="ViewModelBase.SuggestWindowSizes"/>): the widest suggestion that is no
        /// wider than the window, or the narrowest. It happens once; after that the size is the user's. Defaults to false;
        /// <see cref="DesktopOptions.FitWindowToContent"/> turns it on for both desktops.
        /// </summary>
        public bool FitWindowToContent { get; set; }

        /// <summary>
        /// For a menu-bar app (<c>LSUIElement</c>): while its window is open the app is in the Dock and in Cmd+Tab, like
        /// any app, and when <see cref="CloseToBackground"/> hides the window it goes back to the menu bar only. macOS
        /// lists only apps with a Dock icon in Cmd+Tab, so there is no Cmd+Tab without it. Defaults to false.
        /// </summary>
        public bool InDockWhileOpen { get; set; }

        /// <summary>
        /// When true, a menu-bar (tray) icon is shown in the macOS status bar.
        /// Pair with <see cref="CloseToBackground"/> to allow the user to restore
        /// or exit the app from the menu bar.
        /// Not set, it is <see cref="DesktopOptions.ShowTrayIcon"/>.
        /// </summary>
        public bool ShowTrayIcon { get => ShowTrayIconSet ?? false; set => ShowTrayIconSet = value; }

        /// <summary>
        /// When true, closing the window hides it instead of terminating the application.
        /// Intended to be used together with a tray icon to restore the window.
        /// Not set, it is <see cref="DesktopOptions.CloseToBackground"/>.
        /// </summary>
        public bool CloseToBackground { get => CloseToBackgroundSet ?? false; set => CloseToBackgroundSet = value; }

        internal bool? ShowTrayIconSet, CloseToBackgroundSet;

        /// <summary>
        /// The window's width the first time the app starts, in points; <see langword="null"/> (default) takes
        /// <see cref="DesktopOptions.InitialWidth"/>, and without that the size macOS gives a new window. macOS
        /// reopens a window at the size the user left it, so the option decides the first start only (and the
        /// first start after the option's value changes). Give it together with <see cref="InitialHeight"/>.
        /// </summary>
        public int? InitialWidth { get; set; }

        /// <summary>The window's height the first time the app starts, in points. See <see cref="InitialWidth"/>.</summary>
        public int? InitialHeight { get; set; }

        /// <summary>
        /// The narrowest the window can be made, in points; <see langword="null"/> (default) takes
        /// <see cref="DesktopOptions.MinWidth"/>, and without that (or with 0) macOS' own minimum.
        /// </summary>
        public int? MinWidth { get; set; }

        /// <summary>The lowest the window can be made, in points. See <see cref="MinWidth"/>.</summary>
        public int? MinHeight { get; set; }

        /// <summary>Tooltip text shown when hovering over the menu-bar icon. Empty, it is <see cref="DesktopOptions.TrayIconTooltip"/>.</summary>
        public string TrayIconTooltip { get; set; } = string.Empty;

        /// <summary>
        /// Short SVG file name (e.g. <c>"app_icon.svg"</c>) used to generate the menu-bar icon
        /// at runtime via <c>ISvgIconService</c>. The SVG must be an embedded resource in one
        /// of the assemblies registered via <see cref="SpineOptions.AddAssembly"/>.
        /// Rendered as a PDF template image so macOS handles light/dark automatically.
        /// Takes precedence over <see cref="TrayIconPath"/> when set. Not set, it is <see cref="DesktopOptions.TrayIconSvg"/>.
        /// </summary>
        public string? TrayIconSvg { get; set; }

        /// <summary>Path to a PNG or PDF image used as the menu-bar icon when <see cref="TrayIconSvg"/> is not set.</summary>
        public string TrayIconPath { get; set; } = string.Empty;
    }

    /// <summary>macOS-specific menu-bar icon and window behaviour settings.</summary>
    public MacOSPlatformOptions MacOS { get; } = new MacOSPlatformOptions();

    /// <summary>Configuration for platform shortcuts (app actions, tray menu items).</summary>
    public ShortcutsConfig Shortcuts { get; } = new ShortcutsConfig();

    /// <summary>Configuration for <see cref="ISearchIndex"/>.</summary>
    public SearchConfig Search { get; } = new SearchConfig();

    /// <summary>Configuration for <see cref="ISearchIndex"/>.</summary>
    public sealed class SearchConfig
    {
        /// <summary>
        /// How a <see cref="NavigationTarget"/>'s parameter is stored. The default reads and writes
        /// public properties by reflection; a trimmed build that turns reflection off gives it a
        /// source-generated context: <c>new JsonSerializerOptions { TypeInfoResolver = AppJson.Default }</c>.
        /// </summary>
        public System.Text.Json.JsonSerializerOptions JsonOptions { get; set; } = System.Text.Json.JsonSerializerOptions.Default;
    }

    /// <summary>
    /// Configures the platform shortcuts (app actions / tray menu items) for the application.
    /// Call <see cref="UseHandler{THandler}"/> inside the <c>options.Shortcuts</c> delegate to
    /// register an <see cref="IShortcutHandler"/> implementation.
    /// </summary>
    public sealed class ShortcutsConfig
    {
        private readonly ShortcutBuilder _builder = new();

        /// <summary>
        /// Registers <typeparamref name="THandler"/> as the shortcut handler.
        /// Calls <c>THandler.Configure</c> immediately to collect the shortcuts that
        /// Spine will register with the platform.
        /// </summary>
        public ShortcutsConfig UseHandler<THandler>() where THandler : class, IShortcutHandler
        {
            THandler.Configure(_builder);
            HandlerType = typeof(THandler);
            return this;
        }

        /// <summary>The collected shortcuts, available after <see cref="UseHandler{THandler}"/> is called.</summary>
        internal IReadOnlyList<SpineShortcut> Items => _builder.Shortcuts;

        /// <summary>The concrete handler type registered via <see cref="UseHandler{THandler}"/>.</summary>
        internal Type? HandlerType { get; private set; }
    }
}

/// <summary>How <see cref="Extensions.Haptics"/> plays on Android.</summary>
public enum AndroidHapticEngine
{
    /// <summary>
    /// <c>View.PerformHapticFeedback</c>: no permission needed and it follows the system's touch-feedback
    /// setting. Success and Error use <c>CONFIRM</c> and <c>REJECT</c> on API 30+, the nearest constant before.
    /// </summary>
    View,

    /// <summary>
    /// <c>VibrationEffect</c>: composed patterns on API 30+, predefined effects on API 29. Needs
    /// <c>android.permission.VIBRATE</c> in the app's manifest; without it, below API 29 or on a device
    /// without a vibrator, Spine logs a warning and plays through <see cref="View"/> instead.
    /// </summary>
    Vibrator,
}

/// <summary>
/// Controls where the application window is positioned on screen when it first opens.
/// Used with <see cref="SpineOptions.WindowsPlatformOptions.StartupPosition"/>.
/// </summary>
public enum WindowStartupPosition
{
    /// <summary>Top-left corner of the screen.</summary>
    TopLeft,
    /// <summary>Horizontally centered at the top of the screen.</summary>
    TopCenter,
    /// <summary>Top-right corner of the screen.</summary>
    TopRight,
    /// <summary>Vertically centered on the left edge of the screen.</summary>
    CenterLeft,
    /// <summary>Centered on the screen (default).</summary>
    Center,
    /// <summary>Vertically centered on the right edge of the screen.</summary>
    CenterRight,
    /// <summary>Bottom-left corner of the screen.</summary>
    BottomLeft,
    /// <summary>Horizontally centered at the bottom of the screen.</summary>
    BottomCenter,
    /// <summary>Bottom-right corner of the screen.</summary>
    BottomRight
}

/// <summary>
/// Controls the system backdrop material applied to the app window on Windows.
/// Mica and Acrylic adapt automatically to the current light/dark theme.
/// </summary>
public enum WindowBackdrop
{
    /// <summary>No system backdrop; the window uses its standard opaque background.</summary>
    None = 0,

    /// <summary>Applies the Mica material (Windows 11+). Default.</summary>
    Mica = 1,

    /// <summary>Applies the Desktop Acrylic material (Windows 10 build 1903+ and Windows 11).</summary>
    Acrylic = 2
}