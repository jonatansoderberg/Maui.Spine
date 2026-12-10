using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Presentation;

namespace Plugin.Maui.Spine.Extensions;

/// <summary>
/// Attached properties, set on the page, for a header that follows the page's scroll: a large title
/// (<see cref="NavigableAttribute.LargeTitle"/>), or content scrolling under the bar with a
/// <see cref="HeaderBarBackground.Transparent"/> or <see cref="HeaderBarBackground.SoftEdge"/> background. Which view it follows, and how far that view scrolls
/// before a large title has collapsed.
/// </summary>
/// <example>
/// <code>
/// [NavigableTab(Title = "Inbox", LargeTitle = true)]
/// </code>
/// <code>
/// &lt;CollectionView ItemsSource="{Binding Messages}"&gt;
///     &lt;CollectionView.Header&gt;
///         &lt;HeaderBarLargeTitle /&gt;
///     &lt;/CollectionView.Header&gt;
/// </code>
/// </example>
public static class HeaderBar
{
    /// <summary>
    /// The <see cref="ScrollView"/> or <see cref="CollectionView"/> whose offset drives the header. Unset, Spine follows the page's first one. Under a
    /// <see cref="HeaderBarMode.Normal"/> header, Spine adds <c>Top</c> to its <c>SafeArea.ScrollInset</c>
    /// so its content starts below the header bar at rest.
    /// </summary>
    public static readonly BindableProperty ScrollSourceProperty = BindableProperty.CreateAttached(
        "ScrollSource", typeof(View), typeof(HeaderBar), null,
        propertyChanged: static (bindable, _, _) => GetTracker(bindable)?.FindSource());

    /// <summary>Gets the view whose scroll offset collapses the header of <paramref name="page"/>.</summary>
    public static View? GetScrollSource(BindableObject page) => (View?)page.GetValue(ScrollSourceProperty);

    /// <summary>Sets the view whose scroll offset collapses the header of <paramref name="page"/>.</summary>
    public static void SetScrollSource(BindableObject page, View? value) => page.SetValue(ScrollSourceProperty, value);

    /// <summary>
    /// The scroll offset at which the header has collapsed: the bar's title is fully in. Unset, it
    /// is measured from the page's <see cref="HeaderBarLargeTitle"/> (where its text has gone under
    /// the bar), or is <see cref="HeaderBarConstants.LargeTitleCollapseDistance"/> without one. A
    /// page whose large text is its own, in a hero for instance, sets where that text has gone.
    /// </summary>
    public static readonly BindableProperty CollapseDistanceProperty = BindableProperty.CreateAttached(
        "CollapseDistance", typeof(double), typeof(HeaderBar), HeaderBarConstants.LargeTitleCollapseDistance,
        propertyChanged: static (bindable, _, _) => GetTracker(bindable)?.Update());

    /// <summary>Gets the scroll offset at which the header of <paramref name="page"/> has collapsed.</summary>
    public static double GetCollapseDistance(BindableObject page) => (double)page.GetValue(CollapseDistanceProperty);

    /// <summary>Sets the scroll offset at which the header of <paramref name="page"/> has collapsed.</summary>
    public static void SetCollapseDistance(BindableObject page, double value) => page.SetValue(CollapseDistanceProperty, value);

    /// <summary>
    /// The scroll offset at which the bar's background starts to fade in, over
    /// <see cref="HeaderBarConstants.ScrollEdgeFadeLength"/> points. Unset it is 0: the background
    /// comes in as soon as content passes under the bar. An <see cref="HeaderBarMode.Overlay"/> page
    /// whose top is a photo has nothing under the bar to hide until the photo has mostly gone, and
    /// sets where that is: usually just before its <see cref="CollapseDistanceProperty"/>, so the
    /// background and the bar's title come in together.
    /// </summary>
    public static readonly BindableProperty ScrollEdgeStartProperty = BindableProperty.CreateAttached(
        "ScrollEdgeStart", typeof(double), typeof(HeaderBar), 0.0,
        propertyChanged: static (bindable, _, _) => GetTracker(bindable)?.Update());

    /// <summary>Gets the scroll offset at which the background of the header bar of <paramref name="page"/> starts to fade in.</summary>
    public static double GetScrollEdgeStart(BindableObject page) => (double)page.GetValue(ScrollEdgeStartProperty);

    /// <summary>Sets the scroll offset at which the background of the header bar of <paramref name="page"/> starts to fade in.</summary>
    public static void SetScrollEdgeStart(BindableObject page, double value) => page.SetValue(ScrollEdgeStartProperty, value);

    /// <summary>The page's <see cref="HeaderBarLargeTitle"/>, registered by the title itself.</summary>
    internal static readonly BindableProperty LargeTitleViewProperty = BindableProperty.CreateAttached(
        "LargeTitleView", typeof(HeaderBarLargeTitle), typeof(HeaderBar), null,
        propertyChanged: static (bindable, _, _) => GetTracker(bindable)?.Update());

    /// <summary>
    /// The collapse distance in effect for <paramref name="page"/>: the page's own value; else
    /// where its <see cref="HeaderBarLargeTitle"/> text has gone under the bar, measured from the
    /// title's place in the scroll content; else <see cref="HeaderBarConstants.LargeTitleCollapseDistance"/>.
    /// </summary>
    internal static double EffectiveCollapseDistance(BindableObject page, View? source)
    {
        if (page.IsSet(CollapseDistanceProperty))
            return GetCollapseDistance(page);

        if (page.GetValue(LargeTitleViewProperty) is HeaderBarLargeTitle { Height: > 0 } title)
        {
            // The title's top within the scroll content: the positions of it and its containers,
            // up to the scroll view (or the list whose header it is).
            var top = 0.0;
            for (Element? element = title; element is VisualElement visual && !ReferenceEquals(element, source); element = element.Parent)
            {
                if (element is ScrollView or ItemsView)
                    break;
                top += visual.Y;
            }

            return top + (title.Height + title.FontSize) / 2;
        }

        return HeaderBarConstants.LargeTitleCollapseDistance;
    }

    /// <summary>
    /// The image that lies behind the page's header bar: a photo or a hero at the top of an
    /// <see cref="HeaderBarMode.Overlay"/> page. Spine tints each of the bar's buttons for the part of
    /// the image behind it, white over a dark part and black over a light one, and follows the image
    /// as the page scrolls. A button that is no longer over the image follows the theme again.
    /// </summary>
    public static readonly BindableProperty BackdropProperty = BindableProperty.CreateAttached(
        "Backdrop", typeof(Image), typeof(HeaderBar), null,
        propertyChanged: static (page, _, image) =>
        {
            if (page is View { BindingContext: ViewModelBase viewModel } && GetTracker(page) is not null)
                viewModel.HeaderBarBackdrop = (Image?)image;
        });

    /// <summary>Gets the image behind the page's header bar.</summary>
    public static Image? GetBackdrop(BindableObject page) => (Image?)page.GetValue(BackdropProperty);

    /// <summary>Sets the image behind the page's header bar.</summary>
    public static void SetBackdrop(BindableObject page, Image? value) => page.SetValue(BackdropProperty, value);

    static readonly BindableProperty TrackerProperty = BindableProperty.CreateAttached(
        "Tracker", typeof(CollapseTracker), typeof(HeaderBar), null);

    static CollapseTracker? GetTracker(BindableObject page) => (CollapseTracker?)page.GetValue(TrackerProperty);

    /// <summary>Starts following the page's scroll source; called by Spine for a page whose header follows it.</summary>
    internal static void Track(View page, ViewModelBase viewModel)
    {
        if (GetTracker(page) is not null)
            return;

        var tracker = new CollapseTracker(page, viewModel);
        page.SetValue(TrackerProperty, tracker);
        viewModel.HeaderBarBackdrop = GetBackdrop(page);
        tracker.FindSource();
    }

    /// <summary>Adds or removes the top inset Spine gives the page's scroll source, after its header changed.</summary>
    internal static void UpdateScrollInset(View page) => GetTracker(page)?.ApplyInset();

    /// <summary>
    /// The title progress for <paramref name="offset"/>: 0 until the large title's last
    /// <see cref="HeaderBarConstants.LargeTitleFadeLength"/> points reach the bar, 1 once they are
    /// under it. With Reduce Motion it switches at the middle of that stretch.
    /// </summary>
    internal static double TitleProgress(double offset, double distance, bool reduced)
    {
        var fade = Math.Min(HeaderBarConstants.LargeTitleFadeLength, Math.Max(distance, 0));
        return Progress(offset - (distance - fade), fade, reduced);
    }

    /// <summary>The bar background's progress: in over <see cref="HeaderBarConstants.ScrollEdgeFadeLength"/> points of scroll from <paramref name="start"/>.</summary>
    internal static double ScrollEdgeProgress(double offset, double start, bool reduced) =>
        Progress(offset - Math.Max(start, 0), HeaderBarConstants.ScrollEdgeFadeLength, reduced);

    static double Progress(double travelled, double length, bool reduced)
    {
        if (length <= 0)
            return travelled >= 0 ? 1 : 0;

        if (reduced)
            return travelled >= length / 2 ? 1 : 0;

        // Hundredths: finer than the eye can tell, and the page is not told on every sub-point of scroll.
        return Math.Round(Math.Clamp(travelled / length, 0, 1), 2);
    }

    /// <summary>
    /// Follows one collapsing page: finds its scroll source (waiting for it when the page builds
    /// it later, as a state view does), and turns every scroll event into the view model's two
    /// progress values.
    /// </summary>
    sealed class CollapseTracker(View page, ViewModelBase viewModel)
    {
        View? _source;
        IHeaderBarHero? _hero;
        bool _waiting;
        bool _addedTop;

        public void FindSource()
        {
            var source = GetScrollSource(page) ?? Services.NavigableMeta.FindFirstScrollable(page);

            if (ReferenceEquals(source, _source))
                return;

            Detach();

            if (source is null)
            {
                if (!_waiting)
                {
                    page.DescendantAdded += OnDescendantAdded;
                    _waiting = true;
                }

                return;
            }

            if (_waiting)
            {
                page.DescendantAdded -= OnDescendantAdded;
                _waiting = false;
            }

            _source = source;
            viewModel.HeaderBarScrollSource = source;
            ApplyInset();

            if (source is IHeaderBarHero hero)
            {
                _hero = hero;
                hero.CollapseChanged += OnHeroChanged;
                viewModel.PropertyChanged += OnHeroPageChanged;
                ApplyHero();
            }

            switch (source)
            {
                case ScrollView scrollView:
                    scrollView.Scrolled += OnScrolled;
                    break;
                case ItemsView itemsView:
                    itemsView.Scrolled += OnItemsScrolled;
                    break;
            }

            source.HandlerChanged += OnSourceHandlerChanged;
            WatchNative();
            Update();
        }

        void OnSourceHandlerChanged(object? sender, EventArgs e)
        {
            WatchNative();
            Update();
        }

        /// <summary>
        /// A normal page that scrolls under the bar starts below it, so its scroll source takes the
        /// bar as a top inset. An overlay page starts under the bar and keeps clear what it wants
        /// itself; only the inset Spine added is taken away again.
        /// </summary>
        public void ApplyInset()
        {
            if (_source is not { } source)
                return;

            var wanted = viewModel.HeaderBarFloats && viewModel.HeaderBarMode == HeaderBarMode.Normal;
            var edges = SafeArea.GetScrollInset(source);

            if (wanted && (edges & PageEdges.Top) == 0)
            {
                _addedTop = true;
                SafeArea.SetScrollInset(source, edges | PageEdges.Top);
            }
            else if (!wanted && _addedTop)
            {
                _addedTop = false;
                SafeArea.SetScrollInset(source, edges & ~PageEdges.Top);
            }
        }

        // A hero under the bar: Spine's bar follows its collapse, and the hero the bar's height.
        IHeaderBarHero? HeroUnderBar =>
            viewModel is { HeaderBarMode: HeaderBarMode.Overlay, IsHeaderBarVisible: true } ? _hero : null;

        void ApplyHero()
        {
            if (_hero is not { } hero)
                return;

            var under = HeroUnderBar is not null;
            viewModel.HeaderBarTitleCollapses = under;
            hero.HeaderBarHeight = under ? viewModel.SafeAreaInsets.Top : null;

            if (!under)
            {
                hero.HeaderBarBackgroundProgress = 0;
                viewModel.HeaderBarBackdrop = GetBackdrop(page);
                viewModel.HeaderBarBackdropColor = null;
            }
        }

        void OnHeroChanged(object? sender, EventArgs e) => Update();

        void OnHeroPageChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(ViewModelBase.SafeAreaInsets) or nameof(ViewModelBase.HeaderBarMode)
                or nameof(ViewModelBase.IsHeaderBarVisible) or nameof(ViewModelBase.EffectiveHeaderBarBackground))
            {
                ApplyHero();
                Update();
            }
        }

        void Detach()
        {
            if (_addedTop && _source is not null)
                SafeArea.SetScrollInset(_source, SafeArea.GetScrollInset(_source) & ~PageEdges.Top);

            _addedTop = false;

            if (_hero is { } hero)
            {
                hero.CollapseChanged -= OnHeroChanged;
                viewModel.PropertyChanged -= OnHeroPageChanged;
                hero.HeaderBarHeight = null;
                hero.HeaderBarBackgroundProgress = 0;
                viewModel.HeaderBarTitleCollapses = false;
                viewModel.HeaderBarBackdrop = GetBackdrop(page);
                viewModel.HeaderBarBackdropColor = null;
                _hero = null;
            }

            switch (_source)
            {
                case ScrollView scrollView:
                    scrollView.Scrolled -= OnScrolled;
                    break;
                case ItemsView itemsView:
                    itemsView.Scrolled -= OnItemsScrolled;
                    break;
            }

            if (_source is not null)
                _source.HandlerChanged -= OnSourceHandlerChanged;

            _source = null;
            WatchNative();
            viewModel.HeaderBarScrollSource = null;
        }

        void OnDescendantAdded(object? sender, ElementEventArgs e)
        {
            if (e.Element is ScrollView or CollectionView)
                FindSource();
        }

        double _offset;

        void OnScrolled(object? sender, ScrolledEventArgs e) => Update(e.ScrollY);

        void OnItemsScrolled(object? sender, ItemsViewScrolledEventArgs e) => Update(e.VerticalOffset);

        public void Update() => Update(_source is ScrollView scrollView ? scrollView.ScrollY : _offset);

        void Update(double reported)
        {
            _offset = NativeOffset() ?? reported;

            var reduced = ReducedMotion.IsOn;
            var hero = HeroUnderBar;

            // A hero's header comes back as soon as the list scrolls up, wherever the list is, so the
            // bar follows how far the hero has closed rather than the offset.
            var travelled = hero?.CollapseOffset ?? _offset;
            var distance = hero is not null && !page.IsSet(CollapseDistanceProperty)
                ? hero.CollapseDistance
                : EffectiveCollapseDistance(page, _source);
            var waits = hero is not null
                || viewModel is { HeaderBarMode: HeaderBarMode.Overlay, LargeTitle: true } && GetBackdrop(page) is not null;
            var start = HeaderBarCollapse.ScrollEdgeStart(
                page.IsSet(ScrollEdgeStartProperty), GetScrollEdgeStart(page), distance, HeaderBarConstants.ScrollEdgeFadeLength, waits);

            viewModel.HeaderBarCollapseProgress = TitleProgress(travelled, distance, reduced);
            viewModel.ScrollEdgeProgress = ScrollEdgeProgress(travelled, start, reduced);

            if (hero is not null)
            {
                // The hero's header gives way to a background the bar draws; a transparent bar keeps it.
                var background = viewModel.EffectiveHeaderBarBackground == HeaderBarBackground.Transparent ? 0 : viewModel.ScrollEdgeProgress;
                hero.HeaderBarBackgroundProgress = background;

                // The bar's buttons are tinted for the hero's photo, or its plain surface, while it shows behind them.
                var behind = background < 0.5;
                if (GetBackdrop(page) is null)
                    viewModel.HeaderBarBackdrop = behind ? hero.Backdrop : null;
                viewModel.HeaderBarBackdropColor = behind && viewModel.HeaderBarBackdrop is null ? hero.BackdropColor : null;
            }

            viewModel.RaiseHeaderBarBackdropMoved();
        }

#if IOS || MACCATALYST
        UIKit.UIScrollView? _native;
        IDisposable? _offsetObserver;

        // MAUI's CollectionView on iOS raises Scrolled only while one of its items is on screen, so
        // a list whose header fills the screen went quiet on its way back to the top and left the
        // header collapsed. The native offset is watched directly instead.
        void WatchNative()
        {
            _offsetObserver?.Dispose();
            _offsetObserver = null;

            _native = _source?.Handler?.PlatformView is UIKit.UIView platformView
                ? platformView as UIKit.UIScrollView ?? SpineExtensions.FindScrollView(platformView)
                : null;

            _offsetObserver = _native?.AddObserver("contentOffset", Foundation.NSKeyValueObservingOptions.New, _ => Update());
        }

        // MAUI reports the raw content offset, which starts at minus the content inset once the
        // scroll view has one; measured from the inset instead, the top is 0 on every platform.
        double? NativeOffset()
        {
            // The list may build its native scroll view after its handler is set.
            if (_native is null && _source?.Handler is not null)
                WatchNative();

            return _native is { } scrollView
                ? (double)(scrollView.ContentOffset.Y + scrollView.AdjustedContentInset.Top)
                : null;
        }
#else
        static void WatchNative() { }

        static double? NativeOffset() => null;
#endif
    }
}
