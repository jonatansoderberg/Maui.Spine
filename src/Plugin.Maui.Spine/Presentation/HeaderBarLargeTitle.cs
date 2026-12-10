using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// The large title of a <see cref="NavigableAttribute.LargeTitle"/> page: put it first in the
/// page's scroll content. It shows the page's title (set <see cref="Label.Text"/> to show something
/// else), takes the platform's large-title size, weight, row height and margin from
/// <see cref="HeaderBarConstants"/>, the header's foreground colour when the page fixes one, and is
/// what Spine measures to know when the header bar's title should be in. It fades out as the bar's
/// title fades in, and back in as the page returns to the top.
/// </summary>
/// <example>
/// <code>
/// &lt;CollectionView ItemsSource="{Binding Messages}"&gt;
///     &lt;CollectionView.Header&gt;
///         &lt;HeaderBarLargeTitle /&gt;
///     &lt;/CollectionView.Header&gt;
/// &lt;/CollectionView&gt;
/// </code>
/// </example>
public partial class HeaderBarLargeTitle : Label
{
    private Element? _page;
    private ViewModelBase? _viewModel;

    // The page's TitleMenu, drawn by the platform's label itself: a chevron after the text and a tap that opens the menu.
    private MenuItems? _menu;
    private MenuObserver? _menuObserver;
    private bool _ownsHorizontalOptions;
    private bool _pressed;

    /// <summary>Initializes the title with the platform's large-title measurements.</summary>
    public HeaderBarLargeTitle()
    {
        FontSize = HeaderBarConstants.LargeTitleFontSize;
        FontAttributes = HeaderBarConstants.LargeTitleFontAttributes;
        HeightRequest = HeaderBarConstants.LargeTitleHeight;
        Margin = HeaderBarConstants.LargeTitleMargin;
        VerticalTextAlignment = TextAlignment.Center;
        LineBreakMode = LineBreakMode.TailTruncation;
        SemanticProperties.SetHeadingLevel(this, SemanticHeadingLevel.Level1);

        Loaded += (_, _) => Attach();
        Unloaded += (_, _) => Detach();
        SizeChanged += (_, _) =>
        {
            _page?.SetValue(HeaderBar.LargeTitleViewProperty, this);
            LayoutPlatformTitleMenu();
        };
        HandlerChanged += (_, _) => ApplyTitleMenu();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (_menu is not null && propertyName is nameof(Text) or nameof(FontSize) or nameof(FontAttributes) or nameof(TextColor))
            ApplyTitleMenu();
    }

    private void Attach()
    {
        Detach();

        for (var parent = Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is INavigable && parent.BindingContext is ViewModelBase vm)
            {
                _page = parent;
                _viewModel = vm;
                break;
            }
        }

        if (_page is null || _viewModel is null)
            return;

        // The page's title, unless the app gave the label text of its own.
        if (!IsSet(TextProperty))
            SetBinding(TextProperty, new Binding(nameof(ViewModelBase.Title), source: _viewModel));

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        ApplyForeground();
        ApplyCollapse();
        WatchMenu();

        _page.SetValue(HeaderBar.LargeTitleViewProperty, this);
    }

    private void Detach()
    {
        if (_viewModel is not null)
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;

        if (_page?.GetValue(HeaderBar.LargeTitleViewProperty) == this)
            _page.ClearValue(HeaderBar.LargeTitleViewProperty);

        _page = null;
        _viewModel = null;
        WatchMenu();
        _pressed = false;
        Opacity = 1;
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModelBase.HeaderBarForeground))
            ApplyForeground();
        else if (e.PropertyName is nameof(ViewModelBase.HeaderBarCollapseProgress) or nameof(ViewModelBase.LargeTitle))
            ApplyCollapse();
        else if (e.PropertyName is nameof(ViewModelBase.TitleMenu))
            WatchMenu();
    }

    // The large title and the bar's title cross-fade: one is out as the other is in. A title with a menu dims while
    // the finger is on it.
    private void ApplyCollapse()
    {
        var opacity = _viewModel is { LargeTitle: true } vm ? 1 - vm.HeaderBarCollapseProgress : 1;
        Opacity = _pressed ? opacity * TitleMenuChevron.PressedOpacity : opacity;
    }

    private void SetPressed(bool pressed)
    {
        if (_pressed == pressed)
            return;

        _pressed = pressed;
        ApplyCollapse();
    }

    private void WatchMenu()
    {
        var menu = _viewModel?.TitleMenu;
        if (!ReferenceEquals(menu, _menu))
        {
            _menuObserver?.Dispose();
            _menuObserver = null;
            _menu = menu;
            if (menu is not null)
                _menuObserver = new MenuObserver(menu, ApplyTitleMenu);
        }

        ApplyTitleMenu();
    }

    // The title keeps to its text's width while it has a menu, so the chevron follows the text and the tap is on the
    // title, not on the row's empty end.
    private void ApplyTitleMenu()
    {
        var menu = _menu is { HasVisibleRow: true } ? _menu : null;

        if (menu is not null && !_ownsHorizontalOptions && !IsSet(HorizontalOptionsProperty))
        {
            _ownsHorizontalOptions = true;
            HorizontalOptions = LayoutOptions.Start;
        }
        else if (menu is null && _ownsHorizontalOptions)
        {
            _ownsHorizontalOptions = false;
            ClearValue(HorizontalOptionsProperty);
        }

        if (menu is null)
            _pressed = false;

        ApplyPlatformTitleMenu(menu);
    }

    /// <summary>Shows the chevron and opens <paramref name="menu"/> on a tap, or takes both away when it is null; iOS, the Mac and Android.</summary>
    partial void ApplyPlatformTitleMenu(MenuItems? menu);

    /// <summary>Places the chevron and the tap target in the label's new frame; iOS and the Mac.</summary>
    partial void LayoutPlatformTitleMenu();

    // A fixed header colour (a title over a photo) applies to the large title too; otherwise the
    // app's Label style and theme decide, as for any other text.
    private void ApplyForeground()
    {
        if (_viewModel?.HeaderBarForeground is { } foreground)
            TextColor = foreground;
    }
}
