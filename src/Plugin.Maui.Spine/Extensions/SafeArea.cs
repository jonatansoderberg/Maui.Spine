using System.ComponentModel;
using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Extensions;

/// <summary>
/// Attached properties that let a scrolling view take over the system-bar edges its page left
/// unpadded, so content keeps drawing behind the bar while the last row can still scroll clear of it.
/// </summary>
/// <example>
/// <code>
/// [NavigableRegion(SafeAreaEdges = PageEdges.Top | PageEdges.Left | PageEdges.Right)]
/// </code>
/// <code>
/// &lt;CollectionView spine:SafeArea.ScrollInset="Bottom" ... /&gt;
/// </code>
/// </example>
public static class SafeArea
{
    internal const string MapperKey = "SpineScrollInset";

    /// <summary>
    /// The edges on which a <see cref="ScrollView"/> or <see cref="CollectionView"/> adds the page's
    /// <see cref="ViewModelBase.SafeAreaInsets"/> as a native content inset. An edge only produces an
    /// inset when the page excluded it from its <c>SafeAreaEdges</c>; inside the tab host the bottom
    /// value includes the floating tab bar.
    /// </summary>
    public static readonly BindableProperty ScrollInsetProperty = BindableProperty.CreateAttached(
        "ScrollInset", typeof(PageEdges), typeof(SafeArea), PageEdges.None, propertyChanged: OnScrollInsetChanged);

    /// <summary>Gets the edges on which <paramref name="view"/> adds the page's safe-area inset to its scrollable range.</summary>
    public static PageEdges GetScrollInset(BindableObject view) => (PageEdges)view.GetValue(ScrollInsetProperty);

    /// <summary>Sets the edges on which <paramref name="view"/> adds the page's safe-area inset to its scrollable range.</summary>
    public static void SetScrollInset(BindableObject view, PageEdges value) => view.SetValue(ScrollInsetProperty, value);

    /// <summary>
    /// Lays a <see cref="CollectionView"/>'s rows out inside <see cref="Presentation.HeaderBarConstants.PageMargin"/>
    /// on the left and right while the list itself reaches the page's sides, so its items line up
    /// with the header bar's buttons and the rest of the page, and the header bar's scroll edge,
    /// which is as wide as the list, still covers the bar. Its header and footer are inside the
    /// margin too. A grid keeps the margin at its outer edges only; the gap between its columns is
    /// <see cref="GridItemsLayout.HorizontalItemSpacing"/>.
    /// </summary>
    public static readonly BindableProperty PageMarginProperty = BindableProperty.CreateAttached(
        "PageMargin", typeof(bool), typeof(SafeArea), false,
        propertyChanged: static (bindable, _, _) =>
        {
            if (bindable is not View view)
                return;
#if IOS || MACCATALYST
            RowMargins.Update(view);
#endif
            view.Handler?.UpdateValue(MapperKey);
        });

    /// <summary>Gets whether <paramref name="view"/> lays its rows out inside the page margin.</summary>
    public static bool GetPageMargin(BindableObject view) => (bool)view.GetValue(PageMarginProperty);

    /// <summary>Sets whether <paramref name="view"/> lays its rows out inside the page margin.</summary>
    public static void SetPageMargin(BindableObject view, bool value) => view.SetValue(PageMarginProperty, value);

    /// <summary>
    /// The space a <see cref="ScrollView"/> or <see cref="CollectionView"/> keeps after its last row, on top of the
    /// bottom bar's inset: part of what scrolls, not of what is drawn, so the content still runs to the bottom edge.
    /// On a page that scrolls under the bottom bar Spine sets it to
    /// <see cref="Presentation.HeaderBarConstants.PageBottomSpace"/> on the page's scroll view, unless the view has a
    /// value of its own: <c>SafeArea.BottomSpace="0"</c> for a page that ends flush with the bar, or another number.
    /// </summary>
    public static readonly BindableProperty BottomSpaceProperty = BindableProperty.CreateAttached(
        "BottomSpace", typeof(double), typeof(SafeArea), 0d,
        propertyChanged: static (bindable, _, _) => (bindable as View)?.Handler?.UpdateValue(MapperKey));

    /// <summary>Gets the space <paramref name="view"/> keeps after its last row.</summary>
    public static double GetBottomSpace(BindableObject view) => Math.Max(0, (double)view.GetValue(BottomSpaceProperty));

    /// <summary>Sets the space <paramref name="view"/> keeps after its last row.</summary>
    public static void SetBottomSpace(BindableObject view, double value) => view.SetValue(BottomSpaceProperty, value);

    /// <summary>The page margin a list asked for with <see cref="PageMarginProperty"/>, on its left and right; zero otherwise.</summary>
    internal static Thickness PageMarginOf(View view) =>
        view is ItemsView && GetPageMargin(view)
            ? new Thickness(Presentation.HeaderBarConstants.PageMargin, 0)
            : Thickness.Zero;

    /// <summary>The inset resolved for the view right now, read by the platform mappers.</summary>
    internal static readonly BindableProperty ResolvedInsetProperty = BindableProperty.CreateAttached(
        "ResolvedInset", typeof(Thickness), typeof(SafeArea), Thickness.Zero,
        propertyChanged: static (bindable, _, _) => (bindable as View)?.Handler?.UpdateValue(MapperKey));

    internal static Thickness GetResolvedInset(BindableObject view) => (Thickness)view.GetValue(ResolvedInsetProperty);

    /// <summary>
    /// Something above the view keeps clear of the top bar in its place (a <c>StateView</c>'s refresh error
    /// line), so the view's own top inset is left out while this is set.
    /// </summary>
    internal static readonly BindableProperty TopTakenProperty = BindableProperty.CreateAttached(
        "TopTaken", typeof(bool), typeof(SafeArea), false,
        propertyChanged: static (bindable, _, _) => ((Tracker?)bindable.GetValue(TrackerProperty))?.Apply());

    /// <summary>The page's top inset when the view asked for it, whether or not <see cref="TopTakenProperty"/> leaves it out.</summary>
    internal static readonly BindableProperty PageTopInsetProperty = BindableProperty.CreateAttached(
        "PageTopInset", typeof(double), typeof(SafeArea), 0d);

    static readonly BindableProperty TrackerProperty = BindableProperty.CreateAttached(
        "Tracker", typeof(Tracker), typeof(SafeArea), null);

    static void OnScrollInsetChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not View view)
            return;

        var tracker = (Tracker?)view.GetValue(TrackerProperty);

        if ((PageEdges)newValue == PageEdges.None)
        {
            tracker?.Dispose();
            view.SetValue(TrackerProperty, null);
            view.SetValue(PageTopInsetProperty, 0d);
            view.SetValue(ResolvedInsetProperty, Thickness.Zero);
            return;
        }

        if (tracker is null)
            view.SetValue(TrackerProperty, new Tracker(view));
        else
            tracker.Apply();
    }

    /// <summary>
    /// Finds the view model of the Spine page that hosts <paramref name="element"/>, or
    /// <see langword="null"/> when the element is not inside a Spine page.
    /// </summary>
    static ViewModelBase? FindPageViewModel(Element element)
    {
        for (var parent = element.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is INavigable && parent.BindingContext is ViewModelBase vm)
                return vm;
        }

        return null;
    }

    /// <summary>
    /// Follows one view from load to unload: finds its page's view model, mirrors
    /// <see cref="ViewModelBase.SafeAreaInsets"/> into <see cref="ResolvedInsetProperty"/> masked by
    /// the requested edges, and lets go of the view model when the view leaves the tree.
    /// </summary>
    sealed class Tracker : IDisposable
    {
        readonly View _view;
        ViewModelBase? _viewModel;

        public Tracker(View view)
        {
            _view = view;
            view.Loaded += OnLoaded;
            view.Unloaded += OnUnloaded;
            view.HandlerChanged += OnHandlerChanged;

            if (view.IsLoaded || view.Handler is not null)
                Attach();
        }

        void OnLoaded(object? sender, EventArgs e) => Attach();

        // Loaded comes in a later turn of the main thread, after the page is on screen. When that turn is slow to
        // come (a busy main thread right after the click that navigated), the page was shown without its inset,
        // its first rows under the header bar, and dropped into place afterwards. The platform view is made before
        // the page is first drawn, and the page's view model is there by then, so the inset goes on with it.
        void OnHandlerChanged(object? sender, EventArgs e)
        {
            if (_view.Handler is not null)
                Attach();
        }

        void OnUnloaded(object? sender, EventArgs e) => Detach();

        void Attach()
        {
            var viewModel = FindPageViewModel(_view);

            if (!ReferenceEquals(viewModel, _viewModel))
            {
                Detach();
                _viewModel = viewModel;

                if (viewModel is not null)
                    viewModel.PropertyChanged += OnViewModelPropertyChanged;
            }

            Apply();
        }

        void Detach()
        {
            if (_viewModel is not null)
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;

            _viewModel = null;
        }

        void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ViewModelBase.SafeAreaInsets))
                Apply();
        }

        public void Apply()
        {
            var edges = GetScrollInset(_view);
            var insets = _viewModel?.SafeAreaInsets ?? Thickness.Zero;
            var top = (edges & PageEdges.Top) != 0 ? insets.Top : 0;

            _view.SetValue(PageTopInsetProperty, top);
            _view.SetValue(ResolvedInsetProperty, new Thickness(
                (edges & PageEdges.Left) != 0 ? insets.Left : 0,
                (bool)_view.GetValue(TopTakenProperty) ? 0 : top,
                (edges & PageEdges.Right) != 0 ? insets.Right : 0,
                (edges & PageEdges.Bottom) != 0 ? insets.Bottom : 0));
        }

        public void Dispose()
        {
            _view.Loaded -= OnLoaded;
            _view.Unloaded -= OnUnloaded;
            _view.HandlerChanged -= OnHandlerChanged;
            Detach();
        }
    }
}
