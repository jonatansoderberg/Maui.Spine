using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Plugin.Maui.Spine.Core;

/// <summary>
/// Base class for all Spine page ViewModels.
/// Provides lifecycle hooks, observable navigation metadata, and the
/// <see cref="PageActions"/> collection used to populate header-bar buttons.
/// Inherit from this class and inject services via the primary constructor.
/// </summary>
/// <example>
/// <code>
/// public partial class HomePageViewModel(INavigationService _navigation) : ViewModelBase
/// {
///     [ObservableProperty]
///     private string? _greeting;
///
///     [PageAction("Save", Role = PageActionRole.Confirm)]
///     [RelayCommand]
///     private Task SaveAsync() { ... }
///
///     public override async Task OnAppearingAsync(NavigationDirection navigationDirection)
///     {
///         Greeting = await _service.LoadGreetingAsync();
///     }
/// }
/// </code>
/// </example>
public abstract partial class ViewModelBase : ObservableObject
{
    /// <summary>Page title text bound to the header or title bar.</summary>
    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    /// <summary>
    /// The title as formatted text, for a title whose parts differ: a word in another weight or colour. When set, the
    /// header bar shows it instead of <see cref="Title"/>; a span takes what it does not set (size, colour) from the
    /// header bar's title style. <see cref="Title"/> stays the page's name: it is what a screen reader reads.
    /// </summary>
    [ObservableProperty]
    public partial FormattedString? FormattedTitle { get; set; }

    /// <summary>
    /// An embedded SVG drawn right after the title in the header bar, <c>"Plus.svg"</c>: a mark that belongs to the
    /// title, such as a plan the user has. Its glyph stands about as tall as the title's capitals, centred with them, and fades and hides
    /// with it; a title too long for the bar truncates before the icon goes. Null, the default, draws none.
    /// </summary>
    [ObservableProperty]
    public partial string? TitleIcon { get; set; }

    /// <summary>The colour of <see cref="TitleIcon"/>; null, the default, is the title's own.</summary>
    [ObservableProperty]
    public partial Color? TitleIconColor { get; set; }

    /// <summary>Multiplies <see cref="TitleIcon"/>'s stroke widths, as <c>SvgImageSource.LineWidthScale</c>, to match the title's weight. 1 by default.</summary>
    [ObservableProperty]
    public partial double TitleIconLineWidthScale { get; set; } = 1;

    /// <summary>
    /// A menu the page's title opens, as iOS's navigation title menu and a Material top app bar's dropdown do: the title,
    /// in the header bar and as a <see cref="Presentation.HeaderBarLargeTitle"/>, ends in a small chevron, and a tap on
    /// either opens the platform's own menu at the title. A <see cref="MenuPicker"/> in it checks the current row, so the
    /// title can name what the page shows ("Living room") and the menu switch between the choices. Null, the default, or a
    /// menu without a visible row leaves the title as it is.
    /// </summary>
    [ObservableProperty]
    public partial MenuItems? TitleMenu { get; set; }

    /// <summary>
    /// A second, smaller line under the title in the header bar, as iOS 26's navigation subtitle: what of
    /// <see cref="Title"/> the page shows ("Stage 2" under the competition). With a <see cref="TitleMenu"/> the
    /// chevron ends this line, so the line names the current choice. Styled by the app's <c>HeaderBarTitleDetail</c>
    /// style when it has one, else in the platform's footnote size and a secondary colour. It fades and hides with the
    /// title, and stays in the bar's height. Null, the default, keeps the title on one line.
    /// </summary>
    [ObservableProperty]
    public partial string? TitleDetail { get; set; }

    /// <summary>Controls whether the native window title bar is shown (desktop only).</summary>
    [ObservableProperty]
    public partial bool IsTitleBarVisible { get; set; }

    /// <summary>
    /// The edges on which Spine applies system-bar padding (safe area) for this page.
    /// Set automatically by Spine on each navigation based on the page's
    /// <see cref="NavigableRegionAttribute.SafeAreaEdges"/> or <see cref="NavigableSheetAttribute.SafeAreaEdges"/>.
    /// Edges excluded from this value cause content to render edge-to-edge behind that bar —
    /// use <see cref="SafeAreaInsets"/> to offset your content manually on those edges.
    /// </summary>
    [ObservableProperty]
    public partial PageEdges SafeAreaEdges { get; set; }

    /// <summary>
    /// The recommended <see cref="Thickness"/> a page should apply as <c>Margin</c> or <c>Padding</c>
    /// to keep its content clear of the system bars it extends behind.
    /// Set automatically by Spine before <see cref="OnAppearingAsync"/> fires.
    /// An edge is non-zero only when that edge is <em>not</em> included in <see cref="SafeAreaEdges"/>
    /// (i.e., Spine is not padding it and the page must inset itself).
    /// </summary>
    [ObservableProperty]
    public partial Thickness SafeAreaInsets { get; set; }

    /// <summary>
    /// The edges on which the page's first scrolling view takes <see cref="SafeAreaInsets"/> as a
    /// native content inset. Resolved by Spine from the page's attribute or the relevant defaults
    /// and applied to that view before the page appears.
    /// </summary>
    [ObservableProperty]
    public partial PageEdges ScrollInset { get; set; }

    /// <summary>
    /// The raw system bar dimensions in device-independent pixels (status bar, navigation bar,
    /// display cutouts). Available on all platforms — non-zero on Android, <see cref="Thickness.Zero"/>
    /// on platforms that handle safe areas natively.
    /// Use this to build custom edge-to-edge layouts that need the exact bar measurements.
    /// Set automatically by Spine from <see cref="ISystemInsetsProvider"/> before navigation.
    /// </summary>
    [ObservableProperty]
    public partial Thickness SystemBarInsets { get; set; }

    /// <summary>
    /// How far the on-screen keyboard covers the region that shows this page, in device-independent
    /// units, or 0 while it is down. Spine lifts the page above it unless
    /// <see cref="KeyboardAvoidance"/> is off; a page that handles the keyboard itself reads it here.
    /// </summary>
    [ObservableProperty]
    public partial double KeyboardInset { get; set; }

    /// <summary>Whether Spine ends the page's content and footer above the on-screen keyboard. Set from the page's attribute.</summary>
    [ObservableProperty]
    public partial bool KeyboardAvoidance { get; set; }

    /// <summary>Whether the tab bar goes away while this page is pushed in a tab's stack. Set from <see cref="NavigableRegionAttribute.HidesTabBar"/>.</summary>
    public bool HidesTabBar { get; internal set; }

    /// <summary>Whether the page stays in the window while a page is shown over it. Set from <see cref="NavigableRegionAttribute.KeepLoaded"/>.</summary>
    internal bool KeepLoaded { get; set; }

    /// <summary>
    /// Whether the same page is shown again the next time it is opened. Set from <see cref="NavigableAttribute.Lifetime"/>;
    /// a page made for each time it is opened is let go when it is closed.
    /// </summary>
    internal bool IsReused { get; set; }

    /// <summary>Controls whether Spine's in-page header bar is shown for this page.</summary>
    [ObservableProperty]
    public partial bool IsHeaderBarVisible { get; set; }

    /// <summary>Controls whether the back button is shown in the header bar.</summary>
    [ObservableProperty]
    public partial bool IsBackButtonVisible { get; set; }

    /// <summary>Whether the header bar takes its own row or floats over the content. Set from the page's attribute.</summary>
    [ObservableProperty]
    public partial HeaderBarMode HeaderBarMode { get; set; }

    /// <summary>
    /// Whether the page opens on its own large title that collapses into the header bar. Set from
    /// the page's attribute; set it later to change the header while the page is shown.
    /// </summary>
    [ObservableProperty]
    public partial bool LargeTitle { get; set; }

    /// <summary>
    /// What is behind the header bar when content is under it. Set from the page's attribute; set it
    /// later to change the bar while the page is shown. The page is laid out again, under the bar or
    /// below it. <see cref="EffectiveHeaderBarBackground"/> is what Spine made of it.
    /// </summary>
    [ObservableProperty]
    public partial HeaderBarBackground HeaderBarBackground { get; set; }

    partial void OnHeaderBarBackgroundChanged(HeaderBarBackground value) => ReapplyHeaderBar?.Invoke();

    partial void OnHeaderBarModeChanged(HeaderBarMode value) => ReapplyHeaderBar?.Invoke();

    partial void OnLargeTitleChanged(bool value) => ReapplyHeaderBar?.Invoke();

    /// <summary>
    /// Resolves the header again after <see cref="HeaderBarBackground"/>, <see cref="HeaderBarMode"/>
    /// or <see cref="LargeTitle"/> changes on a page Spine has shown. Set by Spine when it applies the page's attribute.
    /// </summary>
    internal Action? ReapplyHeaderBar { get; set; }

    /// <summary>Whether the page's header bar lies in the Mac title bar row (<c>SpineOptions.MacOS.UnifiedTitleBar</c>).</summary>
    internal bool InTitleBarRow { get; set; }

    /// <summary>
    /// The header bar's height below <see cref="SystemBarInsets"/>: <see cref="Presentation.HeaderBarConstants.BarHeight"/>, or in the
    /// Mac title bar row the item row and as much again as the inset above it, so the bar ends as far below the window
    /// buttons and the title as it starts above them.
    /// </summary>
    internal double BarHeight => InTitleBarRow ? Presentation.HeaderBarConstants.Height + SystemBarInsets.Top : Presentation.HeaderBarConstants.BarHeight;

    /// <summary>The page's view, for measuring its content (<see cref="WindowHeightFor"/>).</summary>
    internal WeakReference<View>? PageView { get; set; }

    /// <summary>
    /// The window height that shows all of this page's scrolling content at <paramref name="windowWidth"/>, without
    /// scrolling: what lies outside the page's scroll view, its insets (the header bar, the title bar row) and the
    /// content's natural height, in the app's points. For <see cref="SuggestWindowSizes"/>. Null before the page has been
    /// laid out, or when it has no <see cref="ScrollView"/>.
    /// </summary>
    protected double? WindowHeightFor(double windowWidth) =>
        PageView?.TryGetTarget(out var view) == true ? Extensions.WindowMeasure.HeightFor(view, windowWidth) : null;

    /// <summary>The page's <see cref="NavigableLightboxAttribute"/> when it is a lightbox, otherwise <see langword="null"/>.</summary>
    internal NavigableLightboxAttribute? Lightbox { get; set; }

    /// <summary>
    /// How far a <see cref="LargeTitle"/> page's header has collapsed: 0 while the large title is
    /// in view, 1 once the header bar's own title has faded in. Follows the scroll offset, or the
    /// collapse of a hero under an overlay bar (<c>HeroCollectionView</c>); bind to it to fade
    /// something of the page's own, such as a greeting in a hero.
    /// </summary>
    [ObservableProperty]
    public partial double HeaderBarCollapseProgress { get; internal set; }

    /// <summary>
    /// Whether the bar's title follows <see cref="HeaderBarCollapseProgress"/> without a large title:
    /// a hero lies under the bar, and the title comes in as it closes.
    /// </summary>
    [ObservableProperty]
    internal partial bool HeaderBarTitleCollapses { get; set; }

    /// <summary>How far the header's background has faded in, 0 to 1. Read by the page presenter.</summary>
    [ObservableProperty]
    internal partial double ScrollEdgeProgress { get; set; }

    /// <summary>
    /// The background Spine resolved from <see cref="HeaderBarBackground"/> for this page, never
    /// <see cref="HeaderBarBackground.Auto"/>: what <c>Auto</c> means here, and <see cref="HeaderBarBackground.Solid"/>
    /// where a scroll edge value cannot be drawn (before iOS 26, or with Reduce Transparency on).
    /// </summary>
    [ObservableProperty]
    public partial HeaderBarBackground EffectiveHeaderBarBackground { get; internal set; } = HeaderBarBackground.Solid;

    /// <summary>
    /// Whether the page is laid out under the header bar: content starts there (Overlay) or scrolls
    /// under it. Only a <see cref="HeaderBarBackground.Solid"/> bar over a normal page, which hides
    /// whatever would be under it, keeps a row of its own.
    /// </summary>
    internal bool HeaderBarFloats =>
        HeaderBarMode == HeaderBarMode.Overlay || LargeTitle || EffectiveHeaderBarBackground != HeaderBarBackground.Solid;

    /// <summary>The view whose scroll offset the header follows, once Spine has found it.</summary>
    [ObservableProperty]
    internal partial View? HeaderBarScrollSource { get; set; }

    /// <summary>A fixed colour for the header bar's title and action icons, or <see langword="null"/> to follow the theme.</summary>
    [ObservableProperty]
    public partial Color? HeaderBarForeground { get; set; }

    /// <summary>The image the page named as lying behind its header bar (HeaderBar.Backdrop), once Spine follows the page.</summary>
    [ObservableProperty]
    internal partial Image? HeaderBarBackdrop { get; set; }

    /// <summary>The plain colour behind the whole header bar while a hero without a photo is under it, else <see langword="null"/>.</summary>
    [ObservableProperty]
    internal partial Color? HeaderBarBackdropColor { get; set; }

    /// <summary>Raised when the page's scroll source moved, and with it what lies behind the header bar.</summary>
    internal event Action? HeaderBarBackdropMoved;

    internal void RaiseHeaderBarBackdropMoved() => HeaderBarBackdropMoved?.Invoke();

    /// <summary>The glass of the header bar's buttons on iOS 26: frosted, or clear over a photo.</summary>
    [ObservableProperty]
    public partial HeaderBarGlass HeaderBarGlass { get; set; }

    /// <summary>The status bar style Spine applies while this page is shown.</summary>
    [ObservableProperty]
    public partial StatusBarStyle StatusBarStyle { get; set; }

    /// <summary>Where the page title is rendered — header bar or title bar.</summary>
    [ObservableProperty]
    public partial TitlePlacement TitlePlacement { get; set; }

    /// <summary>Horizontal alignment of the title text within the header bar.</summary>
    [ObservableProperty]
    public partial TitleAlignment TitleAlignment { get; set; }

    /// <summary>
    /// Actions displayed as buttons in the header bar. Declare them with
    /// <see cref="PageActionAttribute"/> on a command, or add instances here (the constructor is a
    /// good place). Adding, removing, or changing a property of an action while the page is
    /// showing updates the header bar.
    /// </summary>
    public ObservableCollection<PageAction> PageActions { get; } = new();

    /// <summary>
    /// The page's search field, shown with the header bar: created from <see cref="PageSearchAttribute"/>
    /// before the page first appears, or set by hand. <see langword="null"/> for none; set it to
    /// <see langword="null"/> or <see cref="PageSearch.IsVisible"/> to <see langword="false"/> to take the field away.
    /// </summary>
    [ObservableProperty]
    public partial PageSearch? Search { get; set; }

    partial void OnSearchChanged(PageSearch? oldValue, PageSearch? newValue)
    {
        if (oldValue is not null)
            oldValue.PropertyChanged -= OnSearchPropertyChanged;

        if (newValue is not null)
            newValue.PropertyChanged += OnSearchPropertyChanged;

        SyncSearchButton();
        SearchInPlace = newValue is { IsVisible: true, ShownForSearch: true };
        OnSearchLayoutChanged();
    }

    partial void OnIsHeaderBarVisibleChanged(bool value)
    {
        OnPropertyChanged(nameof(SearchLayout));
        OnPropertyChanged(nameof(SearchHidesHeaderBar));
    }

    // On Windows the field goes in the title bar while the page shows it, and in the row otherwise.
    partial void OnIsTitleBarVisibleChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowsTitleBar));
        OnSearchLayoutChanged();
    }

    /// <summary>
    /// Whether the window that shows the page draws no title bar: it is full screen. Set on Windows
    /// for the page the title bar shows, from scratch each time it shows it, as <see cref="IsInWindowTitleBar"/> is.
    /// </summary>
    internal bool IsWindowTitleBarHidden
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            OnPropertyChanged(nameof(ShowsTitleBar));
            OnSearchLayoutChanged();
        }
    }

    /// <summary>
    /// Whether the window's title bar is on screen with the page: the page asks for it and the window
    /// draws one. Otherwise the header bar keeps the page's actions and its search field.
    /// </summary>
    internal bool ShowsTitleBar => IsTitleBarVisible && !IsWindowTitleBarHidden;

    private void OnSearchPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PageSearch.IsVisible) && sender is PageSearch search)
        {
            if (search is { IsVisible: true, ShownForSearch: true })
                SearchInPlace = true;
            else if (!search.IsVisible && _searchAnimations == 0)
                SearchInPlace = false;

            SyncSearchButton();
            OnSearchLayoutChanged();
        }
        else if (e.PropertyName is nameof(PageSearch.Placement))
        {
            SyncSearchButton();
            OnSearchLayoutChanged();
        }
        else if (e.PropertyName is nameof(PageSearch.IsActive))
            OnPropertyChanged(nameof(SearchHidesHeaderBar));
    }

    private PageAction? _searchButton;

    /// <summary>
    /// Keeps the header bar's search button for a search with <see cref="SearchPlacement.Button"/>: the field is
    /// hidden at rest, the button starts the search, and it is shown whenever the field is not. With
    /// <paramref name="last"/> the button goes after the page's other actions, so it is the innermost of the
    /// trailing buttons and the field on iPad and the Mac opens where it was.
    /// </summary>
    internal void SyncSearchButton(bool last = false)
    {
        // Windows has its field in the title bar, where there is no button to put it behind.
        if (Search is not { Placement: SearchPlacement.Button } search || OperatingSystem.IsWindows())
        {
            if (_searchButton is not { } button)
                return;

            _searchButton = null;
            PageActions.Remove(button);

            if (Search is { IsVisible: false, IsActive: false } shown)
                shown.IsVisible = true;

            return;
        }

        if (_searchButton is null)
        {
            _searchButton = new PageAction(null, new CommunityToolkit.Mvvm.Input.RelayCommand(StartSearch))
            {
                Icon = "search.svg",
                Description = Common.SpineStrings.Current["Spine.Header.Search"],
            };
            PageActions.Add(_searchButton);

            // After the button is there: hiding the field comes back here through its change.
            if (search is { IsVisible: true, IsActive: false })
                search.IsVisible = false;
        }
        else if (last && PageActions.IndexOf(_searchButton) is var index && index >= 0 && index < PageActions.Count - 1)
        {
            PageActions.Move(index, PageActions.Count - 1);
        }

        _searchButton.IsVisible = !search.IsVisible;
    }

    private void StartSearch()
    {
        if (Search is { } search)
            search.IsActive = true;
    }

    // The row below the bar changes the top inset of a page under a floating header.
    private void OnSearchLayoutChanged()
    {
        OnPropertyChanged(nameof(SearchLayout));
        OnPropertyChanged(nameof(SearchHidesHeaderBar));
        ReapplyHeaderBar?.Invoke();
    }

    /// <summary>Whether the page is shown in a sheet. Set from its attribute.</summary>
    internal bool InSheet { get; set; }

    /// <summary>Whether the region that shows the page is too narrow for a search field in its header bar. Set by the region.</summary>
    internal bool IsCompactWidth
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            OnSearchLayoutChanged();
        }
    }

    /// <summary>
    /// Whether the field takes the header bar's own row rather than a row below it: it was hidden
    /// when its search started (<see cref="PageSearch.ShownForSearch"/>), so the bar and the field
    /// change places and the content stays where it is. It stays set until the bar has come back,
    /// so the field fades out in its place as the bar comes in.
    /// </summary>
    internal bool SearchInPlace { get; private set; }

    private int _searchAnimations;

    /// <summary>
    /// Counts the region's animations of <see cref="SearchProgress"/>, which may overlap: a field
    /// shown in place stays until the last one has finished.
    /// </summary>
    internal void SearchAnimationStarted() => _searchAnimations++;

    /// <inheritdoc cref="SearchAnimationStarted"/>
    internal void SearchAnimationFinished()
    {
        _searchAnimations = Math.Max(0, _searchAnimations - 1);
        ReleaseSearchInPlace();
    }

    // The bar is back: a field shown in place for the search that ended goes, and one the page
    // showed meanwhile moves to the row below the bar.
    private void ReleaseSearchInPlace()
    {
        if (!SearchInPlace || _searchAnimations > 0 || Search is { IsVisible: true, ShownForSearch: true })
            return;

        SearchInPlace = false;
        OnSearchLayoutChanged();
    }

    /// <summary>
    /// Whether the window's title bar hosts this page: set on Windows, with
    /// <see cref="SpineOptions.WindowsPlatformOptions.SearchInTitleBar"/>, for the root region's page
    /// the title bar shows, and cleared while the window's title bar is not Spine's. Every other page
    /// keeps its field with the header bar.
    /// </summary>
    /// <remarks>
    /// Left set when the page goes under a pushed page or another tab, so its row does not appear
    /// under the transition; it is set again from scratch whenever the title bar shows the page.
    /// </remarks>
    internal bool IsInWindowTitleBar
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            OnSearchLayoutChanged();
        }
    }

    /// <summary>
    /// Where Spine shows <see cref="Search"/>: in the window's title bar on Windows while the page
    /// shows it and the title bar hosts the page, otherwise with the header bar, and nowhere without one.
    /// </summary>
    internal Presentation.SearchLayout SearchLayout => ResolveSearchLayout(IsInWindowTitleBar);

    /// <summary>Where <see cref="Search"/> would go if the title bar hosted the page (<paramref name="inTitleBar"/>) or not.</summary>
    internal Presentation.SearchLayout ResolveSearchLayout(bool inTitleBar) =>
        Search is { } search && (search.IsVisible || SearchInPlace)
            ? Presentation.SearchLayoutRules.Resolve(
                search.Placement,
                InSheet,
                headerBar: IsHeaderBarVisible,
                titleBarShown: ShowsTitleBar && Lightbox is null,
                titleBarHostsPage: inTitleBar,
                trailing: Presentation.SearchField.FitsTrailing(IsCompactWidth))
            : Presentation.SearchLayout.None;

    /// <summary>
    /// How much the search row adds below the header bar: its height at rest, nothing once a search
    /// has taken the bar's row (the content moves up into the row's place as the field goes up into
    /// the bar's), and nothing for a field in the bar's row (<see cref="SearchInPlace"/>).
    /// </summary>
    internal double SearchRowHeight =>
        SearchLayout is Presentation.SearchLayout.Row && !SearchInPlace
            ? Presentation.HeaderBarConstants.SearchRowHeight * (1 - SearchProgress)
            : 0;

    /// <summary>
    /// The page's own row under the header bar (<see cref="SpinePage{TViewModel}.HeaderRow"/>) as tall as it measures,
    /// set by the presenter that hosts it; 0 without one.
    /// </summary>
    internal double HeaderRowRestHeight { get; set; }

    /// <summary>How much the page's header row adds below the header bar: its height, less as a search takes the bar's place.</summary>
    internal double HeaderRowHeight => HeaderRowRestHeight * (1 - SearchProgress);

    /// <summary>
    /// Whether the header bar gives way to the search row while a search is going on, as a
    /// <c>UISearchController</c> hides its navigation bar: in the row only, so not where the field
    /// sits in the bar (iPad, Mac), and not on Windows (see <see cref="Presentation.SearchField.HidesHeaderBar"/>).
    /// </summary>
    internal bool SearchHidesHeaderBar =>
        Presentation.SearchField.HidesHeaderBar && Search is { IsActive: true } && SearchLayout is Presentation.SearchLayout.Row;

    /// <summary>
    /// How far the header bar has given way to an active search, from 0 (the bar shows) to 1 (the
    /// field has taken its place). Moved by the region, which animates it.
    /// </summary>
    internal double SearchProgress
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// The first visible action with <see cref="PageActionPlacement.Secondary"/> placement,
    /// or <see langword="null"/> if none exists.
    /// Bound to the secondary (right-hand) action slot in the header bar.
    /// </summary>
    public PageAction? DefaultPageAction => PageActions.FirstOrDefault(a => a is { IsVisible: true, Placement: PageActionPlacement.Secondary });

    /// <summary>
    /// Called by Spine when the page becomes visible.
    /// Override to load data, populate <see cref="PageActions"/>, or react to the
    /// <paramref name="navigationDirection"/>.
    /// </summary>
    /// <param name="navigationDirection">Whether the page was navigated <i>to</i> or returned <i>back</i> to.</param>
    public virtual Task OnAppearingAsync(NavigationDirection navigationDirection) => Task.CompletedTask;

    /// <summary>
    /// Called by Spine just before the page is hidden (navigating away or closing the sheet).
    /// </summary>
    /// <param name="navigationDirection">The direction of the navigation that is about to occur.</param>
    public virtual Task OnDisappearingAsync(NavigationDirection navigationDirection) => Task.CompletedTask;

    /// <summary>
    /// Called by Spine when the app returns to the foreground, or its window is activated again,
    /// while this page is shown: the current page of the region or of the selected tab, and of an
    /// open sheet together with the page under it. Override to refresh what may have changed while
    /// the app was away, such as today's date or data from a server.
    /// </summary>
    /// <remarks>
    /// Not called on the first activation at launch, which <see cref="OnAppearingAsync"/> already
    /// covers — only after a deactivation. Anything that takes the window out of the foreground or
    /// out of focus counts: going to the background, but also the notification shade, a system
    /// dialog, or another window on the desktop. Pages that are not shown (covered by another page
    /// on the stack, or on another tab) are not called; they get <see cref="OnAppearingAsync"/> when
    /// they are shown again.
    /// </remarks>
    public virtual Task OnResumedAsync() => Task.CompletedTask;

    /// <summary>
    /// Whether this page has already been told it is showing.
    /// </summary>
    /// <remarks>
    /// One appearance is one announcement. Two announcements mean two rounds of
    /// <see cref="OnAppearingAsync"/> running at once and writing the same properties in an order
    /// neither of them decides — measured on Mac Catalyst, where realizing the first tab announced
    /// it and the host page's own <c>OnAppearing</c> announced it again, and where every sheet was
    /// announced once before it was presented and once more when its region took it (#140).
    /// </remarks>
    private bool _appeared;

    /// <summary>The page's own <see cref="SpinePage{TViewModel}.OnAppearing"/> and <see cref="SpinePage{TViewModel}.OnDisappearing"/>.</summary>
    internal event Action<NavigationDirection>? ViewAppearing;

    /// <inheritdoc cref="ViewAppearing"/>
    internal event Action<NavigationDirection>? ViewDisappearing;

    /// <summary>
    /// Announces the appearing, unless this page has already been told.
    /// </summary>
    internal Task SendAppearingAsync(NavigationDirection navigationDirection)
    {
        if (_appeared)
            return Task.CompletedTask;

        _appeared = true;
        BeginLifetime();
        ViewAppearing?.Invoke(navigationDirection);

        return OnAppearingAsync(navigationDirection);
    }

    /// <summary>Announces the disappearing, which begins the next appearance.</summary>
    internal Task SendDisappearingAsync(NavigationDirection navigationDirection)
    {
        if (!_appeared)
            return Task.CompletedTask;

        _appeared = false;
        EndLifetime();

        // A page that leaves ends its search, so the keyboard goes down with it (a pop, a push, a
        // sheet dismissed, another tab), as UIKit does with a search controller's view controller.
        if (Search is { IsActive: true } search)
            search.IsActive = false;

        ViewDisappearing?.Invoke(navigationDirection);

        return OnDisappearingAsync(navigationDirection);
    }

    /// <summary>
    /// Forgets that this page was told it is showing, so the next announcement lands.
    /// </summary>
    /// <remarks>
    /// A page replaced as a region's root is never told it disappeared — the stack is simply
    /// emptied under it — and would otherwise carry a stale "already showing" for the rest of the
    /// run and never appear again.
    /// </remarks>
    internal void ForgetAppearance()
    {
        // A sheet's page has been told already when its sheet closed; ending its lifetime again would run its
        // unsubscribes twice.
        if (!_appeared)
            return;

        _appeared = false;
        EndLifetime();
    }

    // --- Work that lives with the page -------------------------------------------------------

    private static readonly CancellationToken _cancelled = new(canceled: true);
    private CancellationTokenSource? _lifetime;
    private readonly List<PollLoop> _polls = [];
    private readonly List<(Action Subscribe, Action Unsubscribe)> _whileVisible = [];
    private readonly List<TaskState> _loads = [];
    private bool _suspended;

    /// <summary>
    /// A token that is cancelled when the page disappears (navigated away from, its sheet closed,
    /// its tab left) and renewed each time it appears. Pass it to loads started for this page so
    /// they stop with it; before the first appearance and while hidden it is already cancelled.
    /// It does not cancel when the app merely goes to the background — the page is still the one
    /// on screen; use <see cref="Poll"/> for work that should pause then.
    /// </summary>
    public CancellationToken PageLifetime => _lifetime?.Token ?? _cancelled;

    /// <summary>
    /// Runs <paramref name="work"/> on the UI thread when the page appears and then every
    /// <paramref name="interval"/>; pauses while the page is hidden or the window is deactivated
    /// (background, notification shade, another window), and runs again at once when the page
    /// reappears or the window is activated. Register once, from the constructor or
    /// <see cref="OnAppearingAsync"/>; the registration lives as long as the view model.
    /// An exception thrown by <paramref name="work"/> is logged and the loop goes on.
    /// </summary>
    protected void Poll(TimeSpan interval, Func<CancellationToken, Task> work) => Add(new PollLoop(interval, work));

    /// <summary>
    /// Runs <paramref name="work"/> on the UI thread when the page appears and then each time the local clock passes
    /// <paramref name="boundary"/>: on the minute for a clock or a "3 min ago" label, at midnight for "today". The
    /// rest is as for the other <see cref="Poll(TimeSpan, Func{CancellationToken, Task})"/>: it pauses while the page
    /// is hidden or the window is deactivated and runs at once on the way back, so a label is never a boundary
    /// behind. A clock set by hand and a new time zone are followed within a minute.
    /// </summary>
    /// <example>
    /// <code>
    /// Poll(ClockBoundary.Minute, _ => { Time = DateTime.Now.ToString("t"); return Task.CompletedTask; });
    /// </code>
    /// </example>
    /// <param name="boundary">The point on the clock to run at.</param>
    /// <param name="work">The work, given a token that is cancelled when the poll pauses.</param>
    /// <param name="timeProvider">The clock; the system's when null. A test passes its own.</param>
    protected void Poll(ClockBoundary boundary, Func<CancellationToken, Task> work, TimeProvider? timeProvider = null) =>
        Add(new PollLoop(boundary, work, timeProvider));

    private void Add(PollLoop poll)
    {
        _polls.Add(poll);

        if (_appeared && !_suspended)
            poll.Start();
    }

    /// <summary>
    /// Subscribes <paramref name="handler"/> while the page is showing: <paramref name="subscribe"/>
    /// runs when the page appears, <paramref name="unsubscribe"/> when it disappears, and the
    /// handler is marshalled to the UI thread. For an event of type <see cref="Action"/>.
    /// </summary>
    /// <example>
    /// <code>
    /// WhileVisible(h => _activities.ActivitiesChanged += h, h => _activities.ActivitiesChanged -= h, OnActivitiesChanged);
    /// </code>
    /// </example>
    protected void WhileVisible(Action<Action> subscribe, Action<Action> unsubscribe, Action handler)
    {
        void Marshalled() => OnMainThread(handler);
        Register(() => subscribe(Marshalled), () => unsubscribe(Marshalled));
    }

    /// <summary>Subscribes while the page is showing; for an event of type <see cref="Action{T}"/>.</summary>
    protected void WhileVisible<T>(Action<Action<T>> subscribe, Action<Action<T>> unsubscribe, Action<T> handler)
    {
        void Marshalled(T value) => OnMainThread(() => handler(value));
        Register(() => subscribe(Marshalled), () => unsubscribe(Marshalled));
    }

    /// <summary>Subscribes while the page is showing; for an event of type <see cref="EventHandler{TEventArgs}"/>.</summary>
    protected void WhileVisible<TEventArgs>(Action<EventHandler<TEventArgs>> subscribe, Action<EventHandler<TEventArgs>> unsubscribe, EventHandler<TEventArgs> handler)
    {
        void Marshalled(object? sender, TEventArgs args) => OnMainThread(() => handler(sender, args));
        Register(() => subscribe(Marshalled), () => unsubscribe(Marshalled));
    }

    /// <summary>
    /// Runs <paramref name="subscribe"/> when the page appears and <paramref name="unsubscribe"/>
    /// when it disappears, for anything the typed overloads do not fit. Nothing is marshalled.
    /// </summary>
    protected void WhileVisible(Action subscribe, Action unsubscribe) => Register(subscribe, unsubscribe);

    /// <summary>
    /// A load that lives with the page: it runs when the page first appears, is cancelled when the
    /// page disappears, and runs again on the next appearance if it was cancelled before it gave a
    /// result or if it failed. A page that already shows a result is not loaded again when it
    /// reappears; call <see cref="TaskState.LoadAsync"/> from <see cref="OnAppearingAsync"/> or
    /// <see cref="OnResumedAsync"/> for that. Call from the constructor; show the state with a
    /// <see cref="Presentation.StateView"/>.
    /// </summary>
    /// <example>
    /// <code>
    /// public TaskState&lt;IReadOnlyList&lt;Competition&gt;&gt; Competitions { get; }
    ///
    /// public CompetitionsPageViewModel(ICompetitionsApi api)
    /// {
    ///     Competitions = Load(ct => api.GetCompetitionsAsync(ct), isEmpty: list => list.Count == 0);
    /// }
    /// </code>
    /// </example>
    /// <param name="load">The load, given a token that is cancelled when the page disappears.</param>
    /// <param name="isEmpty">Whether a result counts as empty, which shows the empty state instead of the content.</param>
    /// <param name="placeholder">A value to show until the first result, such as a few empty rows for a skeleton.</param>
    protected TaskState<T> Load<T>(Func<CancellationToken, Task<T>> load, Func<T, bool>? isEmpty = null, Func<T>? placeholder = null)
    {
        var state = new TaskState<T>(load, isEmpty, placeholder) { Lifetime = () => PageLifetime };
        _loads.Add(state);

        if (_appeared)
            _ = state.LoadAsync();

        return state;
    }

    private void Register(Action subscribe, Action unsubscribe)
    {
        _whileVisible.Add((subscribe, unsubscribe));

        if (_appeared)
            subscribe();
    }

    private static void OnMainThread(Action action)
    {
        if (MainThread.IsMainThread)
            action();
        else
            MainThread.BeginInvokeOnMainThread(action);
    }

    private void BeginLifetime()
    {
        _lifetime = new CancellationTokenSource();
        _suspended = false;

        foreach (var (subscribe, _) in _whileVisible)
            subscribe();

        foreach (var poll in _polls)
            poll.Start();

        foreach (var state in _loads)
        {
            if (state.NeedsLoad)
                _ = state.LoadAsync();
        }
    }

    private void EndLifetime()
    {
        foreach (var poll in _polls)
            poll.Stop();

        foreach (var (_, unsubscribe) in _whileVisible)
            unsubscribe();

        _lifetime?.Cancel();
        _lifetime?.Dispose();
        _lifetime = null;
    }

    /// <summary>The window went out of the foreground while this page is shown: polls pause.</summary>
    internal void SendSuspended()
    {
        if (!_appeared || _suspended)
            return;

        _suspended = true;

        foreach (var poll in _polls)
            poll.Stop();
    }

    /// <summary>The window is back while this page is shown: polls run again at once.</summary>
    internal void SendResumed()
    {
        if (!_appeared || !_suspended)
            return;

        _suspended = false;

        foreach (var poll in _polls)
            poll.Start();
    }

    /// <summary>
    /// Called when the page is dismissed (via back navigation or sheet close) without an explicit
    /// result being returned via <see cref="INavigationService.ReturnAsync"/>.
    /// Override to perform cleanup or default-result logic.
    /// </summary>
    public virtual Task OnDismissedAsync() => Task.CompletedTask;

    /// <summary>
    /// Called before a back navigation is executed. Return <see langword="false"/> to cancel the back
    /// gesture (e.g., to prompt the user to save unsaved changes).
    /// </summary>
    public virtual Task<bool> OnBackRequestedAsync() => Task.FromResult(true);

    /// <summary>
    /// Called before a sheet close is executed. Return <see langword="false"/> to cancel the dismissal.
    /// </summary>
    public virtual Task<bool> OnCloseRequestedAsync() => Task.FromResult(true);

    /// <summary>
    /// Window sizes that fit this page's content, offered when the header bar is right-clicked on the Mac and in the
    /// window's system menu on Windows (a right-click on the title row, Alt+Space): one
    /// column of cards, two, the whole list without scrolling. Asked each time the menu opens, so they follow the
    /// content. <paramref name="screen"/> is the room the screen leaves, in the app's points. None by default, and
    /// then right-clicking does nothing.
    /// </summary>
    public virtual IReadOnlyList<WindowSize> SuggestWindowSizes(Size screen) => [];

    /// <summary>
    /// Gives the window the size this page suggests for its width (<see cref="SuggestWindowSizes"/>), smaller or
    /// larger: after the content changed, for example when an item was hidden. On the Mac and Windows; elsewhere it does
    /// nothing.
    /// </summary>
    protected void FitWindowToContent() => WindowFitter?.Invoke(this);

    internal static Action<ViewModelBase>? WindowFitter { get; set; }

    /// <summary>
    /// Called on a tab root's ViewModel when its already-active tab is re-selected while the
    /// stack is at the root. Override for scroll-to-top handling. Only invoked for pages
    /// decorated with <see cref="NavigableTabAttribute"/>.
    /// </summary>
    public virtual Task OnTabReselectedAsync() => Task.CompletedTask;

    /// <summary>
    /// Holds the pending <see cref="TaskCompletionSource{T}"/> for an in-progress
    /// <c>NavigateToWithResultAsync</c> call targeting this page.  Managed by
    /// <c>NavigationService</c> and <c>NavigationRegionViewModel</c>.
    /// </summary>
    internal TaskCompletionSource<object?>? PendingResult { get; set; }

    /// <summary>Initializes the ViewModel and subscribes to <see cref="PageActions"/> collection changes.</summary>
    protected ViewModelBase()
    {
        PageActions.CollectionChanged += OnPageActionsCollectionChanged;
    }

    /// <summary>
    /// Raised when <see cref="PageActions"/> changes or any action in it changes a property,
    /// so the header bar can resolve its slots again.
    /// </summary>
    internal event Action? PageActionsChanged;

    /// <summary>Whether the actions declared with <see cref="PageActionAttribute"/> have been added.</summary>
    internal bool DeclaredActionsAdded { get; set; }

    /// <summary>The attribute's title when it is a key in the string store, so a culture change gives the new text.</summary>
    internal Services.KeyedText AttributeTitle;

    /// <summary>Whether the page's view tells this view model about a culture change.</summary>
    internal bool FollowsCulture { get; set; }

    /// <summary>Gives the attribute's title and the declared actions' texts again after a culture change.</summary>
    internal void RefreshKeyedTexts()
    {
        if (AttributeTitle.TryRefresh(Title, out var title))
            Title = title;

        foreach (var action in PageActions)
            action.RefreshKeyedText();
    }

    private readonly HashSet<PageAction> _watchedActions = [];

    private void OnPageActionsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Reset carries no old items, so reconcile against the collection instead of the event.
        foreach (var action in _watchedActions.Where(a => !PageActions.Contains(a)).ToList())
        {
            action.PropertyChanged -= OnPageActionPropertyChanged;
            _watchedActions.Remove(action);
        }

        foreach (var action in PageActions)
        {
            if (_watchedActions.Add(action))
                action.PropertyChanged += OnPageActionPropertyChanged;
        }

        OnPropertyChanged(nameof(DefaultPageAction));
        PageActionsChanged?.Invoke();
    }

    private void OnPageActionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PageAction.IsVisible))
            OnPropertyChanged(nameof(DefaultPageAction));

        PageActionsChanged?.Invoke();
    }

}