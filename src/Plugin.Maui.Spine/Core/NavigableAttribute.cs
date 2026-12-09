namespace Plugin.Maui.Spine.Core;

/// <summary>
/// Controls the visual treatment applied to the page behind a bottom sheet while it is open.
/// </summary>
public enum BackgroundPageOverlay
{
    /// <summary>No overlay is applied; the background page remains fully visible.</summary>
    None,

    /// <summary>A semi-transparent dark scrim is drawn over the background page.</summary>
    Dimmed,

    /// <summary>
    /// The background page is blurred with the <see cref="Extensions.MaterialPreset.BlurThin"/> material,
    /// which fades in and out with the sheet. Before Android 12, which cannot blur, the material's
    /// stand-in: the theme's surface, mostly opaque.
    /// </summary>
    Blurred,
}

/// <summary>
/// Base attribute for declaring a page as navigable by Spine.
/// Apply the concrete <see cref="NavigableRegionAttribute"/> or <see cref="NavigableSheetAttribute"/>
/// subclass to your page class rather than using this base directly.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public abstract class NavigableAttribute : Attribute
{
    /// <summary>Initializes a new attribute with the specified <paramref name="presentation"/> style.</summary>
    /// <param name="presentation">The navigation presentation variant for this page.</param>
    protected NavigableAttribute(NavigationPresentation presentation)
    {
        Presentation = presentation;
    }

    // Copy-with-defaults constructor: resolves each property from the source attribute
    // unless it was never explicitly set, in which case the SpineOptions default is used.
    /// <summary>
    /// Copy constructor that merges <paramref name="source"/> with global <paramref name="defaults"/>.
    /// Properties not explicitly set on <paramref name="source"/> are replaced with the corresponding default.
    /// </summary>
    protected NavigableAttribute(NavigableAttribute source, NavigableDefaults defaults, NavigationPresentation presentation)
        : this(presentation)
    {
        Lifetime = source.Lifetime;
        Title = source.Title;
        TitlePlacement = source.TitlePlacementSet ? source.TitlePlacement : defaults.TitlePlacement;
        TitleAlignment = source.TitleAlignmentSet ? source.TitleAlignment : defaults.TitleAlignment;
        IsHeaderBarVisible = source.IsHeaderBarVisibleSet ? source.IsHeaderBarVisible : defaults.IsHeaderBarVisible;
        IsBackButtonVisible = source.IsBackButtonVisibleSet ? source.IsBackButtonVisible : defaults.IsBackButtonVisible;
        HeaderBar = source.HeaderBarSet ? source.HeaderBar : defaults.HeaderBar;
        LargeTitle = source.LargeTitleSet ? source.LargeTitle : defaults.LargeTitle;
        HeaderBarBackground = source.HeaderBarBackgroundSet ? source.HeaderBarBackground : defaults.HeaderBarBackground;
        HeaderBarForeground = source.HeaderBarForegroundSet ? source.HeaderBarForeground : defaults.HeaderBarForeground;
        HeaderBarGlass = source.HeaderBarGlassSet ? source.HeaderBarGlass : defaults.HeaderBarGlass;
        StatusBarStyle = source.StatusBarStyleSet ? source.StatusBarStyle : defaults.StatusBarStyle;
        KeyboardAvoidance = source.KeyboardAvoidanceSet ? source.KeyboardAvoidance : defaults.KeyboardAvoidance;
    }

    /// <summary>
    /// DI lifetime used when registering the page and its ViewModel.
    /// Defaults to <see cref="ServiceLifetime.Transient"/> so each navigation creates a fresh instance.
    /// Use <see cref="ServiceLifetime.Singleton"/> to retain state across navigations.
    /// </summary>
    public ServiceLifetime Lifetime { get; init; } = ServiceLifetime.Transient;

    /// <summary>The presentation style resolved from the concrete attribute subclass.</summary>
    public NavigationPresentation Presentation { get; }

    /// <summary>
    /// Resolved: the page leaves its bottom edge to Spine and <see cref="NavigableDefaults.ScrollUnderBottomBar"/> is
    /// on, so a scroll source that reaches the bottom edge scrolls under the bottom bar and keeps
    /// <see cref="Presentation.HeaderBarConstants.PageBottomSpace"/> after its last row.
    /// </summary>
    internal bool ScrollsUnderBottomBar { get; private protected set; }

    /// <summary>
    /// Text displayed as the page title in the header bar or title bar, or its key in the string store
    /// (<c>"Settings.Title"</c>), which is looked up when the page is prepared and again when the culture changes.
    /// When empty the view model's own <see cref="ViewModelBase.Title"/> is left as it is.
    /// </summary>
    public string Title { get; init; } = string.Empty;

    private bool _titlePlacementSet;
    /// <summary>
    /// Where the <see cref="Title"/> is rendered.
    /// When not set the value is inherited from <see cref="SpineOptions.RegionDefaultsConfig"/> or
    /// <see cref="SpineOptions.SheetDefaultsConfig"/>.
    /// </summary>
    public TitlePlacement TitlePlacement { get => field; set { field = value; _titlePlacementSet = true; } }
    internal bool TitlePlacementSet => _titlePlacementSet;

    private bool _titleAlignmentSet;
    /// <summary>
    /// Horizontal alignment of the title text within the header bar.
    /// When not set the value is inherited from the relevant <c>DefaultsConfig</c>.
    /// </summary>
    public TitleAlignment TitleAlignment { get => field; set { field = value; _titleAlignmentSet = true; } }
    internal bool TitleAlignmentSet => _titleAlignmentSet;

    private bool _isHeaderBarVisibleSet;
    /// <summary>
    /// Whether Spine's in-page header bar is shown for this page.
    /// When not set the value is inherited from the relevant <c>DefaultsConfig</c>.
    /// </summary>
    public bool IsHeaderBarVisible { get => field; set { field = value; _isHeaderBarVisibleSet = true; } }
    internal bool IsHeaderBarVisibleSet => _isHeaderBarVisibleSet;

    private bool _isBackButtonVisibleSet;
    /// <summary>
    /// Whether the back button is shown in the header bar for this page.
    /// When not set the value is inherited from the relevant <c>DefaultsConfig</c>.
    /// </summary>
    public bool IsBackButtonVisible { get => field; set { field = value; _isBackButtonVisibleSet = true; } }
    internal bool IsBackButtonVisibleSet => _isBackButtonVisibleSet;

    private bool _headerBarSet;
    /// <summary>
    /// <see cref="HeaderBarMode.Overlay"/> floats the header bar over content that starts at the
    /// top of the screen. When not set the value is inherited from the relevant <c>DefaultsConfig</c>.
    /// </summary>
    public HeaderBarMode HeaderBar { get => field; set { field = value; _headerBarSet = true; } }
    internal bool HeaderBarSet => _headerBarSet;

    private bool _largeTitleSet;
    /// <summary>
    /// The page opens on its own large title, the first thing in its scroll content, and the
    /// header bar's title fades in as that title scrolls under the bar: the iOS large title and the
    /// Material 3 medium top app bar. The content scrolls under the bar; under a
    /// <see cref="HeaderBarMode.Normal"/> header Spine gives the page's scroll source the top inset,
    /// so the large title starts below the bar. Size and place the title with
    /// <c>HeaderBarConstants.LargeTitle…</c>. When not set the value is inherited from the relevant
    /// <c>DefaultsConfig</c>.
    /// </summary>
    public bool LargeTitle { get => field; set { field = value; _largeTitleSet = true; } }
    internal bool LargeTitleSet => _largeTitleSet;

    private bool _headerBarBackgroundSet;
    /// <summary>
    /// What is behind the header bar when content is under it; see
    /// <see cref="Core.HeaderBarBackground"/>. When not set the value is inherited from the relevant
    /// <c>DefaultsConfig</c>.
    /// </summary>
    public HeaderBarBackground HeaderBarBackground { get => field; set { field = value; _headerBarBackgroundSet = true; } }
    internal bool HeaderBarBackgroundSet => _headerBarBackgroundSet;

    private bool _headerBarForegroundSet;
    /// <summary>
    /// A fixed colour for the header bar's title and action icons, as a hex string such as
    /// <c>"#FFFFFF"</c>, for a page whose top is a photo or a colour of its own. <see langword="null"/>
    /// follows the theme. When not set the value is inherited from the relevant <c>DefaultsConfig</c>.
    /// </summary>
    public string? HeaderBarForeground { get => field; set { field = value; _headerBarForegroundSet = true; } }
    internal bool HeaderBarForegroundSet => _headerBarForegroundSet;

    private bool _headerBarGlassSet;
    /// <summary>
    /// The Liquid Glass of the header bar's buttons on iOS 26: <see cref="Core.HeaderBarGlass.Regular"/>,
    /// <see cref="Core.HeaderBarGlass.Clear"/> for a bar that lies over a photo or a map, or
    /// <see cref="Core.HeaderBarGlass.Transient"/> for plain icons that show glass only while pressed. Where the
    /// buttons are not glass (Android, Windows), <see cref="Core.HeaderBarGlass.Clear"/> puts each one on a
    /// dark translucent circle, so it reads over the picture; <see cref="Core.HeaderBarGlass.Regular"/>
    /// changes nothing there. When not set the value is inherited from the relevant <c>DefaultsConfig</c>.
    /// </summary>
    public HeaderBarGlass HeaderBarGlass { get => field; set { field = value; _headerBarGlassSet = true; } }
    internal bool HeaderBarGlassSet => _headerBarGlassSet;

    private bool _statusBarStyleSet;
    /// <summary>
    /// The colour of the status bar's clock and icons while this page is shown. Applied when the
    /// page appears and again when the theme changes. On iOS it needs
    /// <c>UIViewControllerBasedStatusBarAppearance</c> set to <c>false</c> in Info.plist.
    /// When not set the value is inherited from the relevant <c>DefaultsConfig</c>.
    /// </summary>
    public StatusBarStyle StatusBarStyle { get => field; set { field = value; _statusBarStyleSet = true; } }
    internal bool StatusBarStyleSet => _statusBarStyleSet;

    private bool _keyboardAvoidanceSet;
    /// <summary>
    /// Whether the page's content and footer end above the on-screen keyboard while it is up, so a
    /// field at the foot of the page stays visible. Set it to <see langword="false"/> for a page that
    /// handles the keyboard itself; <see cref="ViewModelBase.KeyboardInset"/> is reported either way.
    /// When not set the value is inherited from the relevant <c>DefaultsConfig</c>.
    /// </summary>
    public bool KeyboardAvoidance { get => field; set { field = value; _keyboardAvoidanceSet = true; } }
    internal bool KeyboardAvoidanceSet => _keyboardAvoidanceSet;
}

/// <summary>
/// Marks a page as a full-screen region page that participates in Spine's stack navigation.
/// Apply this attribute to a class that derives from <see cref="SpinePage{TViewModel}"/>.
/// </summary>
/// <example>
/// <code>
/// [NavigableRegion(Title = "Home")]
/// public partial class HomePage { public HomePage() => InitializeComponent(); }
/// </code>
/// </example>
public sealed class NavigableRegionAttribute : NavigableAttribute
{
    /// <summary>Initializes a new <see cref="NavigableRegionAttribute"/> with default settings.</summary>
    public NavigableRegionAttribute()
        : base(NavigationPresentation.RegionPresentation) { }

    private NavigableRegionAttribute(NavigableRegionAttribute source, SpineOptions.RegionDefaultsConfig defaults)
        : base(source, defaults, NavigationPresentation.RegionPresentation)
    {
        IsTitleBarVisible = source.IsTitleBarVisibleSet ? source.IsTitleBarVisible : defaults.IsTitleBarVisible;
        SafeAreaEdges = source.SafeAreaEdgesSet ? source.SafeAreaEdges : defaults.SafeAreaEdges;
        ScrollInset = source.ScrollInsetSet ? source.ScrollInset : defaults.ScrollInset;
        HidesTabBar = source.HidesTabBarSet ? source.HidesTabBar : defaults.HidesTabBar;
        KeepLoaded = source.KeepLoaded;
        ScrollsUnderBottomBar = BottomBarDefault.LeavesBottomToSpine(defaults.ScrollUnderBottomBar, source.SafeAreaEdgesSet, SafeAreaEdges,
            source.ScrollInsetSet, ScrollInset);
    }

    internal NavigableRegionAttribute WithDefaults(SpineOptions.RegionDefaultsConfig defaults) => new(this, defaults);

    private bool _isTitleBarVisibleSet;
    /// <summary>
    /// Whether the native window title bar is shown when this page is active (desktop only).
    /// When not set the value is inherited from <see cref="SpineOptions.RegionDefaultsConfig.IsTitleBarVisible"/>.
    /// </summary>
    public bool IsTitleBarVisible { get => field; set { field = value; _isTitleBarVisibleSet = true; } }
    internal bool IsTitleBarVisibleSet => _isTitleBarVisibleSet;

    private bool _hidesTabBarSet;
    /// <summary>
    /// Whether the tab bar goes away while this page is pushed in a tab's stack, as UIKit's
    /// <c>hidesBottomBarWhenPushed</c>: it slides out as the page comes in and back as the page
    /// leaves. For a page such as Settings that is a place of its own rather than part of the tab.
    /// Outside the tab host it does nothing. When not set the value is inherited from
    /// <see cref="SpineOptions.RegionDefaultsConfig.HidesTabBar"/>.
    /// </summary>
    public bool HidesTabBar { get => field; set { field = value; _hidesTabBarSet = true; } }
    internal bool HidesTabBarSet => _hidesTabBarSet;

    /// <summary>
    /// Whether the page stays in the window, hidden, while the next page is shown over it, so that it
    /// is there at once when that page goes back. For a page whose views take a moment to draw again
    /// after leaving the window, as a GL view does (SkiaSharp's <c>SKGLView</c> on Android comes back
    /// blank for a few frames). Only the page right under the front one is kept. Its
    /// <see cref="VisualElement.Unloaded"/> is not raised meanwhile, so what it stops there keeps going.
    /// </summary>
    public bool KeepLoaded { get; set; }

    private bool _safeAreaEdgesSet;
    /// <summary>
    /// The edges on which Spine applies system-bar padding (safe area) for this page.
    /// Edges included here are padded by the content host — the page content stops at the system bar.
    /// Edges excluded cause the content to render edge-to-edge behind that bar; use
    /// <see cref="Plugin.Maui.Spine.Core.ViewModelBase.SafeAreaInsets"/> to offset your content manually.
    /// Defaults to <see cref="PageEdges.All"/> (all bars padded).
    /// When not set the value is inherited from <see cref="SpineOptions.RegionDefaultsConfig.SafeAreaEdges"/>.
    /// </summary>
    public PageEdges SafeAreaEdges { get => field; set { field = value; _safeAreaEdgesSet = true; } }
    internal bool SafeAreaEdgesSet => _safeAreaEdgesSet;

    private bool _scrollInsetSet;
    /// <summary>
    /// The edges on which the page's first scrolling view (<see cref="ScrollView"/> or <see cref="CollectionView"/>)
    /// takes the safe-area inset as a native content inset, so it can draw behind a bar the page excluded from
    /// <see cref="SafeAreaEdges"/> and still scroll its last row clear of it. Equivalent to setting
    /// <c>SafeArea.ScrollInset</c> on that view; a view that sets its own value keeps it.
    /// When not set the value is inherited from the relevant <c>DefaultsConfig</c>.
    /// </summary>
    public PageEdges ScrollInset { get => field; set { field = value; _scrollInsetSet = true; } }
    internal bool ScrollInsetSet => _scrollInsetSet;
}

/// <summary>
/// Marks a page as a region page that additionally roots a bottom tab.
/// Apply this attribute to a class that derives from <see cref="SpinePage{TViewModel}"/>.
/// When one or more <see cref="NavigableTabAttribute"/> pages are discovered, Spine hosts the app
/// in a native tab host (<c>UITabBarController</c> on iOS/Mac Catalyst, Material
/// <c>BottomNavigationView</c> on Android) with one navigation stack per tab.
/// Inside its own stack a tab page behaves exactly like a <see cref="NavigableRegionAttribute"/> page.
/// </summary>
/// <example>
/// <code>
/// [NavigableTab(Title = "Home", Icon = "tab_home.svg", Order = 0)]
/// public partial class HomePage { public HomePage() => InitializeComponent(); }
/// </code>
/// </example>
public sealed class NavigableTabAttribute : NavigableAttribute
{
    /// <summary>
    /// Initializes a new <see cref="NavigableTabAttribute"/>.
    /// A tab's stack lives as long as the app, so <see cref="NavigableAttribute.Lifetime"/>
    /// defaults to <see cref="ServiceLifetime.Singleton"/> (unlike the region default of Transient).
    /// </summary>
    public NavigableTabAttribute()
        : base(NavigationPresentation.RegionPresentation)
    {
        Lifetime = ServiceLifetime.Singleton;
    }

    private NavigableTabAttribute(NavigableTabAttribute source, SpineOptions.TabDefaultsConfig defaults)
        : base(source, defaults, NavigationPresentation.RegionPresentation)
    {
        Icon = source.Icon;
        Order = source.Order;
        TabTitle = source.TabTitle;
        IsTitleBarVisible = source.IsTitleBarVisibleSet ? source.IsTitleBarVisible : defaults.IsTitleBarVisible;
        SafeAreaEdges = source.SafeAreaEdgesSet ? source.SafeAreaEdges : defaults.SafeAreaEdges;
        ScrollInset = source.ScrollInsetSet ? source.ScrollInset : defaults.ScrollInset;
        ScrollsUnderBottomBar = BottomBarDefault.LeavesBottomToSpine(defaults.ScrollUnderBottomBar, source.SafeAreaEdgesSet, SafeAreaEdges,
            source.ScrollInsetSet, ScrollInset);
    }

    internal NavigableTabAttribute WithDefaults(SpineOptions.TabDefaultsConfig defaults) => new(this, defaults);

    /// <summary>
    /// Short SVG file name (e.g. <c>"tab_home.svg"</c>) rendered as the tab icon through the
    /// SvgIcon pipeline. Must be an embedded resource in a registered assembly.
    /// Icons should be monochrome/template-style — both platforms tint them natively for the
    /// selected/unselected states. When <see langword="null"/> the tab renders text-only.
    /// </summary>
    public string? Icon { get; init; }

    /// <summary>
    /// Position of this tab in the tab bar. Required in practice: assembly scan order is
    /// nondeterministic, so two tabs left at the default value fail startup validation
    /// as duplicates.
    /// </summary>
    public int Order { get; init; }

    /// <summary>
    /// Label shown in the tab bar. Defaults to <see cref="NavigableAttribute.Title"/> when empty —
    /// set this when the bar label should differ from the header-bar title. A key in the string store is looked up,
    /// as for <see cref="NavigableAttribute.Title"/>.
    /// </summary>
    public string TabTitle { get; init; } = string.Empty;

    /// <summary>The label rendered in the tab bar: <see cref="TabTitle"/>, falling back to <see cref="NavigableAttribute.Title"/>.</summary>
    internal string EffectiveTabTitle => string.IsNullOrEmpty(TabTitle) ? Title : TabTitle;

    private bool _isTitleBarVisibleSet;
    /// <summary>
    /// Whether the native window title bar is shown when this page is active (desktop only).
    /// When not set the value is inherited from <see cref="SpineOptions.TabDefaultsConfig.IsTitleBarVisible"/>.
    /// </summary>
    public bool IsTitleBarVisible { get => field; set { field = value; _isTitleBarVisibleSet = true; } }
    internal bool IsTitleBarVisibleSet => _isTitleBarVisibleSet;

    private bool _safeAreaEdgesSet;
    /// <summary>
    /// The edges on which Spine applies system-bar padding (safe area) for this page.
    /// Inside a tab host the bottom inset includes the native tab bar, so pages that include
    /// <see cref="PageEdges.Bottom"/> are padded above the bar while pages that exclude it
    /// render behind the bar (required for the iOS 26 Liquid Glass look) — use
    /// <see cref="Plugin.Maui.Spine.Core.ViewModelBase.SafeAreaInsets"/> to offset your content.
    /// When not set the value is inherited from <see cref="SpineOptions.TabDefaultsConfig.SafeAreaEdges"/>.
    /// </summary>
    public PageEdges SafeAreaEdges { get => field; set { field = value; _safeAreaEdgesSet = true; } }
    internal bool SafeAreaEdgesSet => _safeAreaEdgesSet;

    private bool _scrollInsetSet;
    /// <summary>
    /// The edges on which the page's first scrolling view (<see cref="ScrollView"/> or <see cref="CollectionView"/>)
    /// takes the safe-area inset as a native content inset, so it can draw behind a bar the page excluded from
    /// <see cref="SafeAreaEdges"/> and still scroll its last row clear of it. Equivalent to setting
    /// <c>SafeArea.ScrollInset</c> on that view; a view that sets its own value keeps it.
    /// When not set the value is inherited from the relevant <c>DefaultsConfig</c>.
    /// </summary>
    public PageEdges ScrollInset { get => field; set { field = value; _scrollInsetSet = true; } }
    internal bool ScrollInsetSet => _scrollInsetSet;
}

/// <summary>
/// Marks a page as a bottom-sheet modal that Spine presents using the platform sheet API.
/// Apply this attribute to a class that derives from <see cref="SpinePage{TViewModel}"/>.
/// </summary>
/// <example>
/// <code>
/// [NavigableSheet(
///     Title = "Options",
///     BackgroundPageOverlay = BackgroundPageOverlay.Dimmed,
///     AllowedDetents = [SheetDetent.Medium, SheetDetent.FullScreen])]
/// public partial class OptionsSheet { public OptionsSheet() => InitializeComponent(); }
/// </code>
/// </example>
public sealed class NavigableSheetAttribute : NavigableAttribute
{
    /// <summary>Initializes a new <see cref="NavigableSheetAttribute"/> with default settings.</summary>
    public NavigableSheetAttribute()
        : base(NavigationPresentation.SheetPresentation) { }

    private NavigableSheetAttribute(NavigableSheetAttribute source, SpineOptions.SheetDefaultsConfig defaults)
        : base(source, defaults, NavigationPresentation.SheetPresentation)
    {
        BackgroundPageOverlay = source.BackgroundPageOverlaySet ? source.BackgroundPageOverlay : defaults.BackgroundPageOverlay;
        SafeAreaEdges = source.SafeAreaEdgesSet ? source.SafeAreaEdges : defaults.SafeAreaEdges;
        ScrollInset = source.ScrollInsetSet ? source.ScrollInset : defaults.ScrollInset;
        ScrollsUnderBottomBar = BottomBarDefault.LeavesBottomToSpine(defaults.ScrollUnderBottomBar, source.SafeAreaEdgesSet, SafeAreaEdges,
            source.ScrollInsetSet, ScrollInset);
        (AllowedDetents, InitialDetent) = SheetDetent.WithDefaults(source.AllowedDetents, source.InitialDetent,
            defaults.AllowedDetents, defaults.InitialDetent);
        SurfaceColor = defaults.BackgroundColor;
        DarkSurfaceColor = defaults.DarkBackgroundColor ?? defaults.BackgroundColor;
    }

    /// <summary>The app-wide sheet surface colour (<c>SheetDefaults.BackgroundColor</c>), or <see langword="null"/> for the platform's.</summary>
    internal Color? SurfaceColor { get; }
    internal Color? DarkSurfaceColor { get; }

    internal NavigableSheetAttribute WithDefaults(SpineOptions.SheetDefaultsConfig defaults) => new(this, defaults);

    /// <summary>
    /// The detent the sheet snaps to when it first opens.
    /// Use one of the <see cref="SheetDetent"/> string constants, a percentage string such as <c>"50%"</c>,
    /// or an absolute pixel string such as <c>"300px"</c>.
    /// When empty the first entry in <see cref="AllowedDetents"/> is used; a sheet that takes the app's detents
    /// (<see cref="SpineOptions.SheetDefaultsConfig.AllowedDetents"/>) opens at the app's initial detent.
    /// </summary>
    public string InitialDetent { get; init; } = string.Empty;

    /// <summary>
    /// The set of detents the user can snap the sheet to.
    /// Each entry follows the same format as <see cref="InitialDetent"/>.
    /// Use the <see cref="SheetDetent"/> string constants for the built-in sizes:
    /// <see cref="SheetDetent.Compact"/>, <see cref="SheetDetent.Medium"/>,
    /// <see cref="SheetDetent.Expanded"/>, <see cref="SheetDetent.FullScreen"/>, and
    /// <see cref="SheetDetent.FitContent"/> for a sheet as tall as its content.
    /// When empty the app's <see cref="SpineOptions.SheetDefaultsConfig.AllowedDetents"/> are used, and
    /// <see cref="SheetDetent.Medium"/> when the app sets none.
    /// </summary>
    public string[] AllowedDetents { get; init; } = [];

    private bool _backgroundPageOverlaySet;
    /// <summary>
    /// Visual treatment applied to the page behind the sheet while it is open.
    /// When not set the value is inherited from <see cref="SpineOptions.SheetDefaultsConfig.BackgroundPageOverlay"/>.
    /// </summary>
    public BackgroundPageOverlay BackgroundPageOverlay { get => field; set { field = value; _backgroundPageOverlaySet = true; } }
    internal bool BackgroundPageOverlaySet => _backgroundPageOverlaySet;

    private bool _safeAreaEdgesSet;
    /// <summary>
    /// The edges on which Spine applies system-bar padding (safe area) for this sheet page.
    /// Edges included here are padded by the content host; excluded edges cause the content to
    /// render edge-to-edge behind that bar — use
    /// <see cref="Plugin.Maui.Spine.Core.ViewModelBase.SafeAreaInsets"/> to offset your content manually.
    /// When not set the value is inherited from <see cref="SpineOptions.SheetDefaultsConfig.SafeAreaEdges"/>.
    /// </summary>
    public PageEdges SafeAreaEdges { get => field; set { field = value; _safeAreaEdgesSet = true; } }
    internal bool SafeAreaEdgesSet => _safeAreaEdgesSet;

    private bool _scrollInsetSet;
    /// <summary>
    /// The edges on which the page's first scrolling view (<see cref="ScrollView"/> or <see cref="CollectionView"/>)
    /// takes the safe-area inset as a native content inset, so it can draw behind a bar the page excluded from
    /// <see cref="SafeAreaEdges"/> and still scroll its last row clear of it. Equivalent to setting
    /// <c>SafeArea.ScrollInset</c> on that view; a view that sets its own value keeps it.
    /// When not set the value is inherited from the relevant <c>DefaultsConfig</c>.
    /// </summary>
    public PageEdges ScrollInset { get => field; set { field = value; _scrollInsetSet = true; } }
    internal bool ScrollInsetSet => _scrollInsetSet;
}

/// <summary>
/// Marks a page as a lightbox: a full-screen image viewer on black, pushed onto the current stack
/// like a region page. Put a <see cref="Presentation.Lightbox"/> on it. The page grows out of the
/// thumbnail whose <see cref="Extensions.Transition.TagProperty"/> matches the image shown, and
/// shrinks back into the thumbnail of the image showing when it closes, by its close button, the
/// system back or a drag down. Apply it to a class that derives from <see cref="SpinePage{TViewModel}"/>.
/// </summary>
/// <remarks>
/// The header bar lies over the image, transparent with a white foreground, with a close button
/// in place of the back button; the status bar is light. A tap on the image hides and shows them.
/// The page has no edge back-swipe, because a swipe from the left edge pages to the previous image.
/// </remarks>
/// <example>
/// <code>
/// [NavigableLightbox]
/// public partial class PhotoPage : INavigableWithParameter&lt;PhotoSet&gt; { public PhotoPage() => InitializeComponent(); }
/// </code>
/// </example>
public sealed class NavigableLightboxAttribute : NavigableAttribute
{
    /// <summary>Initializes a new <see cref="NavigableLightboxAttribute"/> with default settings.</summary>
    public NavigableLightboxAttribute()
        : base(NavigationPresentation.RegionPresentation) { }

    private NavigableLightboxAttribute(NavigableLightboxAttribute source, SpineOptions.RegionDefaultsConfig defaults)
        : base(source, defaults, NavigationPresentation.RegionPresentation)
    {
        Share = source.Share;
        Save = source.Save;
        IsTitleBarVisible = defaults.IsTitleBarVisible;

        HeaderBar = HeaderBarMode.Overlay;
        LargeTitle = false;
        HeaderBarBackground = HeaderBarBackground.Transparent;
        HeaderBarForeground = "#FFFFFF";
        HeaderBarGlass = HeaderBarGlass.Clear;
        StatusBarStyle = StatusBarStyle.LightContent;
        KeyboardAvoidance = false;
    }

    internal NavigableLightboxAttribute WithDefaults(SpineOptions.RegionDefaultsConfig defaults) => new(this, defaults);

    /// <summary>Whether the header bar has a Share button that shares the image showing. Defaults to <see langword="true"/>.</summary>
    public bool Share { get; init; } = true;

    /// <summary>
    /// Whether the header bar has a Save button that saves the image showing to the photo library.
    /// Defaults to <see langword="true"/>. On iOS and Mac Catalyst it is shown only when the app's
    /// Info.plist has <c>NSPhotoLibraryAddUsageDescription</c>.
    /// </summary>
    public bool Save { get; init; } = true;

    /// <summary>Whether the native window title bar is shown (desktop only); the region default.</summary>
    internal bool IsTitleBarVisible { get; }
}
