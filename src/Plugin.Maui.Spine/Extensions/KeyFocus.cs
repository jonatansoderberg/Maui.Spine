using System.Runtime.CompilerServices;
using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Extensions;

/// <summary>
/// Focus for a remote's D-pad and for a keyboard. <see cref="IsFocusableProperty"/> makes any view a stop the
/// arrow keys and Tab land on and draws a ring on it while it has the focus; OK, Enter and Space then run its
/// <see cref="Tap.CommandProperty"/>. Touch never gives the focus, so a phone shows no ring until a keyboard is used.
/// </summary>
/// <remarks>
/// <para>
/// The view's own <see cref="VisualElement.IsFocused"/>, <see cref="VisualElement.Focused"/> and
/// <see cref="VisualElement.Unfocused"/> follow the focus, and <see cref="VisualElement.Focus"/> moves it, so a
/// look of the app's own (a glow, another frame) hangs on those; <see cref="ShowRingProperty"/> turns the ring off.
/// </para>
/// <para>
/// A page that appears puts the focus where it was on that page, else on the view marked
/// <see cref="IsInitialProperty"/>, else on its first focusable view. A container marked
/// <see cref="IsSectionProperty"/> is scrolled into view as a whole when the focus lands inside it. A page takes
/// keys before the focus moves in <see cref="SpinePage{TViewModel}.OnKey"/>.
/// </para>
/// <para>
/// Android only, on a television and with a keyboard; <see cref="IsSupported"/> says so. Elsewhere the
/// properties do nothing. <see cref="SpinePage{TViewModel}.OnKey"/> is called on iOS and Mac Catalyst too
/// (<see cref="KeyPress.IsSupported"/>). Nothing to register.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// &lt;Border KeyFocus.IsFocusable="True" KeyFocus.Scale="1.08" Tap.Command="{Binding OpenCommand}"&gt;
///     ...
/// &lt;/Border&gt;
/// </code>
/// </example>
public static partial class KeyFocus
{
    /// <summary>Attached property: whether a remote or a keyboard can put the focus on the view.</summary>
    public static readonly BindableProperty IsFocusableProperty =
        BindableProperty.CreateAttached("IsFocusable", typeof(bool), typeof(KeyFocus), false, propertyChanged: OnIsFocusableChanged);

    /// <summary>Attached property: whether the view draws the ring while it has the focus. Default <see langword="true"/>.</summary>
    public static readonly BindableProperty ShowRingProperty =
        BindableProperty.CreateAttached("ShowRing", typeof(bool), typeof(KeyFocus), true, propertyChanged: Refresh);

    /// <summary>
    /// Attached property: the ring's colour. <see langword="null"/> = the app's accent, or white in dark mode
    /// and black in light mode when the app has none.
    /// </summary>
    public static readonly BindableProperty RingColorProperty =
        BindableProperty.CreateAttached("RingColor", typeof(Color), typeof(KeyFocus), null, propertyChanged: Refresh);

    /// <summary>Attached property: the ring's thickness. Default 3.</summary>
    public static readonly BindableProperty RingThicknessProperty =
        BindableProperty.CreateAttached("RingThickness", typeof(double), typeof(KeyFocus), 3.0, propertyChanged: Refresh);

    /// <summary>
    /// Attached property: the scale the view takes while it has the focus. Default 1, no change. The view grows
    /// from its middle and over its neighbours, so its parent leaves room for it. Under Reduce Motion the size
    /// changes without an animation.
    /// </summary>
    public static readonly BindableProperty ScaleProperty =
        BindableProperty.CreateAttached("Scale", typeof(double), typeof(KeyFocus), 1.0);

    /// <summary>Attached property: the view that gets the focus the first time its page appears.</summary>
    public static readonly BindableProperty IsInitialProperty =
        BindableProperty.CreateAttached("IsInitial", typeof(bool), typeof(KeyFocus), false);

    /// <summary>
    /// Attached property: marks a container as a section. When the focus lands on a view inside it, the
    /// vertical <see cref="ScrollView"/> around it scrolls just far enough to show the whole section, its
    /// heading included, and not only the focused view.
    /// </summary>
    public static readonly BindableProperty IsSectionProperty =
        BindableProperty.CreateAttached("IsSection", typeof(bool), typeof(KeyFocus), false);

    static readonly BindableProperty StateProperty =
        BindableProperty.CreateAttached("State", typeof(KeyFocusState), typeof(KeyFocus), null);

    /// <summary>The view the focus was on last, per page.</summary>
    static readonly ConditionalWeakTable<Element, WeakReference<View>> LastFocused = [];

    /// <summary>The pages that are showing, in the order they appeared: the last one has the keys.</summary>
    static readonly List<WeakReference<Element>> ShownPages = [];

    /// <summary>The time the platform's own scroll to a focused view takes; the section scroll comes after it.</summary>
    static readonly TimeSpan SectionScrollDelay = TimeSpan.FromMilliseconds(320);

    /// <summary>The time a page's views need to be attached before one of them can take the focus.</summary>
    static readonly TimeSpan RestoreDelay = TimeSpan.FromMilliseconds(150);

    /// <summary>Whether this platform moves a focus with a remote or a keyboard through <see cref="KeyFocus"/>: Android.</summary>
    public static bool IsSupported =>
#if ANDROID
        true;
#else
        false;
#endif

    /// <summary>Gets whether a remote or a keyboard can put the focus on <paramref name="view"/>.</summary>
    public static bool GetIsFocusable(BindableObject view) => (bool)view.GetValue(IsFocusableProperty);

    /// <summary>Sets whether a remote or a keyboard can put the focus on <paramref name="view"/>.</summary>
    public static void SetIsFocusable(BindableObject view, bool value) => view.SetValue(IsFocusableProperty, value);

    /// <summary>Gets whether <paramref name="view"/> draws the ring while it has the focus.</summary>
    public static bool GetShowRing(BindableObject view) => (bool)view.GetValue(ShowRingProperty);

    /// <summary>Sets whether <paramref name="view"/> draws the ring while it has the focus.</summary>
    public static void SetShowRing(BindableObject view, bool value) => view.SetValue(ShowRingProperty, value);

    /// <summary>Gets the ring colour of <paramref name="view"/>.</summary>
    public static Color? GetRingColor(BindableObject view) => (Color?)view.GetValue(RingColorProperty);

    /// <summary>Sets the ring colour of <paramref name="view"/>.</summary>
    public static void SetRingColor(BindableObject view, Color? value) => view.SetValue(RingColorProperty, value);

    /// <summary>Gets the ring thickness of <paramref name="view"/>.</summary>
    public static double GetRingThickness(BindableObject view) => (double)view.GetValue(RingThicknessProperty);

    /// <summary>Sets the ring thickness of <paramref name="view"/>.</summary>
    public static void SetRingThickness(BindableObject view, double value) => view.SetValue(RingThicknessProperty, value);

    /// <summary>Gets the scale <paramref name="view"/> takes while it has the focus.</summary>
    public static double GetScale(BindableObject view) => (double)view.GetValue(ScaleProperty);

    /// <summary>Sets the scale <paramref name="view"/> takes while it has the focus.</summary>
    public static void SetScale(BindableObject view, double value) => view.SetValue(ScaleProperty, value);

    /// <summary>Gets whether <paramref name="view"/> gets the focus the first time its page appears.</summary>
    public static bool GetIsInitial(BindableObject view) => (bool)view.GetValue(IsInitialProperty);

    /// <summary>Sets whether <paramref name="view"/> gets the focus the first time its page appears.</summary>
    public static void SetIsInitial(BindableObject view, bool value) => view.SetValue(IsInitialProperty, value);

    /// <summary>Gets whether <paramref name="view"/> is a section that is kept in view as a whole.</summary>
    public static bool GetIsSection(BindableObject view) => (bool)view.GetValue(IsSectionProperty);

    /// <summary>Sets whether <paramref name="view"/> is a section that is kept in view as a whole.</summary>
    public static void SetIsSection(BindableObject view, bool value) => view.SetValue(IsSectionProperty, value);

    internal static KeyFocusState? GetState(BindableObject view) => (KeyFocusState?)view.GetValue(StateProperty);

    /// <summary>The colour a ring on <paramref name="view"/> is drawn with right now.</summary>
    internal static Color RingColorOf(View view)
    {
        var theme = Application.Current?.RequestedTheme ?? AppTheme.Light;
        return GetRingColor(view)
            ?? SpineTheme.GetAccent(theme)
            ?? (theme == AppTheme.Dark ? Colors.White : Colors.Black);
    }

    /// <summary>Offers a key to the page on top. <see langword="true"/> when the page took it.</summary>
    /// <remarks>On the way to another page no key goes down, as no tap runs (<see cref="PressMotion.IsLeaving"/>).</remarks>
    internal static bool Dispatch(KeyPress key) => (key.IsDown && PressMotion.IsLeaving) || Dispatch(key, TopPage());

    /// <summary>Offers a key to <paramref name="page"/>: the release of a key goes to the page that took the press.</summary>
    internal static bool Dispatch(KeyPress key, Element? page) => page is IKeyFocusPage taker && taker.HandleKey(key);

    /// <summary>Whether the page on top has an <c>OnKey</c> of its own.</summary>
    internal static bool TopPageTakesKeys() => TopPage() is IKeyFocusPage { TakesKeys: true };

    /// <summary>Whether <paramref name="page"/> is one of the pages that are showing.</summary>
    internal static bool IsShown(Element page) => ShownPages.Exists(entry => entry.TryGetTarget(out var shown) && ReferenceEquals(shown, page));

    internal static void PageAppeared(Element page)
    {
        Forget(page);
        ShownPages.Add(new(page));
        Restore(page);
#if IOS || MACCATALYST
        if (page is VisualElement visual and IKeyFocusPage { TakesKeys: true })
            KeyCatcher.Attach(visual);
#endif
    }

    /// <summary>
    /// A page that leaves gives the keys back to the one before it. That page gets its focus back too: it may
    /// not be told that it appears again, as a page is not when a sheet over it closes.
    /// </summary>
    internal static void PageDisappeared(Element page)
    {
        Forget(page);

        if (TopPage() is { } next)
            Restore(next);
#if IOS || MACCATALYST
        if (TopPageTakesKeys())
            KeyCatcher.Return();
#endif
    }

    internal static void OnFocusChanged(View view, bool focused)
    {
        var scale = GetScale(view);
        if (scale != 1.0)
        {
            var target = focused ? scale : 1.0;
            if (ReducedMotion.IsOn)
                view.Scale = target;
            else
                _ = view.ScaleToAsync(target, 120, Easing.CubicOut);
        }

        if (!focused)
            return;

        // A page that is leaving hands its focus to whatever the platform finds next; that is not where the
        // user left it.
        if (PageOf(view) is { } page && ReferenceEquals(TopPage(), page))
            LastFocused.AddOrUpdate(page, new(view));

        KeepSectionInView(view);
    }

    static void Restore(Element page)
    {
        if (!IsSupported || page is not VisualElement visual)
            return;

        visual.Dispatcher.DispatchDelayed(RestoreDelay, () =>
        {
            if (!ReferenceEquals(TopPage(), page) || !IsKeyMode())
                return;

            var remembered = LastFocused.TryGetValue(page, out var last) && last.TryGetTarget(out var view) && CanTakeFocus(view, page)
                ? view
                : null;
            var target = remembered ?? FirstStop(page);

            if (target is not null)
                GetState(target)?.Focus();
        });
    }

    /// <summary>The view marked as initial, else the first focusable view, in the order of the tree.</summary>
    static View? FirstStop(Element page)
    {
        View? first = null;

        foreach (var view in Descendants(page))
        {
            if (!GetIsFocusable(view) || !CanTakeFocus(view, page))
                continue;

            if (GetIsInitial(view))
                return view;

            first ??= view;
        }

        return first;
    }

    static IEnumerable<View> Descendants(Element root)
    {
        foreach (var child in ((IVisualTreeElement)root).GetVisualChildren())
        {
            if (child is not Element element)
                continue;

            if (element is View view)
                yield return view;

            foreach (var descendant in Descendants(element))
                yield return descendant;
        }
    }

    static bool CanTakeFocus(View view, Element page)
    {
        if (view.Handler is null || !view.IsEnabled)
            return false;

        for (Element? current = view; current is not null; current = current.Parent)
        {
            if (current is VisualElement { IsVisible: false })
                return false;

            if (ReferenceEquals(current, page))
                return true;
        }

        return false;
    }

    static Element? PageOf(Element element)
    {
        for (var current = element.Parent; current is not null; current = current.Parent)
        {
            if (current is IKeyFocusPage)
                return current;
        }

        return null;
    }

    internal static Element? TopPage()
    {
        for (var i = ShownPages.Count - 1; i >= 0; i--)
        {
            if (ShownPages[i].TryGetTarget(out var page))
                return page;

            ShownPages.RemoveAt(i);
        }

        return null;
    }

    static void Forget(Element page) =>
        ShownPages.RemoveAll(entry => !entry.TryGetTarget(out var shown) || ReferenceEquals(shown, page));

    /// <summary>
    /// Scrolls the section around <paramref name="view"/> into view, as little as it takes: to the section's
    /// bottom when it ends below the viewport, to its top when it starts above it or is taller than the viewport.
    /// </summary>
    static void KeepSectionInView(View view)
    {
        VisualElement? section = null;
        for (Element? current = view; current is not null; current = current.Parent)
        {
            if (current is VisualElement candidate && GetIsSection(candidate))
            {
                section = candidate;
                break;
            }
        }

        if (section is null)
            return;

        ScrollView? scroll = null;
        var top = 0.0;
        for (Element? current = section; current is not null; current = current.Parent)
        {
            if (current is ScrollView { Orientation: not ScrollOrientation.Horizontal } found)
            {
                scroll = found;
                break;
            }

            if (current is VisualElement element)
                top += element.Y;
        }

        if (scroll is null)
            return;

        scroll.Dispatcher.DispatchDelayed(SectionScrollDelay, () =>
        {
            var viewport = scroll.Height;
            if (viewport <= 0 || section.Height <= 0)
                return;

            var bottom = top + section.Height;
            var shown = scroll.ScrollY;
            double? target = bottom > shown + viewport ? Math.Max(0, Math.Min(top, bottom - viewport))
                : top < shown ? top
                : null;

            if (target is { } y && Math.Abs(shown - y) > 1)
                _ = scroll.ScrollToAsync(0, y, !ReducedMotion.IsOn);
        });
    }

    static void OnIsFocusableChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        if (bindable is not View view)
            return;

        var state = GetState(view);

        if (newValue is true)
        {
            if (state is null)
                view.SetValue(StateProperty, new KeyFocusState(view));
        }
        else if (state is not null)
        {
            state.Dispose();
            view.ClearValue(StateProperty);
        }
    }

    static void Refresh(BindableObject bindable, object? oldValue, object? newValue) => GetState(bindable)?.Refresh();

    static bool IsKeyMode()
    {
        var keyMode = false;
        ReadKeyMode(ref keyMode);
        return keyMode;
    }

    /// <summary>Whether the window is driven by keys right now, and not by touch.</summary>
    static partial void ReadKeyMode(ref bool keyMode);
}

/// <summary>What a page offers <see cref="KeyFocus"/>: a place for keys before the focus moves.</summary>
internal interface IKeyFocusPage
{
    bool HandleKey(KeyPress key);

    /// <summary>Whether the page has an <c>OnKey</c> of its own.</summary>
    bool TakesKeys { get; }
}

/// <summary>
/// The per-view side of <see cref="KeyFocus"/>: follows the view's handler and owns the platform view's
/// focusability and its ring.
/// </summary>
internal sealed partial class KeyFocusState : IDisposable
{
    readonly View _view;
    bool _connected;

    public KeyFocusState(View view)
    {
        _view = view;
        view.HandlerChanging += OnHandlerChanging;
        view.HandlerChanged += OnHandlerChanged;
        SpineTheme.Track(view, Refresh);

        if (view.Handler is not null)
            Connect();
    }

    public View View => _view;

    public void Refresh()
    {
        if (_connected)
            UpdatePlatform();
    }

    public void Focus() => FocusPlatform();

    public void Dispose()
    {
        Disconnect();
        _view.HandlerChanging -= OnHandlerChanging;
        _view.HandlerChanged -= OnHandlerChanged;
    }

    void OnHandlerChanging(object? sender, HandlerChangingEventArgs e)
    {
        if (e.OldHandler is not null)
            Disconnect();
    }

    void OnHandlerChanged(object? sender, EventArgs e)
    {
        if (_view.Handler is not null)
            Connect();
    }

    void Connect()
    {
        if (_connected || _view.Handler?.PlatformView is not { } platformView)
            return;

        _connected = true;
        ConnectPlatform(platformView);
        UpdatePlatform();
    }

    void Disconnect()
    {
        if (!_connected)
            return;

        _connected = false;
        DisconnectPlatform();
    }

    partial void ConnectPlatform(object platformView);

    partial void DisconnectPlatform();

    partial void UpdatePlatform();

    partial void FocusPlatform();
}
