using System.Globalization;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;
using Microsoft.Maui.Layouts;
using Plugin.Maui.Spine.Svg;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// Internal <see cref="Grid"/> that hosts a page view and an optional title label inside a
/// <see cref="NavigationRegion"/>. The title label is bound to the page's ViewModel
/// and its visibility is driven by <see cref="Plugin.Maui.Spine.Core.ViewModelBase.IsHeaderBarVisible"/>.
/// </summary>
internal sealed partial class PagePresenter : Grid
{
    private const string HeaderBarTitleStyleKey = "HeaderBarTitle";
    private const string HeaderBarTitleDetailStyleKey = "HeaderBarTitleDetail";

    // iOS's navigation subtitle and a Material top app bar's subtitle: the footnote and body-medium sizes.
    private static double PlatformTitleDetailFontSize =>
        OperatingSystem.IsAndroid() ? 14
        : OperatingSystem.IsWindows() ? 12
        : PlatformValue.IsMacIdiom ? 11
        : 13;

    /// <summary>How much of the title's colour the detail line has when the app's style gives it none.</summary>
    private const float TitleDetailAlpha = 0.6f;

    private static double PlatformTitleFontSize =>
        OperatingSystem.IsAndroid() ? 22
        : OperatingSystem.IsWindows() ? 14
        : PlatformValue.IsMacIdiom ? 15
        : 17;

    /// <summary>Breathing room between the title and whatever sits next to it.</summary>
    internal const double TitleEdgePadding = 8;

    /// <summary>
    /// What the title keeps free on a side of the bar with no action: the page margin with glass buttons, on Android
    /// (Material 3's top app bar starts its title 16 dp in without a navigation icon) and on Windows, so a left-aligned
    /// title lines up with the page's content; otherwise <see cref="TitleEdgePadding"/>.
    /// </summary>
    internal static double EmptySideInset =>
        PageActionView.UseGlassHeaderActions || OperatingSystem.IsAndroid() || OperatingSystem.IsWindows()
            ? HeaderBarConstants.PageMargin
            : TitleEdgePadding;

    private Label? _titleLabel;
    private readonly Image _titleIcon;
    private readonly Label _titleDetail;
    private readonly TitleSlotLayout _titleBar;

    // The page's TitleMenu: a chevron after the title and a button over both that opens the menu. Made the first time a
    // page has one, and hidden (so not measured) on a page without.
    private Image? _titleChevron;
    private Button? _titleMenuTarget;
    private MenuItems? _titleMenu;
    private MenuObserver? _titleMenuObserver;
    private bool _titlePressed;

    /// <summary>The row the page's title sits in, part of the page; a lightbox fades it with its other chrome.</summary>
    internal View TitleBar => _titleBar;

    // Behind the title row when content is under the bar and the system draws nothing there: a
    // material that fades in with Opacity as content scrolls under the bar.
    private readonly ContentView _barBackground;
    private ContentPresenter _contentPresenter;
    private readonly ContentView _footerHost;
    private IPageFooterSource? _footerSource;

    // The page's own row under the header bar (SpinePage.HeaderRow), part of the title row.
    private readonly ContentView _headerRowHost;

    // The page's search field in the row below the header bar, at the bottom of the title row.
    private SearchField? _searchField;
    private double _sheetOverhang;

    /// <summary>
    /// The page view currently hosted in this presenter.
    /// Assigning a new value re-binds the title label and slot bindings to the new page's ViewModel.
    /// </summary>
    public View? Content
    {
        get => _contentPresenter.Content;
        set
        {
            _contentPresenter.Content = value;

            // Update bindings sourced from the page view model
            _titleLabel?.SetBinding(Label.IsVisibleProperty, new Binding("BindingContext.IsHeaderBarVisible", source: Content));
            _titleLabel?.SetBinding(Label.HorizontalTextAlignmentProperty, new Binding("BindingContext.TitleAlignment",
                source: Content,
                converter: new TitleAlignmentToTextAlignmentConverter()));
            _titleDetail.SetBinding(Label.HorizontalTextAlignmentProperty, new Binding("BindingContext.TitleAlignment",
                source: Content,
                converter: new TitleAlignmentToTextAlignmentConverter()));

            WatchPage(Content?.BindingContext as ViewModelBase);
            ApplyTitleText();
            WatchFooter(Content as IPageFooterSource);

            ApplyTitleSlots();
        }
    }

    // The header bar measures its own actions and publishes the result on the region view model, which is this
    // presenter's BindingContext. Followed by hand: a MultiBinding set anew for each page is never let go by MAUI,
    // and it kept every page that had been shown (#1083).
    private NavigationRegionViewModel? _region;

    /// <inheritdoc/>
    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        var region = BindingContext as NavigationRegionViewModel;
        if (!ReferenceEquals(region, _region))
        {
            if (_region is not null)
                _region.PropertyChanged -= OnRegionPropertyChanged;

            _region = region;

            if (region is not null)
                region.PropertyChanged += OnRegionPropertyChanged;
        }

        ApplyTitleSlots();
    }

    private void OnRegionPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(NavigationRegionViewModel.PrimaryActionSlot) or nameof(NavigationRegionViewModel.SecondaryActionSlot)
            or nameof(NavigationRegionViewModel.HeaderRegionViewModel))
            ApplyTitleSlots();
    }

    /// <summary>
    /// Turns the header bar's measured action slots into the space the title keeps free on each side; a side with no
    /// action gets plain padding. <see cref="TitleSlotLayout"/> decides how much of it the title uses.
    /// </summary>
    private void ApplyTitleSlots()
    {
        if (_region is null)
            return;

        // The slots are those of the page the header bar shows. During a transition that is the page arriving, and the
        // page leaving keeps the slots it had: its title would otherwise step aside for the other page's actions just
        // as it starts to slide away.
        if (_region.HeaderRegionViewModel is { } header && Content?.BindingContext is ViewModelBase own && !ReferenceEquals(header, own))
            return;

        _titleBar.Slots = new Thickness(Reserve(_region.PrimaryActionSlot), 0, Reserve(_region.SecondaryActionSlot), 0);

        // With glass buttons, on Android and on Windows, a side without an action keeps the page margin, so a left-aligned
        // title starts where the page's content and the buttons' edges do, as a UINavigationBar's does, as Material 3's top
        // app bar's does and as a WinUI title bar's title, 16 points in, does.
        static double Reserve(double slot) => slot > 0 ? slot + HeaderBarConstants.TitleActionGap : EmptySideInset;
    }

    /// <summary>Initializes the presenter, setting up the title label and content grid rows.</summary>
    public PagePresenter()
    {
        _contentPresenter = new ContentPresenter();

        RowDefinitions.Add(new RowDefinition { Height = new GridLength(0) });
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Star });
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        _titleLabel = new Label
        {
            HorizontalOptions = LayoutOptions.Fill,
#if IOS || MACCATALYST
            // UIKit sizes the scroll edge effect to the elements over the scroll view; a label as
            // tall as the bar makes it cover the whole bar rather than stop below the text.
            VerticalOptions = LayoutOptions.Fill,
            VerticalTextAlignment = TextAlignment.Center,
#else
            VerticalOptions = LayoutOptions.Center,
#endif
            HorizontalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.TailTruncation,
            IsVisible = false
        };

        // The page's TitleIcon, laid out after the title's text by the title row.
        _titleIcon = new Image { IsVisible = false, InputTransparent = true };
        AutomationProperties.SetIsInAccessibleTree(_titleIcon, false);

        // The page's TitleDetail, laid out under the title's text by the title row.
        _titleDetail = new Label
        {
            IsVisible = false,
            InputTransparent = true,
            HorizontalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.TailTruncation,
        };

        _titleBar = new TitleSlotLayout();
        _titleBar.Add(_titleLabel);
        _titleBar.Add(_titleIcon);
        _titleBar.Add(_titleDetail);
        _titleBar.Detail = _titleDetail;

        _barBackground = new ContentView { InputTransparent = true, IsVisible = false, Opacity = 0 };

        Children.Add(_barBackground);
        Children.Add(_titleBar);
        AddStatusBarEdge();

        Grid.SetRow(_contentPresenter, 1);
        Children.Add(_contentPresenter);

        _footerHost = new ContentView { IsVisible = false };
        Grid.SetRow(_footerHost, 2);
        Children.Add(_footerHost);

        // Over the content and the bar's background when they share the row, as the search field is. It spans the
        // title row and the content's, so it is laid out at its own height whatever the title row's height is, and
        // that height then sets the title row's (OnHeaderRowSized).
        _headerRowHost = new ContentView { IsVisible = false, VerticalOptions = LayoutOptions.Start, ZIndex = 3 };
        Grid.SetRowSpan(_headerRowHost, 2);
        Children.Add(_headerRowHost);
        _headerRowHost.SizeChanged += (_, _) => OnHeaderRowSized();

        _titleLabel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IsVisible))
            {
                ApplyTitleRowHeight();
                ApplyTitleIcon();
                ApplyTitleDetail();
                ApplyTitleMenuShown();
            }
            else if (e.PropertyName == nameof(Opacity))
            {
                _titleIcon.Opacity = _titleLabel.Opacity;
                _titleDetail.Opacity = _titleLabel.Opacity;
                if (_titleChevron is not null)
                    _titleChevron.Opacity = _titleLabel.Opacity;
            }
            else if (e.PropertyName is nameof(Label.FontSize) or nameof(Label.TextColor) or nameof(Label.FontAttributes))
            {
                ApplyTitleIcon();
                ApplyTitleChevron();
            }
        };

        _titleLabel.HandlerChanged += (_, _) => ApplyResources();
        _titleLabel.SizeChanged += (_, _) => ApplyTitleCapOffset();

        // Keep the colour in sync when the user switches light/dark theme at runtime.
        if (Application.Current is { } app)
            app.RequestedThemeChanged += (_, _) => ApplyTitleTextColor();

        SpineTheme.Track(this, () =>
        {
            ApplyBarBackgroundColor();
            RefreshSoftEdge();
        });
    }

    private ViewModelBase? _page;

    private void WatchFooter(IPageFooterSource? source)
    {
        if (!ReferenceEquals(source, _footerSource))
        {
            if (_footerSource is not null)
            {
                _footerSource.FooterChanged -= OnFooterChanged;
                _footerSource.HeaderRowChanged -= OnHeaderRowChanged;
                if (_footerSource is BindableObject before)
                    before.BindingContextChanged -= OnFooterSourceContextChanged;
            }

            _footerSource = source;

            if (source is not null)
            {
                source.FooterChanged += OnFooterChanged;
                source.HeaderRowChanged += OnHeaderRowChanged;
                if (source is BindableObject page)
                    page.BindingContextChanged += OnFooterSourceContextChanged;
            }
        }

        ApplyFooter();
        ApplyHeaderRow();
    }

    private void OnHeaderRowChanged(object? sender, EventArgs e) => ApplyHeaderRow();

    private void OnFooterSourceContextChanged(object? sender, EventArgs e)
    {
        GivePageContext(_headerRowHost);
        GivePageContext(_footerHost);
    }

    // Set, not bound: a binding that is taken away leaves the value it had, and an empty host kept the last page's
    // view model, and with it the page (#1083).
    private void GivePageContext(ContentView host) =>
        host.BindingContext = host.Content is null ? null : (_footerSource as BindableObject)?.BindingContext;

    // The header row is a property value of the page, as the footer is: hosted here, in the title row,
    // and handed the page's binding context by hand.
    private void ApplyHeaderRow()
    {
        var row = _footerSource?.HeaderRow;

        _headerRowHost.Content = row;
        _headerRowHost.IsVisible = row is not null;

        GivePageContext(_headerRowHost);

        // A new page's row as tall as the last one raises no SizeChanged: read its height now as well.
        OnHeaderRowSized();
        ApplyHeaderRowFrame();
    }

    // The row's height, once it is laid out, moves the title row's bottom, the page's top inset and so the
    // scroll inset.
    private void OnHeaderRowSized()
    {
        if (_page is not { } page)
            return;

        var height = _headerRowHost is { IsVisible: true, Content: not null } && page.IsHeaderBarVisible
            ? Math.Ceiling(_headerRowHost.Height)
            : 0;
        if (height < 0 || Math.Abs(height - page.HeaderRowRestHeight) < 0.5)
            return;

        page.HeaderRowRestHeight = height;
        page.SafeAreaInsets = NavigationRegion.SafeAreaInsetsFor(page, page.SystemBarInsets);
        ApplyTitleRowHeight();
    }

    // Under the header bar and a search row; while a search takes the bar's place the row goes up with the
    // bar and fades, and the content takes its place.
    private void ApplyHeaderRowFrame()
    {
        if (!_headerRowHost.IsVisible || _page is not { } page)
            return;

        var progress = page.SearchProgress;
        var sides = page.SafeAreaInsets;
        var overlayInset = page.HeaderBarFloats ? page.SystemBarInsets.Top : 0;
        var top = overlayInset + page.BarHeight * (1 - progress) + page.SearchRowHeight;

        _headerRowHost.Opacity = 1 - progress;
        _headerRowHost.InputTransparent = progress > 0.5;
        _headerRowHost.Margin = new Thickness(sides.Left, top, sides.Right, 0);
    }

    private void OnFooterChanged(object? sender, EventArgs e) => ApplyFooter();

    // The footer is a property value of the page, not one of its children, so it is hosted here,
    // below the page, and handed the page's binding context by hand.
    private void ApplyFooter()
    {
        var footer = _footerSource?.Footer;

        _footerHost.Content = footer;
        _footerHost.IsVisible = footer is not null;

        GivePageContext(_footerHost);

        ApplySheetOverhang();
    }

    /// <summary>
    /// How far the bottom of this presenter reaches below the visible edge of the sheet it is in.
    /// Android's sheet keeps its full height and slides down to each detent instead of shrinking,
    /// so the content ends this much higher and the footer is lifted with it — on every frame of a
    /// drag, the way UIKit lays out a resizing sheet on iOS. Without it a page is laid out against
    /// the full-height sheet and its bottom is out of reach at a smaller detent.
    /// </summary>
    internal void SetSheetOverhang(double overhang)
    {
        if (Math.Abs(overhang - _sheetOverhang) < 0.5)
            return;

        _sheetOverhang = overhang;
        ApplySheetOverhang();
    }

    private void ApplySheetOverhang()
    {
        _footerHost.TranslationY = -_sheetOverhang;
        _contentPresenter.Margin = new Thickness(0, 0, 0, _sheetOverhang);
    }

    // The presenter follows the page for the two things that change its own layout: an overlay
    // header floats the title row over the content, and a fixed foreground colours the title.
    private void WatchPage(ViewModelBase? page)
    {
        if (ReferenceEquals(page, _page))
        {
            ApplyPageLayout();
            ApplyTitleMenu();
            return;
        }

        if (_page is not null)
            _page.PropertyChanged -= OnPagePropertyChanged;

        _page = page;

        if (page is not null)
            page.PropertyChanged += OnPagePropertyChanged;

        ApplyPageLayout();
        ApplyTitleDetail();
        ApplyTitleMenu();
    }

    private void OnPagePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ViewModelBase.HeaderBarMode) or nameof(ViewModelBase.SystemBarInsets) or nameof(ViewModelBase.SafeAreaInsets)
            or nameof(ViewModelBase.HeaderBarForeground) or nameof(ViewModelBase.IsHeaderBarVisible)
            or nameof(ViewModelBase.LargeTitle) or nameof(ViewModelBase.EffectiveHeaderBarBackground)
            or nameof(ViewModelBase.SearchLayout))
            ApplyPageLayout();
        else if (e.PropertyName is nameof(ViewModelBase.HeaderBarCollapseProgress) or nameof(ViewModelBase.ScrollEdgeProgress)
            or nameof(ViewModelBase.HeaderBarTitleCollapses))
            ApplyCollapse();
        else if (e.PropertyName is nameof(ViewModelBase.HeaderBarScrollSource))
            UpdateSystemScrollEdge();
        else if (e.PropertyName is nameof(ViewModelBase.FormattedTitle))
            ApplyTitleText();
        else if (e.PropertyName is nameof(ViewModelBase.TitleMenu))
            ApplyTitleMenu();
        else if (e.PropertyName is nameof(ViewModelBase.Title) && _titleMenuTarget is not null)
            SemanticProperties.SetDescription(_titleMenuTarget, TitleMenuDescription);
        else if (e.PropertyName is nameof(ViewModelBase.TitleDetail))
        {
            ApplyTitleDetail();
            ApplyTitleMenuShown();
        }
        else if (e.PropertyName is nameof(ViewModelBase.TitleIcon) or nameof(ViewModelBase.TitleIconColor) or nameof(ViewModelBase.TitleIconLineWidthScale))
            ApplyTitleIcon();
        else if (e.PropertyName is nameof(ViewModelBase.SearchProgress))
        {
            ApplySearchRowFrame();
            ApplyHeaderRowFrame();
            ApplyTitleBarMargin();
            ApplyTitleRowHeight();
            ApplyCollapse();
            RefreshSoftEdge();
        }
    }

    // The page's title: its formatted title when it has one, otherwise the plain one, which follows the view model.
    // A label shows one or the other, and setting its text would take a formatted title away again, so the binding
    // goes while a formatted title is shown.
    // The page's TitleIcon after the title, in the page's colour or the title's, shown while the title is. Spine's
    // icons keep room around their glyph (a plus fills about 40 % of its box), so the box is half again the title's
    // font size: the glyph then stands about as tall as the title's capitals.
    private void ApplyTitleIcon()
    {
        if (_titleLabel is null)
            return;

        var svg = _page?.TitleIcon;
        _titleIcon.IsVisible = _titleLabel.IsVisible && !string.IsNullOrWhiteSpace(svg);
        if (!_titleIcon.IsVisible)
            return;

        var size = Math.Round(1.5 * (_titleLabel.FontSize > 0 ? _titleLabel.FontSize : 17));
        _titleIcon.WidthRequest = _titleIcon.HeightRequest = size;
        var colour = _page?.TitleIconColor ?? _titleLabel.TextColor ?? Colors.Black;
        SvgImageSource.SetLightTintColor(_titleIcon, colour);
        SvgImageSource.SetDarkTintColor(_titleIcon, colour);
        SvgImageSource.SetLineWidthScale(_titleIcon, _page?.TitleIconLineWidthScale ?? 1);
        if (SvgImageSource.GetSvg(_titleIcon) != svg)
            SvgImageSource.SetSvg(_titleIcon, svg);
        _titleIcon.Opacity = _titleLabel.Opacity;
    }

    // The page's TitleDetail under the title, shown while the title is; the title row lays the two out as one block.
    private void ApplyTitleDetail()
    {
        if (_titleLabel is null)
            return;

        var text = _page?.TitleDetail;
        _titleDetail.Text = text;
        _titleDetail.IsVisible = _titleLabel.IsVisible && !string.IsNullOrWhiteSpace(text);
        _titleDetail.Opacity = _titleLabel.Opacity;
        _titleBar.InvalidateMeasure();
        ApplyTitleChevron();
    }

    // What a screen reader hears for the title's menu button: the title, and the detail the menu changes.
    private string? TitleMenuDescription =>
        string.IsNullOrWhiteSpace(_page?.TitleDetail) ? _page?.Title : $"{_page?.Title}, {_page?.TitleDetail}";

    private void ApplyTitleMenu()
    {
        var menu = _page?.TitleMenu;
        if (!ReferenceEquals(menu, _titleMenu))
        {
            _titleMenuObserver?.Dispose();
            _titleMenuObserver = null;
            _titleMenu = menu;
            if (menu is not null)
                _titleMenuObserver = new MenuObserver(menu, ApplyTitleMenuShown);
        }

        ApplyTitleMenuShown();
    }

    // A title with a menu with a visible row ends in a chevron, and a button over the two opens the menu: the
    // platform's own, through MenuButton, anchored at the title. The title row lets taps through under a floating
    // header; the button takes them all the same. The button is what a screen reader finds, under the title's name.
    private void ApplyTitleMenuShown()
    {
        if (_titleLabel is null)
            return;

        var shown = _titleLabel.IsVisible && _titleMenu is { HasVisibleRow: true };
        if (!shown && _titleMenuTarget is null)
            return;

        var target = _titleMenuTarget ??= CreateTitleMenuTarget();
        _titleChevron!.IsVisible = shown;
        target.IsVisible = shown;
        MenuButton.SetItems(target, shown ? _titleMenu : null);
        SemanticProperties.SetDescription(target, TitleMenuDescription);
        _titleBar.CascadeInputTransparent = !shown;

        if (shown)
        {
            AutomationProperties.SetIsInAccessibleTree(_titleLabel, false);
            AutomationProperties.SetIsInAccessibleTree(_titleDetail, false);
        }
        else
        {
            _titleLabel.ClearValue(AutomationProperties.IsInAccessibleTreeProperty);
            _titleDetail.ClearValue(AutomationProperties.IsInAccessibleTreeProperty);
        }

        _titlePressed = false;
        ApplyTitleChevron();
        ApplyCollapse();
    }

    private Button CreateTitleMenuTarget()
    {
        _titleChevron = new Image { IsVisible = false, InputTransparent = true };
        AutomationProperties.SetIsInAccessibleTree(_titleChevron, false);
        SvgImageSource.SetRoundLineEnds(_titleChevron, true);
        SvgImageSource.SetPadding(_titleChevron, Thickness.Zero);

        // No look of its own: an empty style keeps the app's implicit Button style (a filled background, a minimum
        // height) off it, and the title and the chevron under it are what shows.
        var target = new Button
        {
            IsVisible = false,
            Style = new Style(typeof(Button)),
            BackgroundColor = Colors.Transparent,
            BorderWidth = 0,
            Padding = Thickness.Zero,
            MinimumHeightRequest = 0,
            MinimumWidthRequest = 0,
            CornerRadius = TitleMenuTargetCornerRadius,
        };

        _titleBar.Chevron = _titleChevron;
        _titleBar.MenuTarget = target;
        _titleBar.Add(_titleChevron);
        _titleBar.Add(target);
        ConnectTitleMenuTarget(target);
        return target;
    }

    /// <summary>The corners of the title's press highlight where the platform draws one (Android's ripple).</summary>
    private const int TitleMenuTargetCornerRadius = 12;

    /// <summary>Gives the title's menu button the platform's press state: iOS and the Mac dim the title, Android ripples.</summary>
    partial void ConnectTitleMenuTarget(Button target);

    private void SetTitlePressed(bool pressed)
    {
        if (_titlePressed == pressed)
            return;

        _titlePressed = pressed;
        ApplyCollapse();
    }

    // The chevron is drawn in the colour of the line it ends (the title, or its detail), about half as tall as that
    // line's capitals and as heavy as its letters.
    private void ApplyTitleChevron()
    {
        if (_titleLabel is null || _titleChevron is not { IsVisible: true } chevron)
            return;

        var line = _titleDetail.IsVisible ? _titleDetail : _titleLabel;
        var font = line.FontSize > 0 ? line.FontSize : _titleDetail.IsVisible ? PlatformTitleDetailFontSize : PlatformTitleFontSize;
        var size = TitleMenuChevron.Size(font);
        chevron.WidthRequest = size.Width;
        chevron.HeightRequest = size.Height;
        var colour = line.TextColor ?? Colors.Black;
        SvgImageSource.SetLightTintColor(chevron, colour);
        SvgImageSource.SetDarkTintColor(chevron, colour);
        SvgImageSource.SetLineWidthScale(chevron, TitleMenuChevron.LineWidthScale(font, line.FontAttributes));
        if (SvgImageSource.GetSvg(chevron) != TitleMenuChevron.Glyph)
            SvgImageSource.SetSvg(chevron, TitleMenuChevron.Glyph);
        chevron.Opacity = _titleLabel.Opacity;
        _titleBar.ChevronGap = TitleMenuChevron.Gap(font);
        UpdateTitleMenuTarget();
    }

    /// <summary>Brings the menu button's press state in line with the title's colour; Android only.</summary>
    partial void UpdateTitleMenuTarget();

    private void ApplyTitleText()
    {
        ApplyTitleIcon();
        if (_titleLabel is null)
            return;

        if (_page?.FormattedTitle is { } formatted)
        {
            _titleLabel.RemoveBinding(Label.TextProperty);
            _titleLabel.FormattedText = formatted;
            _titleLabel.SetBinding(SemanticProperties.DescriptionProperty, new Binding("BindingContext.Title", source: Content));
            return;
        }

        var wasFormatted = _titleLabel.FormattedText is not null;
        if (wasFormatted)
            _titleLabel.FormattedText = null;
        _titleLabel.RemoveBinding(SemanticProperties.DescriptionProperty);
        _titleLabel.SetBinding(Label.TextProperty, new Binding("BindingContext.Title", source: Content));

        // The presenters are reused from page to page, and a platform label that has shown formatted text keeps
        // that text's attributes for the plain text that follows: the next page's title came out in the last span's
        // font. The label's own font, colour and spacing have not changed, so MAUI would not set them again.
        if (wasFormatted && _titleLabel.Handler is { } handler)
        {
            handler.UpdateValue(nameof(ITextStyle.Font));
            handler.UpdateValue(nameof(ITextStyle.TextColor));
            handler.UpdateValue(nameof(ITextStyle.CharacterSpacing));
            handler.UpdateValue(nameof(ILabel.Text));
        }
    }

    private void ApplyPageLayout()
    {
        var floats = _page?.HeaderBarFloats == true;

        // Overlay and large title: the content spans both rows and the title row sits over it,
        // pushed down by the status bar the content host no longer pads.
        Grid.SetRowSpan(_contentPresenter, floats ? 2 : 1);
        Grid.SetRow(_contentPresenter, floats ? 0 : 1);
        ApplyTitleBarMargin();
        _titleBar.InputTransparent = floats;
        // The title was added before the content and would draw under it once they share a row.
        _titleBar.ZIndex = floats ? 2 : 0;
        _barBackground.ZIndex = floats ? 1 : 0;

        ApplySearchRow();
        ApplyHeaderRowFrame();
        ApplyTitleRowHeight();
        ApplyTitleTextColor();
        ApplyBarBackgroundColor();
        ApplyCollapse();
        ApplyStatusBarEdge();
        UpdateSystemScrollEdge();
    }

    // A page that draws under a side of the safe area still keeps its title inside it. While a search
    // takes the header bar's place the title goes up with the bar, keeping its height, and fades.
    private void ApplyTitleBarMargin()
    {
        var floats = _page?.HeaderBarFloats == true;
        var sides = _page?.SafeAreaInsets ?? Thickness.Zero;
        var top = floats ? _page?.SystemBarInsets.Top ?? 0 : 0;
        var givenWay = (_page?.BarHeight ?? HeaderBarConstants.BarHeight) * (_page?.SearchProgress ?? 0);
        _titleBar.Margin = new Thickness(sides.Left, top - givenWay, sides.Right, 0);
    }

    /// <summary>Installs or removes UIKit's scroll edge effect for the page; iOS and Mac Catalyst 26 only.</summary>
    partial void UpdateSystemScrollEdge();

    /// <summary>Brings UIKit's stretched soft edge (iOS 27) in line with the theme; Apple platforms only.</summary>
    partial void RefreshSoftEdge();

    /// <summary>Adds the element a <see cref="HeaderBarBackground.SoftStatusBar"/> effect is sized to; Apple platforms only.</summary>
    partial void AddStatusBarEdge();

    /// <summary>Shows that element, as tall as the status bar, while the page asks for it.</summary>
    partial void ApplyStatusBarEdge();

    /// <summary>
    /// The background the presenter paints behind the title row. A bar with a row of its own has
    /// nothing under it and needs none: the page's own background shows.
    /// </summary>
    private HeaderBarBackground BarBackground =>
        _page is { HeaderBarFloats: true } page ? page.EffectiveHeaderBarBackground : HeaderBarBackground.Transparent;

    /// <summary>Whether UIKit draws this page's background: the system scroll edge effect.</summary>
    private bool UsesSystemScrollEdge =>
        BarBackground.IsScrollEdge() && Services.NavigableMeta.HasSystemScrollEdge;

    // A large title's header shows its title as far as the page has scrolled, and a solid
    // background behind a floating header fades in the same way; otherwise the title is shown
    // outright and the bar has no background of its own.
    private void ApplyCollapse()
    {
        var solid = HasSolidBackground();
        var edge = solid ? _page!.ScrollEdgeProgress : 0;

        // Read the colour again each time the background starts to show: the presenter may not
        // have been in the page tree when the layout was applied, and a theme binding upstream
        // may have settled after the theme callback ran.
        if (edge > 0 && _barBackground.Opacity == 0)
            ApplyBarBackgroundColor();

        var titleOpacity = (_page is { LargeTitle: true } or { HeaderBarTitleCollapses: true } ? _page.HeaderBarCollapseProgress : 1) * Math.Max(1 - (_page?.SearchProgress ?? 0), SearchTitleOpacity);
        _titleLabel!.Opacity = _titlePressed ? titleOpacity * TitleMenuChevron.PressedOpacity : titleOpacity;

        // A title on its way in or out (under a large title, behind a search) is not a button yet.
        if (_titleMenuTarget is { } target)
        {
            target.Opacity = titleOpacity;
            target.InputTransparent = titleOpacity < 0.5;
        }

        _barBackground.IsVisible = solid;
        _barBackground.Opacity = edge;
        ApplySystemScrollEdgeRest();
    }

    /// <summary>
    /// What is left of the title while a search has the header bar's place: next to nothing, but UIKit
    /// sizes its scroll edge effect to the labels in the title row and passes over a label that is
    /// fully transparent, which left the rows sharp under the field and the status bar.
    /// </summary>
    private const double SearchTitleOpacity = 0.02;

    /// <summary>Hides UIKit's scroll edge effect while the page is at rest; Apple platforms only.</summary>
    partial void ApplySystemScrollEdgeRest();

    // Solid, or the band that stands in for the scroll edge effect where the system has none.
    private bool HasSolidBackground() =>
        BarBackground is HeaderBarBackground.Solid || (BarBackground.IsScrollEdge() && !UsesSystemScrollEdge);

    /// <summary>How far the soft stand-in band fades out below the bar.</summary>
    private const double ScrollEdgeBandFade = 24;

    /// <summary>How much longer a blurred soft band fades than a tinted one: it starts inside the bar and ends further below it.</summary>
    private const double SoftBlurFadeFactor = 3.5;

    /// <summary>How opaque the soft stand-in band is behind the bar: rows stay faintly visible through it.</summary>
    private const float ScrollEdgeBandAlpha = 0.9f;

    /// <summary>How far the status-bar stand-in band fades out below the status bar.</summary>
    private const double StatusBarBandFade = 16;

    /// <summary>
    /// Black over the soft blur, as much as iOS 26's soft edge darkened what it blurred: about a fifth
    /// in light mode and two fifths in dark mode (the same as <c>SoftEdgeStretch</c> puts back on iOS 27).
    /// </summary>
    private const float SoftBlurDimLight = 0.22f, SoftBlurDimDark = 0.4f;

    /// <summary>The page's colour over the hard blur: frosted, with the rows' colours still coming through, as UIKit's hard band.</summary>
    private const float ScrollEdgeHardBlurTint = 0.4f;

    /// <summary>How opaque the hard stand-in band is: rows only just show through, as through UIKit's frosted band.</summary>
    private const float ScrollEdgeHardBandAlpha = 0.96f;

    private void ApplyBarBackgroundColor()
    {
        if (!HasSolidBackground())
            return;

        var colour = PageBackground();
        Material.SetTintOpacity(_barBackground, 1);

        if (BarBackground is HeaderBarBackground.Solid)
        {
            Material.SetKind(_barBackground, MaterialKind.None);
            Material.SetSystemBlur(_barBackground, SystemBlur.None);
            Material.SetTint(_barBackground, colour);
            Material.SetFade(_barBackground, 0);
            Material.SetEdgeLine(_barBackground, null);
            _barBackground.HeightRequest = -1;
            _barBackground.VerticalOptions = LayoutOptions.Fill;
            Grid.SetRowSpan(_barBackground, 1);
            return;
        }

        // The scroll edge where the system does not draw it: a blur of the rows behind the bar where
        // the platform has one, the page's colour where it does not, over the same band.
        var blurs = Material.Resolve(MaterialKind.Blur) == MaterialKind.Blur;
        var bar = RowDefinitions[0].Height.Value;
        double height;
        Material.SetKind(_barBackground, MaterialKind.Blur);

        if (BarBackground is HeaderBarBackground.HardEdge)
        {
            // The hard style: nearly opaque, ending at the bar's bottom edge in a hairline.
            var hairline = HairlineThickness();
            height = bar + hairline;
            Material.SetSystemBlur(_barBackground, SystemBlur.Regular);
            Material.SetTint(_barBackground, colour.WithAlpha(blurs ? ScrollEdgeHardBlurTint : ScrollEdgeHardBandAlpha));
            Material.SetFade(_barBackground, 0);
            Material.SetEdgeLine(_barBackground, HairlineColour());
        }
        else
        {
            // The soft style: see-through behind the bar (or only the status bar), fading out below
            // it so rows dissolve into the bar instead of meeting an edge.
            var statusBarOnly = BarBackground is HeaderBarBackground.SoftStatusBar;
            var fade = statusBarOnly ? StatusBarBandFade : ScrollEdgeBandFade;
            height = (statusBarOnly ? _page?.SystemBarInsets.Top ?? 0 : bar) + fade;

            // A blur fades as UIKit's progressive one does: it starts to let go well inside the bar,
            // not at its edge, and reaches further below it.
            if (blurs)
            {
                height += fade;
                fade *= SoftBlurFadeFactor;
            }
            Material.SetSystemBlur(_barBackground, SystemBlur.Thin);
            Material.SetTint(_barBackground, blurs
                ? Colors.Black.WithAlpha(IsDarkTheme() ? SoftBlurDimDark : SoftBlurDimLight)
                : colour.WithAlpha(ScrollEdgeBandAlpha));
            Material.SetFade(_barBackground, fade);
            Material.SetEdgeLine(_barBackground, null);
        }

        _barBackground.HeightRequest = height;
        _barBackground.VerticalOptions = LayoutOptions.Start;
        Grid.SetRowSpan(_barBackground, 2);
    }

    /// <summary>One device pixel, the width of a system separator.</summary>
    private static double HairlineThickness()
    {
        var density = DeviceDisplay.Current.MainDisplayInfo.Density;
        return density > 0 ? 1 / density : 1;
    }

    /// <summary>A separator's colour in the current theme, as UIKit's hairline under a bar.</summary>
    private static Color HairlineColour() =>
        IsDarkTheme() ? Color.FromRgba(84, 84, 88, 166) : Color.FromRgba(60, 60, 67, 74);

    private static bool IsDarkTheme() =>
        Application.Current?.RequestedTheme == AppTheme.Dark
        || (Application.Current?.RequestedTheme != AppTheme.Light
            && Application.Current?.PlatformAppTheme == AppTheme.Dark);

    /// <summary>
    /// The first opaque background from the page view up through the host page, or <see langword="null"/> when
    /// the page and everything it sits on are see-through, as in a translucent window.
    /// </summary>
    internal Color? OwnBackground()
    {
        for (Element? element = Content ?? (Element)this; element is not null; element = element.Parent)
        {
            if (element is VisualElement { BackgroundColor: { Alpha: >= 1 } own })
                return own;
        }

        return null;
    }

    /// <summary>
    /// The colour the page sits on: the first opaque background from the page view up through the
    /// host page (an app styles its <c>ContentPage</c>), otherwise what the platform paints behind
    /// pages in the current theme, so the collapsed bar reads as the page continuing behind the title.
    /// </summary>
    internal Color PageBackground()
    {
        if (OwnBackground() is { } own)
            return own;

        var isDark = IsDarkTheme();

#if IOS || MACCATALYST
        var traits = UIKit.UITraitCollection.FromUserInterfaceStyle(isDark ? UIKit.UIUserInterfaceStyle.Dark : UIKit.UIUserInterfaceStyle.Light);
        return Microsoft.Maui.Platform.ColorExtensions.ToColor(UIKit.UIColor.SystemBackground.GetResolvedColor(traits))
            ?? (isDark ? Colors.Black : Colors.White);
#elif ANDROID
        // The window background is what shows behind every page: the theme's background in the
        // plain host, the bar's surface in the tab host.
        if (Platform.CurrentActivity?.Window?.DecorView.Background is Android.Graphics.Drawables.ColorDrawable drawable)
            return Microsoft.Maui.Platform.ColorExtensions.ToColor(drawable.Color);

        return isDark ? Colors.Black : Colors.White;
#else
        return isDark ? Color.FromArgb("#202020") : Colors.White;
#endif
    }

    /// <summary>
    /// Shows the page's search field at the bottom of the title row when it goes in the row below
    /// the header bar, inside the same side margin as the page's content.
    /// </summary>
    private void ApplySearchRow()
    {
        var shown = _page is { SearchLayout: SearchLayout.Row };

        if (!shown)
        {
            if (_searchField is not null)
            {
                _searchField.IsVisible = false;
                _searchField.Search = null;
            }
            return;
        }

        if (_searchField is null)
        {
            _searchField = new SearchField { VerticalOptions = LayoutOptions.Start, OutlastsFocus = SearchField.HidesHeaderBar };
            Children.Add(_searchField);
        }

        _searchField.Search = _page!.Search;
        _searchField.IsVisible = true;
        // Over the content and the bar's background when they share the row.
        _searchField.ZIndex = 3;
        ApplySearchRowFrame();
    }

    // The field's frame and its own state as far as a search has taken the header bar's place. At
    // rest it is in the row below the bar; while searching it is centred on the bar's item row, its
    // button where the bar's trailing action is. A field shown only for the search stays in the
    // bar's row and comes in from a little below it as the bar goes. On Android the field runs to
    // the sides while searching, as Material's search view header.
    private void ApplySearchRowFrame()
    {
        if (_searchField is not { IsVisible: true } || _page is not { } page)
            return;

        var progress = page.SearchProgress;
        var sides = page.SafeAreaInsets;
        var inset = SearchRowInset * (SearchField.FullWidthWhileSearching ? 1 - progress : 1);
        var overlayInset = page.HeaderBarFloats ? page.SystemBarInsets.Top : 0;

        var activeHeight = SearchField.ActiveRowHeight;
        var activeTop = (HeaderBarConstants.Height - activeHeight) / 2;
        double top, height;

        if (page.SearchInPlace)
        {
            top = activeTop + SearchField.InPlaceRise * (1 - progress);
            height = activeHeight;
        }
        else
        {
            top = page.BarHeight + (activeTop - page.BarHeight) * progress;
            height = HeaderBarConstants.SearchRowHeight + (activeHeight - HeaderBarConstants.SearchRowHeight) * progress;
        }

        _searchField.SideMarginWhileSearching = (BindingContext as NavigationRegionViewModel)?.Presentation is NavigationPresentation.Sheet
            ? HeaderBarConstants.SheetSideMargin
            : HeaderBarConstants.RegionSideMargin;
        _searchField.SearchProgress = progress;
        _searchField.Opacity = page.SearchInPlace ? progress : 1;
        _searchField.HeightRequest = height;
        _searchField.Margin = new Thickness(sides.Left + inset, overlayInset + top, sides.Right + inset, 0);
    }

    /// <summary>
    /// How far in from the page's sides the search row starts: the page margin, less the room
    /// UIKit's search bar keeps around its field.
    /// </summary>
    private static double SearchRowInset =>
#if IOS || MACCATALYST
        HeaderBarConstants.PageMargin - 8;
#else
        HeaderBarConstants.PageMargin;
#endif

    // The title row is the header bar's height; under an overlay header it also holds the status
    // bar the title is pushed down by. The title centres on the item row (Height) at the top of the
    // bar, not on the whole bar, which is taller on iOS 26.
    private void ApplyTitleRowHeight()
    {
        if (!_titleLabel!.IsVisible)
        {
            RowDefinitions[0].Height = new GridLength(0);
            return;
        }

        var overlayInset = _page?.HeaderBarFloats == true ? _page.SystemBarInsets.Top : 0;
        var search = _page?.SearchRowHeight ?? 0;
        var headerRow = _page?.HeaderRowHeight ?? 0;
        var barHeight = _page?.BarHeight ?? HeaderBarConstants.BarHeight;
        RowDefinitions[0].Height = new GridLength(barHeight + overlayInset + search + headerRow);

        // Padding keeps the label as tall as the bar and a search row below it, so UIKit's edge
        // effect covers all of it. UIKit's own hard band under an inline title in a pushed or root
        // navigation stack stops at the items, though (a large title's, a sheet's and one over a
        // search field reach the bar's bottom), so there the label ends with the item row. The
        // search row's height at rest, also while a search takes it away: a padding is not
        // animated, and the title would drop as the row started to shrink.
        var row = _page is { SearchLayout: SearchLayout.Row, SearchInPlace: false };
        var ownRow = _page?.HeaderRowRestHeight ?? 0;
        var below = new Thickness(0, 0, 0, barHeight - HeaderBarConstants.Height + (row ? HeaderBarConstants.SearchRowHeight : 0) + ownRow);
        var itemsOnly = BarBackground is HeaderBarBackground.HardEdge
            && _page?.LargeTitle != true
            && !row
            && ownRow == 0
            && (BindingContext as NavigationRegionViewModel)?.Presentation is not NavigationPresentation.Sheet;
        _titleLabel.Padding = itemsOnly ? Thickness.Zero : below;
        _titleLabel.Margin = itemsOnly ? below : Thickness.Zero;

        ApplyBarBackgroundColor();
    }

    private void ApplyResources()
    {
        if (_titleLabel is null)
            return;

        var style = TryFindStyle(Application.Current?.Resources, HeaderBarTitleStyleKey);
        if (style is not null)
        {
            _titleLabel.Style = style;
        }
        else
        {
            // No style of the app's: the platform's own title. An iOS navigation bar's is 17 points and heavy, a
            // Material top app bar's 22 sp and regular, a Mac toolbar's 15 points and heavy (13 in a window scaled
            // to match iPad, which draws at 77 %), a Windows header's the 14-point strong body text.
            _titleLabel.ClearValue(StyleProperty);
            _titleLabel.FontSize = PlatformTitleFontSize;
            _titleLabel.FontAttributes = OperatingSystem.IsAndroid() ? FontAttributes.None : FontAttributes.Bold;
        }

        if (TryFindStyle(Application.Current?.Resources, HeaderBarTitleDetailStyleKey) is { } detailStyle)
        {
            _titleDetail.Style = detailStyle;
        }
        else
        {
            _titleDetail.ClearValue(StyleProperty);
            _titleDetail.FontSize = PlatformTitleDetailFontSize;
            _titleDetail.FontAttributes = FontAttributes.None;
        }

        // AppThemeBinding inside a keyed style may evaluate to the Light value even in
        // dark mode when the label lives inside a BottomSheetDialog on Android.
        // A direct SetValue always wins over the style and uses the real platform theme.
        ApplyTitleTextColor();

        ApplyTitleCapOffset();
    }

    /// <summary>
    /// Centres the title's capitals on the row rather than its line box, so it lines up with the
    /// action beside it. Applied as a translation because it is a rendering correction, not a
    /// layout one — the label keeps the whole row and only its glyphs move.
    /// </summary>
    private void ApplyTitleCapOffset()
    {
        if (_titleLabel is null)
            return;

        var offset = TitleCapOffset.For(_titleLabel);
        if (!_titleLabel.TranslationY.Equals(offset))
            _titleLabel.TranslationY = offset;
    }


    private void ApplyTitleTextColor()
    {
        if (_titleLabel is null) return;

        if (_page?.HeaderBarForeground is { } foreground)
        {
            _titleLabel.TextColor = foreground;
        }
        else
        {
            var isDark = Application.Current?.RequestedTheme == AppTheme.Dark
                || (Application.Current?.RequestedTheme != AppTheme.Light
                    && Application.Current?.PlatformAppTheme == AppTheme.Dark);
            _titleLabel.TextColor = isDark ? Colors.White : Colors.Black;
        }

        // The detail in the title's colour, softer, unless the app's detail style gives it a colour of its own.
        if (_titleDetail.Style?.Setters.Any(s => s.Property == Label.TextColorProperty) != true)
            _titleDetail.TextColor = _titleLabel.TextColor.WithAlpha(TitleDetailAlpha);

        ApplyTitleChevron();
    }

    private static Style? TryFindStyle(ResourceDictionary? resources, string key)
    {
        if (resources is null)
            return null;

        if (resources.TryGetValue(key, out var v) && v is Style s)
            return s;

        foreach (var merged in resources.MergedDictionaries)
        {
            var found = TryFindStyle(merged, key);
            if (found is not null)
                return found;
        }

        return null;
    }
}

/// <summary>
/// Single-child layout that places the page title between the header bar's actions.
/// </summary>
/// <remarks>
/// The rule it exists for: a centred title stops being centred the moment it grows past the
/// nearest action, so while it fits it gets that mirrored width and sits in the middle of the bar.
/// A title too long to fit is going to be truncated whatever we do — then it may as well spend the
/// room on the side that carries no action, instead of being cut at a mirror of the side that does.
/// A left-aligned title always takes the whole space between the actions.
///
/// This is a layout rather than a margin on the label because the test needs the title's
/// unconstrained width, and the only place a child measures reliably is inside the layout pass.
/// </remarks>
internal sealed class TitleSlotLayout : Layout, ILayoutManager
{
    /// <summary>
    /// Space to keep free on each side: an action slot where the header bar has an action,
    /// plain padding where it has none. Set by <see cref="PagePresenter"/>.
    /// </summary>
    public static readonly BindableProperty SlotsProperty = BindableProperty.Create(
        nameof(Slots),
        typeof(Thickness),
        typeof(TitleSlotLayout),
        new Thickness(PagePresenter.EmptySideInset, 0, PagePresenter.EmptySideInset, 0),
        propertyChanged: (bindable, _, _) => ((TitleSlotLayout)bindable).InvalidateMeasure());

    private Size _natural;

    public Thickness Slots
    {
        get => (Thickness)GetValue(SlotsProperty);
        set => SetValue(SlotsProperty, value);
    }

    protected override ILayoutManager CreateLayoutManager() => this;

    /// <summary>The room between the title's text and its icon's box; the room around the icon's glyph adds to it.</summary>
    internal const double IconSpacing = 0;

    /// <summary>The chevron of a title with a menu, laid out after the text and the icon, or after the detail.</summary>
    internal View? Chevron { get; set; }

    /// <summary>The page's TitleDetail: a line under the title's text, the two centred on the bar as one block.</summary>
    internal View? Detail { get; set; }

    /// <summary>The button that opens a title's menu, over the text, the icon and the chevron.</summary>
    internal View? MenuTarget { get; set; }

    /// <summary>The room between the title's text (or icon) and the chevron.</summary>
    internal double ChevronGap { get; set; }

    /// <summary>How far the menu's button reaches past the title and the chevron, and how tall it is at most.</summary>
    private const double TargetOutset = 6, TargetMaxHeight = 48;

    private Size _icon;
    private Size _chevron;
    private Size _detail;

    Size ILayoutManager.Measure(double widthConstraint, double heightConstraint)
    {
        _natural = Size.Zero;
        _icon = Size.Zero;
        _chevron = Size.Zero;
        _detail = Size.Zero;

        if (Count == 0 || this[0] is not IView child || child.Visibility != Visibility.Visible)
            return Size.Zero;

        // Unconstrained on purpose: the label truncates, so measuring it against the width it is
        // about to get back would only ever confirm that it fits.
        _natural = child.Measure(double.PositiveInfinity, heightConstraint);
        if (Icon is { } icon)
            _icon = icon.Measure(double.PositiveInfinity, double.PositiveInfinity);
        if (VisibleChevron is { } chevron)
            _chevron = chevron.Measure(double.PositiveInfinity, double.PositiveInfinity);
        if (VisibleDetail is { } detail)
            _detail = detail.Measure(double.PositiveInfinity, double.PositiveInfinity);
        if (MenuTarget is IView { Visibility: Visibility.Visible } target)
            target.Measure(double.PositiveInfinity, double.PositiveInfinity);

        var width = double.IsInfinity(widthConstraint)
            ? BlockWidth + Slots.HorizontalThickness
            : widthConstraint;

        return new Size(width, _natural.Height);
    }

    // The page's title icon, when it has one to show (PagePresenter's second child).
    private IView? Icon => Count > 1 && this[1] is IView { Visibility: Visibility.Visible } icon ? icon : null;

    private IView? VisibleChevron => Chevron is IView { Visibility: Visibility.Visible } chevron ? chevron : null;

    private IView? VisibleDetail => Detail is IView { Visibility: Visibility.Visible } detail ? detail : null;

    // The title's text and what follows it, or with a detail the wider of its two lines: the title and its icon, the
    // detail and the chevron.
    private double BlockWidth => VisibleDetail is null
        ? _natural.Width + TrailingRoom
        : Math.Max(_natural.Width + IconRoom, _detail.Width + ChevronRoom);

    private double IconRoom => Icon is null ? 0 : IconSpacing + _icon.Width;

    private double ChevronRoom => VisibleChevron is null ? 0 : ChevronGap + _chevron.Width;

    // What follows the title's text and stays when the text is truncated.
    private double TrailingRoom => IconRoom + ChevronRoom;

    Size ILayoutManager.ArrangeChildren(Rect bounds)
    {
        if (Count == 0 || this[0] is not IView child)
            return bounds.Size;

        if (VisibleDetail is { } detail)
            return ArrangeWithDetail(bounds, child, detail);

        var mirrored = Math.Max(Slots.Left, Slots.Right);
        var centredRoom = bounds.Width - (2 * mirrored);
        var isCentred = this[0] is Label { HorizontalTextAlignment: TextAlignment.Center };
        var trailing = TrailingRoom;

        // A centred title stays put, as a navigation bar's does: it keeps its own width in the
        // middle of the bar, so an action that grows or shrinks beside it (even inside an
        // animation) does not change its frame, and it is truncated rather than pushed aside
        // when it no longer fits. With an icon or a menu's chevron, the title and those are
        // centred together, and the title gives way first.
        // Before the title is measured its natural width is 0: a frame of that width would be a
        // point that the title then grows out of.
        var (left, width) = isCentred
            ? _natural.Width > 0
                ? CentredFrame(bounds.Width, Math.Min(_natural.Width + trailing, centredRoom))
                : (mirrored, centredRoom)
            : (Slots.Left, bounds.Width - Slots.HorizontalThickness);
        var textWidth = trailing > 0 && _natural.Width > 0 ? Math.Min(_natural.Width, width - trailing) : width - trailing;

        child.Arrange(new Rect(bounds.X + left, bounds.Y, Math.Max(0, textWidth), bounds.Height));

        // Centred on the title's text: the label's own row, above the padding and margin that keep it as tall as the bar.
        var label = this[0] as Label;
        var textTop = label is null ? 0 : label.Margin.Top + label.Padding.Top;
        var textHeight = bounds.Height - (label is null ? 0 : label.Margin.VerticalThickness + label.Padding.VerticalThickness);
        var start = bounds.X + left;
        var end = start + Math.Max(0, textWidth);

        if (Icon is { } icon && label is not null)
        {
            icon.Arrange(new Rect(end + IconSpacing, bounds.Y + textTop + ((textHeight - _icon.Height) / 2), _icon.Width, _icon.Height));
            end += IconSpacing + _icon.Width;
        }

        if (VisibleChevron is { } chevron)
        {
            chevron.Arrange(new Rect(end + ChevronGap, bounds.Y + textTop + ((textHeight - _chevron.Height) / 2), _chevron.Width, _chevron.Height));
            end += ChevronGap + _chevron.Width;
        }

        if (MenuTarget is IView { Visibility: Visibility.Visible } target)
        {
            var height = Math.Min(textHeight, TargetMaxHeight);
            var x = Math.Max(bounds.X, start - TargetOutset);
            var right = Math.Min(bounds.Right, end + TargetOutset);
            target.Arrange(new Rect(x, bounds.Y + textTop + ((textHeight - height) / 2), Math.Max(0, right - x), height));
        }

        return bounds.Size;
    }

    // The title over its detail, the two as one block in the middle of the item row (or at its start for a title on
    // the left): each line centred in the block, the icon after the title's text and the chevron after the detail's,
    // so a menu's chevron ends the line that names the choice. The title's label keeps its padding and margin, which
    // make it as tall as the bar; it gives up the detail's height at its bottom, which lifts its text by half of it.
    private Size ArrangeWithDetail(Rect bounds, IView title, IView detail)
    {
        var mirrored = Math.Max(Slots.Left, Slots.Right);
        var centredRoom = bounds.Width - (2 * mirrored);
        var isCentred = this[0] is Label { HorizontalTextAlignment: TextAlignment.Center };
        var (left, width) = isCentred
            ? _natural.Width > 0
                ? CentredFrame(bounds.Width, Math.Min(BlockWidth, centredRoom))
                : (mirrored, centredRoom)
            : (Slots.Left, bounds.Width - Slots.HorizontalThickness);

        var label = this[0] as Label;
        var textTop = label is null ? 0 : label.Margin.Top + label.Padding.Top;
        var textHeight = bounds.Height - (label is null ? 0 : label.Margin.VerticalThickness + label.Padding.VerticalThickness);
        var titleLine = Math.Max(0, _natural.Height - (label is null ? 0 : label.Margin.VerticalThickness + label.Padding.VerticalThickness));
        var middle = bounds.Y + textTop + (textHeight / 2);
        var titleMiddle = middle - (_detail.Height / 2);
        var detailTop = titleMiddle + (titleLine / 2);

        var titleWidth = Math.Max(0, Math.Min(_natural.Width, width - IconRoom));
        var titleX = bounds.X + left + (isCentred ? (width - titleWidth - IconRoom) / 2 : 0);
        title.Arrange(new Rect(titleX, bounds.Y, titleWidth, Math.Max(0, bounds.Height - _detail.Height)));

        var end = titleX + titleWidth;
        if (Icon is { } icon)
        {
            icon.Arrange(new Rect(end + IconSpacing, titleMiddle - (_icon.Height / 2), _icon.Width, _icon.Height));
            end += IconSpacing + _icon.Width;
        }

        var detailWidth = Math.Max(0, Math.Min(_detail.Width, width - ChevronRoom));
        var detailX = bounds.X + left + (isCentred ? (width - detailWidth - ChevronRoom) / 2 : 0);
        detail.Arrange(new Rect(detailX, detailTop, detailWidth, _detail.Height));

        var detailEnd = detailX + detailWidth;
        if (VisibleChevron is { } chevron)
        {
            // Centred on the detail's text, inside its margin: an app's style can then pull the line up with a negative top
            // margin and lift the two lines with a bottom one without the chevron leaving the text.
            var margin = (detail as View)?.Margin ?? default;
            var textMiddle = detailTop + margin.Top + ((_detail.Height - margin.VerticalThickness) / 2);
            chevron.Arrange(new Rect(detailEnd + ChevronGap, textMiddle - (_chevron.Height / 2), _chevron.Width, _chevron.Height));
            detailEnd += ChevronGap + _chevron.Width;
        }

        if (MenuTarget is IView { Visibility: Visibility.Visible } target)
        {
            var height = Math.Min(textHeight, Math.Max(TargetMaxHeight, titleLine + _detail.Height));
            var x = Math.Max(bounds.X, Math.Min(titleX, detailX) - TargetOutset);
            var right = Math.Min(bounds.Right, Math.Max(end, detailEnd) + TargetOutset);
            target.Arrange(new Rect(x, middle - (height / 2), Math.Max(0, right - x), height));
        }

        return bounds.Size;
    }

    static (double Left, double Width) CentredFrame(double barWidth, double width) =>
        ((barWidth - width) / 2, width);
}

internal class TitleAlignmentToTextAlignmentConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is Core.TitleAlignment alignment)
        {
            return alignment == Core.TitleAlignment.Left ? TextAlignment.Start : TextAlignment.Center;
        }
        return TextAlignment.Center;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
