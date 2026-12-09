#if IOS || MACCATALYST
using Foundation;
using UIKit;
#endif

namespace Plugin.Maui.Spine.Extensions;

/// <summary>
/// Lets a view at the top of a scrolling page fill the gap that opens above it when the page is
/// pulled past its top: a photo that is ordinary content of a <see cref="ScrollView"/>, or the
/// header of a <see cref="CollectionView"/>.
/// </summary>
/// <remarks>
/// On iOS and Mac Catalyst a scroll view can be dragged past its top and springs back. Its content
/// moves down with the finger, and the page's background shows above a picture that should reach
/// the top edge. Set <see cref="ModeProperty"/> on the picture and on what is drawn over its top
/// edge (a gradient); text over the picture is left alone and follows the content, or stays where
/// it is on the screen with <see cref="PullStretchMode.Pinned"/>.
/// <para>
/// The view is drawn with a transform, so nothing is measured or laid out while the finger moves,
/// and its <see cref="VisualElement.Scale"/>, <see cref="VisualElement.ScaleY"/>,
/// <see cref="VisualElement.TranslationX"/> and <see cref="VisualElement.TranslationY"/> are taken
/// over. A parent with <see cref="Layout.IsClippedToBounds"/> cuts the picture off at its old top edge. Android and
/// Windows open no gap at the top, and the property does nothing there.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// &lt;ScrollView&gt;
///     &lt;VerticalStackLayout&gt;
///         &lt;Grid HeightRequest="300"&gt;
///             &lt;Image Source="forest.jpg" Aspect="AspectFill" PullStretch.Mode="Uniform" PullStretch.Anchor="Right" /&gt;
///             &lt;Label Text="{Binding Title}" VerticalOptions="End" /&gt;
///         &lt;/Grid&gt;
///         ...
///     &lt;/VerticalStackLayout&gt;
/// &lt;/ScrollView&gt;
/// </code>
/// </example>
public static class PullStretch
{
    /// <summary>Attached property: how the view fills the gap above it while its page is pulled past its top.</summary>
    public static readonly BindableProperty ModeProperty =
        BindableProperty.CreateAttached(
            "Mode",
            typeof(PullStretchMode),
            typeof(PullStretch),
            PullStretchMode.None,
            propertyChanged: OnChanged);

    /// <summary>
    /// Attached property: the side of a <see cref="PullStretchMode.Uniform"/> picture that stays on
    /// the page's edge while it is wider than the page. The middle unless set.
    /// </summary>
    public static readonly BindableProperty AnchorProperty =
        BindableProperty.CreateAttached(
            "Anchor",
            typeof(PullStretchAnchor),
            typeof(PullStretch),
            PullStretchAnchor.Center,
            propertyChanged: OnChanged);

    /// <summary>Gets how <paramref name="view"/> fills the gap above it.</summary>
    public static PullStretchMode GetMode(BindableObject view) => (PullStretchMode)view.GetValue(ModeProperty);

    /// <summary>Sets how <paramref name="view"/> fills the gap above it.</summary>
    public static void SetMode(BindableObject view, PullStretchMode value) => view.SetValue(ModeProperty, value);

    /// <summary>Gets the side of <paramref name="view"/> that stays on the page's edge.</summary>
    public static PullStretchAnchor GetAnchor(BindableObject view) => (PullStretchAnchor)view.GetValue(AnchorProperty);

    /// <summary>Sets the side of <paramref name="view"/> that stays on the page's edge.</summary>
    public static void SetAnchor(BindableObject view, PullStretchAnchor value) => view.SetValue(AnchorProperty, value);

#if IOS || MACCATALYST
    static readonly BindableProperty LinkProperty =
        BindableProperty.CreateAttached("Link", typeof(Link), typeof(PullStretch), null);

    static void OnChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not View view)
            return;

        if (view.GetValue(LinkProperty) is not Link link)
            view.SetValue(LinkProperty, link = new Link(view));

        link.Apply();
    }

    /// <summary>Follows the native scroll view the view sits in, from when it is on screen until it leaves.</summary>
    sealed class Link
    {
        readonly View _view;
        UIScrollView? _scroll;
        IDisposable? _observer;
        readonly List<UIView> _unclipped = [];
        double _pull;

        public Link(View view)
        {
            _view = view;
            view.Loaded += (_, _) => Attach();
            view.Unloaded += (_, _) => Detach();

            if (view.IsLoaded)
                Attach();
        }

        public void Apply()
        {
            var (scale, scaleY, translationX, translationY) = PullStretchTransform.For(
                GetMode(_view), GetAnchor(_view), _view.Width, _view.Height, _pull);

            _view.Scale = scale;
            _view.ScaleY = scaleY;
            _view.TranslationX = translationX;
            _view.TranslationY = translationY;
        }

        void Attach()
        {
            Detach();

            if (_view.Handler?.PlatformView is not UIView native)
                return;

            var asked = new HashSet<UIView>();

            for (var element = _view.Parent; element is not null; element = element.Parent)
            {
                if (element.Handler is not IViewHandler handler)
                    continue;

                if (handler.PlatformView is UIView platformView)
                    asked.Add(platformView);

                if (handler.ContainerView is UIView container)
                    asked.Add(container);
            }

            for (var parent = native.Superview; parent is not null; parent = parent.Superview)
            {
                if (parent is UIScrollView scroll)
                {
                    _scroll = scroll;
                    break;
                }

                // A list puts its header in a wrapper of its own that clips to its bounds, which
                // would cut the picture off at its old top edge. A clip on one of the page's own
                // views is what the page asked for, and stays.
                if (parent.ClipsToBounds && !asked.Contains(parent))
                {
                    parent.ClipsToBounds = false;
                    _unclipped.Add(parent);
                }
            }

            if (_scroll is null)
            {
                Detach();
                return;
            }

            _observer = _scroll.AddObserver("contentOffset", NSKeyValueObservingOptions.New, _ => Read());
            Read();
        }

        void Detach()
        {
            _observer?.Dispose();
            _observer = null;
            _scroll = null;

            foreach (var parent in _unclipped)
                parent.ClipsToBounds = true;

            _unclipped.Clear();
            Pull(0);
        }

        // Measured from the content inset: a scroll view under a header bar rests at minus the
        // bar's height, which is not a pull.
        void Read() => Pull(_scroll is { } scroll ? -(double)(scroll.ContentOffset.Y + scroll.AdjustedContentInset.Top) : 0);

        void Pull(double distance)
        {
            distance = Math.Max(0, distance);

            if (distance == _pull)
                return;

            _pull = distance;
            Apply();
        }
    }
#else
    static void OnChanged(BindableObject bindable, object oldValue, object newValue) { }
#endif
}
