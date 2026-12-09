using AsyncAwaitBestPractices;
using Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;
using Plugin.Maui.Spine.Services;
using Plugin.Maui.Spine.Svg;
using AndroidPlatform = Microsoft.Maui.Controls.PlatformConfiguration.Android;
using TabbedPage = Microsoft.Maui.Controls.TabbedPage;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// The root host page for a Spine application with tabs — used automatically as the window root
/// when one or more <see cref="NavigableTabAttribute"/> pages are discovered. Renders the native
/// tab bar (<c>UITabBarController</c> on iOS/Mac Catalyst — Liquid Glass on iOS 26 — and Material
/// <c>BottomNavigationView</c> on Android) with one lazily-realized <see cref="NavigationRegion"/>
/// per tab, each owning its own navigation stack.
/// </summary>
internal partial class SpineTabbedHostPage : TabbedPage, ISpineHost, IDisposable
{
    /// <summary>Application title forwarded to the Windows title bar subtitle.</summary>
    public string? AppTitle { get; internal set; }

    /// <summary>Backdrop material applied to the bottom sheet surface on Windows.</summary>
    internal WindowBackdrop BottomSheetBackdrop
    {
        get => _sheets.SheetBackdrop;
        set => _sheets.SheetBackdrop = value;
    }

    /// <summary>The navigation region used to host pages inside bottom sheets.</summary>
    public NavigationRegion SheetNavigationRegion { get; }

    private sealed class TabSlot
    {
        public required TabDefinition Definition { get; init; }
        public required SpineTabPage Page { get; init; }
        public required TabInsetsProvider Insets { get; init; }
        public bool Realized { get; set; }
        public View? RootView { get; set; }

        public NavigationRegionViewModel RegionViewModel => (NavigationRegionViewModel)Page.Region.BindingContext;
    }

    private readonly List<TabSlot> _slots = new();
    private readonly IServiceProvider _services;
    private readonly SpineOptions _options;
    private bool _switchingInCode;
    private readonly BottomSheetCoordinator _sheets;
    private readonly TabBadgeService _badges;
    private readonly IThemeService _theme;
    private readonly GuardRunner _guards;
    private TabSlot _activeSlot;

    /// <inheritdoc cref="ISpineHost.ActiveRegionChanged"/>
    public event Action? ActiveRegionChanged;

    Page ISpineHost.HostPage => this;

    /// <summary>The active tab's navigation region.</summary>
    public NavigationRegion RootNavigationRegion => _activeSlot.Page.Region;

    /// <summary>
    /// The <see cref="NavigationRegionViewModel"/> currently receiving navigation commands:
    /// the sheet region's while a bottom sheet is active, otherwise the active tab's.
    /// </summary>
    internal NavigationRegionViewModel ActiveRegionViewModel =>
        (NavigationRegionViewModel)(_sheets.IsSheetActive ? SheetNavigationRegion.BindingContext : _activeSlot.Page.Region.BindingContext);

    NavigationRegionViewModel ISpineHost.ActiveRegionViewModel => ActiveRegionViewModel;
    Task ISpineHost.WhenSheetClosed => _sheets.WhenClosed;

    /// <summary>Whether a bottom sheet is currently presented over this host.</summary>
    internal bool IsSheetActive => _sheets.IsSheetActive;

    /// <summary>The active tab's insets provider (bottom includes the native tab bar).</summary>
    internal ISystemInsetsProvider ActiveTabInsets => _activeSlot.Insets;

    /// <summary>The root page type of the tab shown now (<see cref="INavigationService.ActiveTab"/>).</summary>
    internal Type ActiveTab => _activeSlot.Definition.PageType;

    /// <summary>The realized root view's BindingContext for the given tab, or <see langword="null"/> when unrealized.</summary>
    internal object? GetTabRootBindingContext(Type pageType)
        => _slots.FirstOrDefault(s => s.Definition.PageType == pageType)?.RootView?.BindingContext;

    /// <inheritdoc cref="ISpineHost.CanHandleRootBack"/>
    public bool CanHandleRootBack =>
        _options.Tabs.RootBackBehavior == TabRootBackBehavior.SwitchToFirstTab
        && !ReferenceEquals(_activeSlot, _slots[0]);

    /// <inheritdoc cref="ISpineHost.TryHandleRootBack"/>
    public bool TryHandleRootBack()
    {
        if (!CanHandleRootBack)
            return false;

        SwitchToAsync(_slots[0].Definition.PageType).SafeFireAndForget();
        return true;
    }

    internal SpineTabbedHostPage(
        NavigationRegistry registry,
        SpineOptions options,
        ISpineTransitions transitions,
        ISystemInsetsProvider insetsProvider,
        [FromKeyedServices("BottomSheet")] NavigationRegion bottomSheetFrameView,
        SpineHostProvider hostProvider,
        TabBadgeService badges,
        IThemeService theme,
        ResourceNameCache svgResources,
        GuardRunner guards,
        IServiceProvider services)
    {
        _services = services;
        _guards = guards;
        _options = options;
        _badges = badges;
        _theme = theme;

        // Safe-area discipline lives on each SpineTabPage child (TabbedPage itself has no
        // SafeAreaEdges surface).

        // Material bottom bar on Android; swipe-between-tabs deliberately excluded — the gesture
        // conflicts with back-swipe and horizontal content gestures.
        this.On<AndroidPlatform>().SetToolbarPlacement(ToolbarPlacement.Bottom);
        this.On<AndroidPlatform>().SetIsSwipePagingEnabled(false);
        this.On<AndroidPlatform>().SetIsSmoothScrollEnabled(false);

        SheetNavigationRegion = bottomSheetFrameView;

        // The sheet is shown in a window of its own and was nobody's child: a theme change reaches an element
        // through its parents, so a colour bound to the theme stayed as it was in an open sheet.
        AddLogicalChild(bottomSheetFrameView);
        _sheets = new BottomSheetCoordinator(this, bottomSheetFrameView, hostProvider);
        _sheets.IsSheetActiveChanged += () => ActiveRegionChanged?.Invoke();
        ActiveRegionChanged += SpineScreen.Update;

        foreach (var definition in registry.Tabs)
        {
            var regionViewModel = services.GetRequiredService<NavigationRegionViewModel>();
            var tabInsets = new TabInsetsProvider(insetsProvider);
            var region = new NavigationRegion(regionViewModel, NavigationPresentation.RegionPresentation, transitions, tabInsets);

            var page = new SpineTabPage(region, KeyedText.Lookup(definition.Meta.EffectiveTabTitle));

#if !IOS && !MACCATALYST
            // Apple platforms get a density-scaled UITabBarItem image in the platform partial;
            // elsewhere a high-resolution bitmap is downscaled by the native bar (Material fixes
            // item icons at 24dp).
            if (definition.Meta.Icon is { } icon)
                page.IconImageSource = SvgBitmapLoader.LoadFromEmbedded(
                    svgResources.Resolve(icon) ?? icon, 96, 96, Colors.Black);
#endif

            var slot = new TabSlot { Definition = definition, Page = page, Insets = tabInsets };
            _slots.Add(slot);
            Children.Add(page);

            // A lightbox covers the whole screen, the tab bar too, as Photos does.
            region.CoversTabBarChanged += covers =>
            {
                if (ReferenceEquals(slot, _activeSlot))
                    PlatformSetTabBarHidden(covers);
            };
        }

        _activeSlot = _slots[0];

        // A tab title that is a key in the string store follows the culture.
        SpineTheme.Track(this, () =>
        {
            foreach (var slot in _slots)
                slot.Page.Title = KeyedText.Lookup(slot.Definition.Meta.EffectiveTabTitle);
        });

        CurrentPageChanged += OnCurrentPageChangedCore;
        _badges.BadgeChanged += OnBadgeChanged;

        HandlerChanged += (_, _) => PlatformAttach();
        Loaded += (_, _) => PlatformAttach();
    }

    /// <summary>
    /// Switches to the tab rooted by <paramref name="pageType"/>. No-op when it is already active.
    /// The tab's region is realized lazily by <see cref="OnCurrentPageChangedCore"/>.
    /// </summary>
    internal Task SwitchToAsync(Type pageType)
    {
        var slot = _slots.FirstOrDefault(s => s.Definition.PageType == pageType)
            ?? throw new InvalidOperationException($"'{pageType.Name}' is not a [NavigableTab] page of this host.");

        if (ReferenceEquals(slot, _activeSlot) && slot.Realized)
            return Task.CompletedTask;

        return MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (!ReferenceEquals(CurrentPage, slot.Page))
                SwitchInCode(slot);
            else
                return EnsureRealizedAsync(slot);

            return Task.CompletedTask;
        });
    }

    /// <summary>
    /// Handles <c>SetRootAsync</c> targeting a tab page: switches to the tab and resets its stack
    /// (an unrealized tab is simply realized; a realized one pops to its root).
    /// </summary>
    internal async Task SetRootTabAsync(Type pageType)
    {
        var slot = _slots.First(s => s.Definition.PageType == pageType);

        if (slot.Realized && slot.RegionViewModel.BackEnabled())
            await slot.RegionViewModel.PopToRootAsync();

        await SwitchToAsync(pageType);

        if (!slot.Realized)
            await EnsureRealizedAsync(slot);
    }

    /// <summary>
    /// Resolves the tab's root page from DI and seeds the region stack with it.
    /// Returns <see langword="true"/> when realization happened in this call.
    /// </summary>
    private async Task<bool> EnsureRealizedAsync(TabSlot slot)
    {
        if (slot.Realized)
            return false;

        slot.Realized = true;

        if (_services.GetRequiredService(slot.Definition.PageType) is not View view)
            return false;

        slot.RootView = view;
        NavigableMeta.Apply(view, slot.Definition.Meta, slot.Insets);

        await slot.RegionViewModel.ResetAsync(view);
        return true;
    }

    private void OnCurrentPageChangedCore(object? sender, EventArgs e)
    {
        var slot = _slots.FirstOrDefault(s => ReferenceEquals(s.Page, CurrentPage));
        if (slot is null || ReferenceEquals(slot, _activeSlot))
            return;

        var previous = _activeSlot;

        // A user's tap on a guarded tab. iOS refuses it before it happens (AllowTabTap); Android and Windows
        // have already switched, so the tab is shown under the guard's cover until the guard passes, or the
        // user is sent back when the guard has no cover.
        var covered = false;
        if (!_switchingInCode && GuardRunner.HasGuards(slot.Definition.PageType))
        {
            if (!TryCover(slot))
            {
                Dispatcher.Dispatch(() => SwitchInCode(previous));
                AskThenSwitchAsync(slot).SafeFireAndForget();
                return;
            }

            covered = true;
        }

        _activeSlot = slot;

        if (!_switchingInCode)
            Haptics.Play(_options.Haptics.TabSwitch);

        if (previous.Realized)
            previous.RegionViewModel.InvokeOnDisappearing();

        if (covered)
            UncoverWhenPassedAsync(slot).SafeFireAndForget();
        else
            ActivateSlotAsync(slot).SafeFireAndForget();

        ActiveRegionChanged?.Invoke();
    }

    /// <summary>
    /// Whether a tap on the tab at <paramref name="index"/> may switch to it. A guarded tab is refused, and
    /// switched to in code once its guards have passed. Used where the platform asks before switching (iOS).
    /// </summary>
    internal bool AllowTabTap(int index)
    {
        if (index < 0 || index >= _slots.Count)
            return true;

        var slot = _slots[index];
        if (ReferenceEquals(slot, _activeSlot) || !GuardRunner.HasGuards(slot.Definition.PageType))
            return true;

        AskThenSwitchAsync(slot).SafeFireAndForget();
        return false;
    }

    private async Task AskThenSwitchAsync(TabSlot slot)
    {
        if (await _guards.PassPageAsync(slot.Definition.PageType, GuardTrigger.Tab))
            await SwitchToAsync(slot.Definition.PageType);
    }

    private void SwitchInCode(TabSlot slot)
    {
        _switchingInCode = true;
        try
        {
            CurrentPage = slot.Page;
        }
        finally
        {
            _switchingInCode = false;
        }
    }

    /// <summary>
    /// Shows the cover of the tab's first guard that has one in place of the tab's page. The page is not
    /// realized, or shown again, until the guards pass.
    /// </summary>
    private bool TryCover(TabSlot slot)
    {
        var context = new GuardContext(GuardTrigger.Tab, slot.Definition.PageType, null, CanCancel: true);

        foreach (var (attribute, guard) in _guards.GuardsOf(slot.Definition.PageType))
        {
            if (guard is IGuardCover cover
                && cover.CreateCover(attribute, context, () => UncoverWhenPassedAsync(slot)) is { } view)
            {
                slot.Page.Content = view;
                return true;
            }
        }

        return false;
    }

    private async Task UncoverWhenPassedAsync(TabSlot slot)
    {
        if (!await _guards.PassPageAsync(slot.Definition.PageType, GuardTrigger.Tab))
            return;

        slot.Page.Content = slot.Page.Region;

        if (ReferenceEquals(slot, _activeSlot))
            await ActivateSlotAsync(slot);
    }

    private async Task ActivateSlotAsync(TabSlot slot)
    {
        // ResetAsync inside realization already fires OnAppearing for a fresh tab;
        // only an already-realized tab needs the appearing forward on switch.
        var justRealized = await EnsureRealizedAsync(slot);
        if (!justRealized)
            slot.RegionViewModel.InvokeOnAppearing();
    }

    /// <summary>
    /// Called from the platform partials when the user re-selects the already-active tab:
    /// pops the tab's stack to root, or raises <see cref="ViewModelBase.OnTabReselectedAsync"/>
    /// when already at root.
    /// </summary>
    internal void OnTabReselected(int index)
    {
        if (index < 0 || index >= _slots.Count)
            return;

        var slot = _slots[index];
        if (!ReferenceEquals(slot, _activeSlot) || !slot.Realized)
            return;

        var vm = slot.RegionViewModel;
        if (vm.BackEnabled())
            vm.PopToRootAsync().SafeFireAndForget();
        else
            vm.CurrentRegionViewModel?.OnTabReselectedAsync().SafeFireAndForget();
    }

    private void OnBadgeChanged(Type pageType, string? text)
    {
        var index = _slots.FindIndex(s => s.Definition.PageType == pageType);
        if (index >= 0)
            MainThread.BeginInvokeOnMainThread(() => PlatformApplyBadge(index, text));
    }

    private void ApplyAllBadges()
    {
        foreach (var (pageType, text) in _badges.Snapshot)
            OnBadgeChanged(pageType, text);
    }

    /// <inheritdoc/>
    protected override void OnAppearing()
    {
        if (_activeSlot.Realized)
            _activeSlot.RegionViewModel.InvokeOnAppearing();
    }

    // Platform partials: native controller/bar wiring (badges, reselection, style, icons, insets).
    partial void PlatformAttach();

    /// <summary>Hides the tab bar, or brings it back, animated.</summary>
    partial void PlatformSetTabBarHidden(bool hidden);
    partial void PlatformApplyBadge(int index, string? text);

    /// <inheritdoc/>
    public void Dispose()
    {
        _badges.BadgeChanged -= OnBadgeChanged;
        _sheets.Dispose();
    }

    /// <summary>The frame of the tab bar's item for <paramref name="pageType"/>, in the window.</summary>
    internal bool TryGetTabFrame(Type pageType, out Rect frame)
    {
        frame = default;
        var index = _slots.FindIndex(s => s.Definition.PageType == pageType);
        return index >= 0 && TryGetTabItemFrame(index, out frame);
    }

    private partial bool TryGetTabItemFrame(int index, out Rect frame);
}
