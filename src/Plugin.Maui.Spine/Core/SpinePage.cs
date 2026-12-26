namespace Plugin.Maui.Spine.Core;

/// <summary>
/// Base class for all Spine pages. Every page in a Spine application must derive from this class
/// and be decorated with either <see cref="NavigableRegionAttribute"/> or
/// <see cref="NavigableSheetAttribute"/>.
/// </summary>
/// <typeparam name="TViewModel">
/// The ViewModel type for this page. The ViewModel is resolved from the DI container and set as
/// the <c>BindingContext</c> automatically.
/// </typeparam>
/// <example>
/// <code>
/// [NavigableRegion(Title = "Home")]
/// public partial class HomePage : SpinePage&lt;HomePageViewModel&gt;
/// {
///     public HomePage() =&gt; InitializeComponent();
/// }
/// </code>
/// </example>
public abstract class SpinePage<TViewModel> : ContentView, INavigable, IPageFooterSource, Extensions.IKeyFocusPage where TViewModel : ViewModelBase
{
    /// <summary>Identifies the <see cref="Footer"/> bindable property.</summary>
    public static readonly BindableProperty FooterProperty = BindableProperty.Create(
        nameof(Footer),
        typeof(View),
        typeof(SpinePage<TViewModel>),
        propertyChanged: (bindable, _, _) => ((SpinePage<TViewModel>)bindable)._footerChanged?.Invoke(bindable, EventArgs.Empty));

    /// <summary>Identifies the <see cref="HeaderRow"/> bindable property.</summary>
    public static readonly BindableProperty HeaderRowProperty = BindableProperty.Create(
        nameof(HeaderRow),
        typeof(View),
        typeof(SpinePage<TViewModel>),
        propertyChanged: (bindable, _, _) => ((SpinePage<TViewModel>)bindable)._headerRowChanged?.Invoke(bindable, EventArgs.Empty));

    private static IServiceProvider _services => IPlatformApplication.Current?.Services ?? throw new PlatformNotSupportedException();

    /// <summary>
    /// The old name of <see cref="PageEdges"/> inside a page, kept for one release. It shadows
    /// <c>ContentView.SafeAreaEdges</c>, so <c>[NavigableRegion(SafeAreaEdges = SafeAreaEdges.None)]</c> on a page
    /// still compiles; write <c>PageEdges.None</c>.
    /// </summary>
    [Obsolete("Renamed PageEdges: write PageEdges.Top where this says SafeAreaEdges.Top. The old name goes in the release after next.")]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public new static class SafeAreaEdges
    {
        /// <inheritdoc cref="PageEdges.None"/>
        public const PageEdges None = PageEdges.None;

        /// <inheritdoc cref="PageEdges.Top"/>
        public const PageEdges Top = PageEdges.Top;

        /// <inheritdoc cref="PageEdges.Bottom"/>
        public const PageEdges Bottom = PageEdges.Bottom;

        /// <inheritdoc cref="PageEdges.Left"/>
        public const PageEdges Left = PageEdges.Left;

        /// <inheritdoc cref="PageEdges.Right"/>
        public const PageEdges Right = PageEdges.Right;

        /// <inheritdoc cref="PageEdges.All"/>
        public const PageEdges All = PageEdges.All;
    }

    /// <summary>
    /// Initializes the page and resolves <typeparamref name="TViewModel"/>
    /// from the DI container as the <c>BindingContext</c>.
    /// </summary>
    public SpinePage()
    {
        BindingContext = _services.GetService<TViewModel>();
    }

    /// <summary>
    /// Called when the page is shown: opened, come back to from a page that covered it, its tab selected, its sheet
    /// presented. For what belongs to the view and not to the view model: starting an animation, giving a control
    /// the focus, a platform view that needs a nudge. It runs on the UI thread, once per appearance, right before
    /// the view model's <see cref="ViewModelBase.OnAppearingAsync"/>. The base does nothing.
    /// </summary>
    /// <param name="navigationDirection">Whether the page was navigated to or come back to.</param>
    protected virtual void OnAppearing(NavigationDirection navigationDirection)
    {
    }

    /// <summary>
    /// Called when the page stops being shown: covered by another page, popped, its tab left, its sheet closed.
    /// The counterpart of <see cref="OnAppearing"/>, right before the view model's
    /// <see cref="ViewModelBase.OnDisappearingAsync"/>. The base does nothing.
    /// </summary>
    /// <param name="navigationDirection">The direction of the navigation that hides the page.</param>
    protected virtual void OnDisappearing(NavigationDirection navigationDirection)
    {
    }

    /// <summary>
    /// Called for every key of a remote or a keyboard while this page is the one on top, before the platform
    /// moves the focus or clicks the focused view. Return <see langword="true"/> to take the key: the platform
    /// then does nothing with it. Take both the press and the release of a key (<see cref="KeyPress.IsDown"/>),
    /// or the platform acts on the half it is left with. The back key is not offered; it goes through
    /// <see cref="ViewModelBase.OnBackRequestedAsync"/>. Android, iOS and Mac Catalyst (<see cref="KeyPress.IsSupported"/>).
    /// The base returns <see langword="false"/>.
    /// </summary>
    /// <remarks>
    /// On iOS and Mac Catalyst a text field that is being edited keeps its keys, and a key held with Command or
    /// Control goes to the menus. Escape closes nothing by itself there: a page that takes keys takes that one too.
    /// </remarks>
    /// <param name="key">The key, whether it went down or up, and how long it has been held.</param>
    protected virtual bool OnKey(KeyPress key) => false;

    bool Extensions.IKeyFocusPage.HandleKey(KeyPress key) => OnKey(key);

    // The method a delegate to a virtual method ends up at is the override, when there is one.
    bool Extensions.IKeyFocusPage.TakesKeys =>
        new Func<KeyPress, bool>(OnKey).Method.DeclaringType is not { IsGenericType: true } declaring
        || declaring.GetGenericTypeDefinition() != typeof(SpinePage<>);

    private void OnViewAppearing(NavigationDirection navigationDirection)
    {
        Extensions.KeyFocus.PageAppeared(this);
        OnAppearing(navigationDirection);
    }

    private void OnViewDisappearing(NavigationDirection navigationDirection)
    {
        Extensions.KeyFocus.PageDisappeared(this);
        OnDisappearing(navigationDirection);
    }

    private ViewModelBase? _appearanceSource;

    /// <inheritdoc/>
    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        if (ReferenceEquals(_appearanceSource, BindingContext))
            return;

        if (_appearanceSource is { } old)
        {
            old.ViewAppearing -= OnViewAppearing;
            old.ViewDisappearing -= OnViewDisappearing;
        }

        _appearanceSource = BindingContext as ViewModelBase;

        if (_appearanceSource is { } viewModel)
        {
            viewModel.ViewAppearing += OnViewAppearing;
            viewModel.ViewDisappearing += OnViewDisappearing;
        }
    }

    /// <summary>
    /// The main content view of the page. Set this from XAML or code-behind to provide the page UI; either way it
    /// inherits the page's view model as its <c>BindingContext</c>.
    /// </summary>
    /// <remarks>
    /// The same property as <see cref="ContentView.Content"/>, kept so code compiled against earlier versions still
    /// finds it. It once held a <see cref="ContentPresenter"/>, which never hands its content a binding context outside
    /// a control template: content set in code bound to nothing, while XAML set the base property and did not notice.
    /// </remarks>
    public new View? Content
    {
        get => base.Content;
        set => base.Content = value;
    }

    /// <summary>
    /// A view pinned to the bottom of the page, outside its scrolling content: the page's own
    /// primary action, such as <em>Log in</em>, <em>Continue</em> or <em>Pay</em>. In a sheet it
    /// stays at the bottom of the visible part of the sheet at every detent and follows the sheet
    /// while it is dragged. The footer gets the page's <c>BindingContext</c>.
    /// </summary>
    /// <remarks>
    /// Save, Cancel and Done are not footer buttons: they are page actions in the header bar
    /// (<see cref="PageActionAttribute"/>).
    /// </remarks>
    public View? Footer
    {
        get => (View?)GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    /// <summary>
    /// A row under the header bar that belongs to the header, as the search row does: what the page is about or a
    /// choice that holds for all of it (whose figures, which period), kept in view while the content scrolls. It moves
    /// with the page in a push or a pop. Under a floating header (a large title, <c>Overlay</c> or a scroll edge
    /// background) the content scrolls under the row as well as the bar: <c>SafeAreaInsets.Top</c> and the scroll
    /// inset include it, and the scroll edge effect or solid background reaches below it. The row is as tall as it
    /// measures, spans the page's width inside the safe area (give it the page's side margin yourself) and gets the
    /// page's <c>BindingContext</c>. It goes under a search row when the page has one.
    /// </summary>
    public View? HeaderRow
    {
        get => (View?)GetValue(HeaderRowProperty);
        set => SetValue(HeaderRowProperty, value);
    }

    private EventHandler? _footerChanged;
    private EventHandler? _headerRowChanged;

    event EventHandler? IPageFooterSource.HeaderRowChanged
    {
        add => _headerRowChanged += value;
        remove => _headerRowChanged -= value;
    }

    event EventHandler? IPageFooterSource.FooterChanged
    {
        add => _footerChanged += value;
        remove => _footerChanged -= value;
    }
}

/// <summary>
/// A page that may carry a <see cref="SpinePage{TViewModel}.Footer"/> or a <see cref="SpinePage{TViewModel}.HeaderRow"/>,
/// seen without its view model type.
/// </summary>
internal interface IPageFooterSource
{
    View? Footer { get; }

    View? HeaderRow { get; }

    event EventHandler? FooterChanged;

    event EventHandler? HeaderRowChanged;
}
