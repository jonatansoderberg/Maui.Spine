using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Extensions;

/// <summary>
/// Lets a list fade out at its edges instead of being cut there: <see cref="LengthProperty"/> on a
/// <see cref="ScrollView"/>, <see cref="CollectionView"/> or <see cref="CarouselView"/>. An edge fades only while there
/// is more to scroll to past it, so a list at rest at its top is whole there.
/// </summary>
/// <remarks>
/// For a list inside a page: a box with rows in it, a strip of chips. A list that runs under the header bar needs
/// none, as the bar has its own edge. The list fades in the direction it scrolls, to what is behind it.
/// A <see cref="Material"/> blur or glass inside the list does not work under a fade on iOS and the Mac: UIKit draws
/// neither inside a masked view. iOS, Mac Catalyst and Android; <see cref="IsSupported"/> says so.
/// </remarks>
/// <example>
/// <code>
/// &lt;ScrollView ScrollFade.Length="34"&gt; ... &lt;/ScrollView&gt;
/// </code>
/// </example>
public static class ScrollFade
{
    static readonly BindableProperty StateProperty =
        BindableProperty.CreateAttached("State", typeof(ScrollFadeState), typeof(ScrollFade), null);

    /// <summary>
    /// Attached property: how far in from its edges the list fades, in points. 0 (the default) turns it off. Never more
    /// than a third of the list.
    /// </summary>
    public static readonly BindableProperty LengthProperty =
        BindableProperty.CreateAttached("Length", typeof(double), typeof(ScrollFade), 0d, propertyChanged: OnLengthChanged);

    /// <summary>Whether lists fade on this platform: iOS, Mac Catalyst and Android.</summary>
    public static bool IsSupported =>
#if ANDROID || IOS || MACCATALYST
        true;
#else
        false;
#endif

    /// <summary>Gets how far in from its edges <paramref name="view"/> fades.</summary>
    public static double GetLength(BindableObject view) => Math.Max(0, (double)view.GetValue(LengthProperty));

    /// <summary>Sets how far in from its edges <paramref name="view"/> fades.</summary>
    public static void SetLength(BindableObject view, double value) => view.SetValue(LengthProperty, value);

    /// <summary>Whether <paramref name="view"/> scrolls sideways.</summary>
    internal static bool IsHorizontal(View view) => view switch
    {
        ScrollView scroll => scroll.Orientation == ScrollOrientation.Horizontal,
        StructuredItemsView { ItemsLayout: ItemsLayout layout } => layout.Orientation == ItemsLayoutOrientation.Horizontal,
        CarouselView carousel => carousel.ItemsLayout.Orientation == ItemsLayoutOrientation.Horizontal,
        _ => false,
    };

    /// <summary>
    /// How much an edge is faded, from 0 to 1, with <paramref name="past"/> points of the list beyond it: it grows with
    /// what has gone past, so it is never seen to be switched on.
    /// </summary>
    internal static double Strength(double past, double length) => length <= 0 ? 0 : Math.Clamp(past / length, 0, 1);

    static void OnLengthChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        if (bindable is not View view)
            return;

        if (!IsSupported)
        {
            Unsupported.Say("ScrollFade.Length", "lists fade at their edges on iOS, Mac Catalyst and Android. ScrollFade.IsSupported tells.");
            return;
        }

        if (view.GetValue(StateProperty) is ScrollFadeState state)
            state.Refresh();
        else if (GetLength(view) > 0)
            view.SetValue(StateProperty, new ScrollFadeState(view));
    }
}

/// <summary>The per-view side of <see cref="ScrollFade"/>: follows the view's handler and owns what is hung on the platform's list.</summary>
internal sealed partial class ScrollFadeState
{
    readonly View _view;

    public ScrollFadeState(View view)
    {
        _view = view;
        view.HandlerChanging += (_, _) => Disconnect();
        view.HandlerChanged += (_, _) => Refresh();
        view.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(ScrollView.Orientation) or nameof(StructuredItemsView.ItemsLayout))
                Refresh();
        };
        Refresh();
    }

    double Length => ScrollFade.GetLength(_view);

    public void Refresh()
    {
        if (_view.Handler is not null)
            Connect();
    }

    /// <summary>Hangs the fade on the platform's list, or takes it off when the length is 0.</summary>
    partial void Connect();

    partial void Disconnect();
}
