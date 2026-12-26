using System.Runtime.CompilerServices;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;

namespace Plugin.Maui.Spine.Services;

/// <summary>
/// Applies a page's resolved <see cref="NavigableAttribute"/> metadata to its ViewModel.
/// Shared between <see cref="NavigationService"/> and tab realization in
/// <see cref="Presentation.SpineTabbedHostPage"/>.
/// </summary>
internal static class NavigableMeta
{
    /// <summary>
    /// The attribute's title, or the store's text when it is a key there. A page whose attribute has no title keeps
    /// the one its view model gave itself.
    /// </summary>
    static void ApplyTitle(View view, ViewModelBase vm, string title)
    {
        if (title.Length > 0)
            vm.Title = vm.AttributeTitle.Resolve(title)!;

        if (vm.FollowsCulture)
            return;

        vm.FollowsCulture = true;
        SpineTheme.Track(view, vm.RefreshKeyedTexts);
    }

    public static void Apply(View view, NavigableAttribute meta, ISystemInsetsProvider insetsProvider)
    {
        if (view.BindingContext is not ViewModelBase vm)
            return;

        vm.InSheet = meta.Presentation is NavigationPresentation.Sheet;
        vm.IsReused = meta.Lifetime is not ServiceLifetime.Transient;
        PageActionDiscovery.Populate(vm);

        // Setting the attribute's values below is not a change made by the page.
        vm.ReapplyHeaderBar = null;

        ApplyTitle(view, vm, meta.Title);
        vm.TitlePlacement = meta.TitlePlacement;
        vm.TitleAlignment = meta.TitleAlignment;
        vm.IsHeaderBarVisible = meta.IsHeaderBarVisible;
        vm.IsBackButtonVisible = meta.IsBackButtonVisible;
        vm.HeaderBarMode = meta.HeaderBar;
        vm.LargeTitle = meta.LargeTitle;
        vm.HeaderBarBackground = meta.HeaderBarBackground;
        vm.HeaderBarForeground = meta.HeaderBarForeground is { } hex && Color.TryParse(hex, out var foreground) ? foreground : null;
        vm.HeaderBarGlass = meta.HeaderBarGlass;
        vm.StatusBarStyle = meta.StatusBarStyle;
        vm.KeyboardAvoidance = meta.KeyboardAvoidance;

        if (meta is NavigableTabAttribute tabMeta)
        {
            vm.IsTitleBarVisible = tabMeta.IsTitleBarVisible;
            vm.SafeAreaEdges = tabMeta.SafeAreaEdges;
            vm.ScrollInset = tabMeta.ScrollInset;
        }
        else if (meta is NavigableRegionAttribute regionMeta)
        {
            vm.IsTitleBarVisible = regionMeta.IsTitleBarVisible;
            vm.SafeAreaEdges = regionMeta.SafeAreaEdges;
            vm.ScrollInset = regionMeta.ScrollInset;
            vm.HidesTabBar = regionMeta.HidesTabBar;
            vm.KeepLoaded = regionMeta.KeepLoaded;
        }
        else if (meta is NavigableSheetAttribute sheetMeta)
        {
            vm.SafeAreaEdges = sheetMeta.SafeAreaEdges;
            vm.ScrollInset = sheetMeta.ScrollInset;
        }
        else if (meta is NavigableLightboxAttribute lightboxMeta)
        {
            // The image fills the screen; the header bar and the caption keep clear of the bars.
            vm.IsTitleBarVisible = lightboxMeta.IsTitleBarVisible;
            vm.SafeAreaEdges = PageEdges.None;
            vm.ScrollInset = PageEdges.None;
            vm.Lightbox = lightboxMeta;
        }

        ScrollUnderBottomBar(view, vm, meta);

        vm.EffectiveHeaderBarBackground = ResolveBackground(view, vm, meta);
        vm.PageView = new WeakReference<View>(view);

        // Populate raw system bar dimensions and the per-page complement insets.
        var insets = Presentation.NavigationRegion.SystemBarInsetsFor(vm, insetsProvider, meta is NavigableRegionAttribute or NavigableLightboxAttribute);
        vm.SystemBarInsets = insets;
        vm.SafeAreaInsets = Presentation.NavigationRegion.SafeAreaInsetsFor(vm, insets);

        // The page's own value on the view wins; the attribute only fills in a view that says nothing.
        if (vm.ScrollInset != PageEdges.None
            && FindFirstScrollable(view) is { } scrollable
            && !scrollable.IsSet(SafeArea.ScrollInsetProperty))
        {
            SafeArea.SetScrollInset(scrollable, vm.ScrollInset);
            if (vm.ScrollInset.HasFlag(PageEdges.Bottom) && !scrollable.IsSet(SafeArea.BottomSpaceProperty))
                SafeArea.SetBottomSpace(scrollable, Presentation.HeaderBarConstants.PageBottomSpace);
        }

        if (vm.HeaderBarFloats)
            HeaderBar.Track(view, vm);

        vm.ReapplyHeaderBar = () => ReapplyHeaderBar(view, vm, meta, insetsProvider);
    }

    // Scroll sources whose bottom inset Spine set, so a page shown again is still recognised as one that left it to Spine.
    static readonly ConditionalWeakTable<View, object> BottomInsetBySpine = new();

    /// <summary>
    /// A page whose scroll source reaches its bottom edge scrolls under the bottom bar (home indicator, gesture bar,
    /// floating tab bar) instead of stopping above it, where the content would be cut off while scrolling: the bottom
    /// edge comes out of the page's safe area and the scroll source takes it as a scroll inset.
    /// The scroll source also gets the space after its last row (<see cref="SafeArea.BottomSpaceProperty"/>), unless it
    /// has its own.
    /// Only when the page leaves its bottom edge to Spine (<see cref="NavigableAttribute.ScrollsUnderBottomBar"/>) and the
    /// view does not set its own <see cref="SafeArea.ScrollInsetProperty"/>. Not on a page with a footer: the footer is
    /// what reaches the bottom edge, and without the bottom of the safe area it sat on the home indicator, its buttons
    /// cut by the screen's rounded corners (a chat's composer).
    /// </summary>
    static void ScrollUnderBottomBar(View view, ViewModelBase vm, NavigableAttribute meta)
    {
        if (!meta.ScrollsUnderBottomBar
            || view is IPageFooterSource { Footer: not null }
            || (HeaderBar.GetScrollSource(view) ?? FindFirstScrollable(view)) is not { } source
            || !FillsToBottom(view, source))
            return;

        var ours = BottomInsetBySpine.TryGetValue(source, out _);
        if (source.IsSet(SafeArea.ScrollInsetProperty) && !ours)
            return;

        vm.SafeAreaEdges &= ~PageEdges.Bottom;
        vm.ScrollInset |= PageEdges.Bottom;
        SafeArea.SetScrollInset(source, SafeArea.GetScrollInset(source) | PageEdges.Bottom);
        BottomInsetBySpine.AddOrUpdate(source, true);

        if (!source.IsSet(SafeArea.BottomSpaceProperty))
            SafeArea.SetBottomSpace(source, Presentation.HeaderBarConstants.PageBottomSpace);
    }

    /// <summary>
    /// Resolves the header again when the page changes <see cref="ViewModelBase.HeaderBarBackground"/>,
    /// <see cref="ViewModelBase.HeaderBarMode"/> or <see cref="ViewModelBase.LargeTitle"/> while it is
    /// shown: the page may now float under the bar, or no longer, which changes the insets its
    /// content keeps clear.
    /// </summary>
    static void ReapplyHeaderBar(View view, ViewModelBase vm, NavigableAttribute meta, ISystemInsetsProvider insetsProvider)
    {
        vm.EffectiveHeaderBarBackground = ResolveBackground(view, vm, meta);
        vm.SystemBarInsets = Presentation.NavigationRegion.SystemBarInsetsFor(vm, insetsProvider, meta is NavigableRegionAttribute or NavigableLightboxAttribute);
        vm.SafeAreaInsets = Presentation.NavigationRegion.SafeAreaInsetsFor(vm, vm.SystemBarInsets);

        if (vm.HeaderBarFloats)
            HeaderBar.Track(view, vm);

        HeaderBar.UpdateScrollInset(view);
    }

    /// <summary>
    /// Resolves <see cref="HeaderBarBackground.Auto"/> and falls back from the scroll edge values
    /// where they cannot be drawn as asked.
    /// </summary>
    static HeaderBarBackground ResolveBackground(View view, ViewModelBase vm, NavigableAttribute meta)
    {
        var background = vm.HeaderBarBackground;

        if (background == HeaderBarBackground.Auto)
        {
            // What a navigation bar shows. Only where the system draws the effect, and only for a page whose scroll
            // view fills it from the top: anything above the list that does not scroll would
            // otherwise sit under the bar for good. The same under Overlay: the background only
            // shows once the content scrolls, whichever mode placed its top.
            background = HasSystemScrollEdge
                && meta.Presentation is not NavigationPresentation.Sheet
                && vm.IsHeaderBarVisible
                && (HeaderBar.GetScrollSource(view) ?? FindFirstScrollable(view)) is { } source
                && FillsFromTop(view, source)
                    ? NavigationBarEdge
                    : HeaderBarBackground.Solid;
        }

        if (background.IsScrollEdge() && HasSystemScrollEdge is false && IsApple)
            background = HeaderBarBackground.Solid;

        if (background.IsScrollEdge() && ReducedTransparency.IsOn)
            background = HeaderBarBackground.Solid;

        // With no bar there is nothing for content to be behind.
        if (!vm.IsHeaderBarVisible)
            background = HeaderBarBackground.Solid;

        return background;
    }

    /// <summary>
    /// A navigation bar's default scroll edge: soft on iOS and Mac Catalyst 26, hard from 27. Pinned
    /// per version rather than left to UIKit's automatic style, whose answer depends on the context.
    /// </summary>
    static HeaderBarBackground NavigationBarEdge =>
        OperatingSystem.IsIOSVersionAtLeast(27) || OperatingSystem.IsMacCatalystVersionAtLeast(27)
            ? HeaderBarBackground.HardEdge
            : HeaderBarBackground.SoftEdge;

    static bool IsApple => OperatingSystem.IsIOS() || OperatingSystem.IsMacCatalyst();

    /// <summary>Whether UIKit draws the scroll edge effect: iOS and Mac Catalyst 26.</summary>
    internal static bool HasSystemScrollEdge =>
        OperatingSystem.IsIOSVersionAtLeast(26) || OperatingSystem.IsMacCatalystVersionAtLeast(26);

    /// <summary>
    /// Whether <paramref name="source"/> covers <paramref name="page"/> from its top edge: every
    /// container between them holds only that branch, or is a grid in which that branch spans all
    /// rows (a list with a floating button over it).
    /// </summary>
    static bool FillsFromTop(Element page, Element source)
    {
        for (var child = source; child.Parent is { } parent && !ReferenceEquals(child, page); child = child.Parent)
        {
            if (ReferenceEquals(parent, page) || parent is ContentView or Border or ScrollView)
                continue;

            if (parent is Grid grid && child is BindableObject cell
                && Grid.GetRow(cell) == 0
                && Grid.GetRowSpan(cell) >= Math.Max(1, grid.RowDefinitions.Count))
                continue;

            if (parent is Layout layout && layout.Count == 1)
                continue;

            return false;
        }

        return true;
    }

    /// <summary>
    /// Whether <paramref name="source"/> reaches <paramref name="page"/>'s bottom edge: every container between them
    /// holds only that branch, or is a grid in which that branch reaches the last row (a list with a floating button
    /// over it). A list with a fixed footer under it does not.
    /// </summary>
    internal static bool FillsToBottom(Element page, Element source)
    {
        for (var child = source; child.Parent is { } parent && !ReferenceEquals(child, page); child = child.Parent)
        {
            if (ReferenceEquals(parent, page) || parent is ContentView or Border or ScrollView)
                continue;

            if (parent is Grid grid && child is BindableObject cell
                && Grid.GetRow(cell) + Grid.GetRowSpan(cell) >= Math.Max(1, grid.RowDefinitions.Count))
                continue;

            if (parent is Layout layout && layout.Count == 1)
                continue;

            return false;
        }

        return true;
    }

    internal static View? FindFirstScrollable(Element root)
    {
        var queue = new Queue<IVisualTreeElement>();
        queue.Enqueue(root);

        while (queue.TryDequeue(out var element))
        {
            foreach (var child in element.GetVisualChildren())
            {
                if (child is ScrollView or CollectionView)
                    return (View)child;

                queue.Enqueue(child);
            }
        }

        return null;
    }
}
