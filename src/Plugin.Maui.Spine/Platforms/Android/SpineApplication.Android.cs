using AndroidX.Activity;
using AndroidX.Core.View;
using AsyncAwaitBestPractices;
using Plugin.Maui.Spine;
using Plugin.Maui.Spine.Presentation;

namespace Plugin.Maui.Spine.Core;

public partial class SpineApplication<TNavigable> where TNavigable : INavigable
{
    partial void HookAndroidPlatform(Window window)
    {
        // Eagerly measure system bar insets from the Activity's decor view so that
        // ViewModels can access SystemBarInsets immediately — even in their constructors,
        // before the first navigation completes.
        var insetsProvider = _services.GetRequiredService<ISystemInsetsProvider>() as SystemInsetsProvider;
        insetsProvider?.MeasureInitialInsets();

        // The Activity is available by the time the window's Created event fires.
        window.Created += (_, _) =>
        {
            RegisterRootRegionBackHandler();
            Extensions.KeyFocus.Attach(Platform.CurrentActivity?.Window);
            UpdateStatusBarAppearance();
            InitializeEdgeToEdge();
        };

        // Re-apply whenever the user (or SettingsPage) switches theme.
        RequestedThemeChanged += (_, _) =>
        {
            UpdateStatusBarAppearance();
            ApplyWindowBackground();

            // After MAUI's own handlers and the token swap: the theme the views are asked about is the new one.
            window.Dispatcher.Dispatch(() => PlainControlTheme.Refresh(window.Page, _host.RootNavigationRegion, _host.SheetNavigationRegion));
        };
    }

    /// <summary>
    /// Paints the window with the theme's background colour as the theme now stands.
    /// </summary>
    /// <remarks>
    /// The activity declares <c>UiMode</c> among its configuration changes, so a switch does not
    /// recreate it and the window keeps the background drawable it was inflated with: a page with
    /// no background of its own showed the old theme's colour behind the new theme's text. The
    /// tab host paints the window with its bar's surface colour afterwards, on top of this.
    /// </remarks>
    private static void ApplyWindowBackground()
    {
        if (Platform.CurrentActivity is not { Window: { } window, Theme: { } theme })
            return;

        var value = new Android.Util.TypedValue();
        if (!theme.ResolveAttribute(Android.Resource.Attribute.ColorBackground, value, true))
            return;

        window.SetBackgroundDrawable(new Android.Graphics.Drawables.ColorDrawable(new Android.Graphics.Color(value.Data)));
    }

    /// <summary>
    /// Opts the window into edge-to-edge layout and attaches the <see cref="SystemInsetsProvider"/>
    /// to the host's native view(s) so system bar measurements are captured. Safe-area padding for
    /// individual pages is handled by <see cref="NavigationRegion"/> via the provider's
    /// <c>InsetsChanged</c> event.
    /// </summary>
    private void InitializeEdgeToEdge()
    {
        // Disable the default system-bar fitting so content can draw behind the bars.
        if (Platform.CurrentActivity?.Window is { } activityWindow)
        {
            WindowCompat.SetDecorFitsSystemWindows(activityWindow, false);

            // Edge to edge, adjustResize no longer resizes the window: it hands the keyboard's
            // height to the insets listener, and NavigationRegion lifts the page by it. Pan would
            // slide the whole window, header bar included, on top of that.
            var state = activityWindow.Attributes?.SoftInputMode & Android.Views.SoftInput.MaskState ?? 0;
            activityWindow.SetSoftInputMode(state | Android.Views.SoftInput.AdjustResize);
        }

        var insetsProvider = _services.GetRequiredService<ISystemInsetsProvider>() as SystemInsetsProvider;
        if (insetsProvider is null)
            return;

        switch (_host)
        {
            case SpineHostPage hostPage:
                hostPage.InitializeEdgeToEdgeInsets(insetsProvider);
                break;
            case SpineTabbedHostPage tabbedHost:
                tabbedHost.InitializeEdgeToEdgeInsets(insetsProvider);
                break;
        }
    }

    /// <summary>
    /// Keeps the status-bar icon colour in sync with the app theme on Android.
    /// <c>AppearanceLightStatusBars = true</c>  → dark/black icons (for light backgrounds).
    /// <c>AppearanceLightStatusBars = false</c> → light/white icons (for dark backgrounds).
    /// Without this the Activity window defaults to dark icons even in dark mode, while the
    /// BottomSheetDialog (which has its own window driven by Material3 DayNight) correctly
    /// shows white icons — causing a visible flicker when a sheet is shown/dismissed.
    /// </summary>
    private void UpdateStatusBarAppearance()
    {
        if (Platform.CurrentActivity?.Window is not { } activityWindow ||
            Platform.CurrentActivity.Window?.DecorView is not { } decorView)
            return;

        // The shown page's StatusBarStyle wins; Default follows the theme as before.
        WindowCompat.GetInsetsController(activityWindow, decorView)?.AppearanceLightStatusBars = !StatusBar.WantsLightContent(StatusBar.Current);
    }

    private void RegisterRootRegionBackHandler()
    {
        if (Platform.CurrentActivity is not AndroidX.AppCompat.App.AppCompatActivity activity)
            return;

        if (_host.SheetNavigationRegion.BindingContext is not NavigationRegionViewModel sheetVm)
            return;

        NavigationRegionViewModel RootVm() => (NavigationRegionViewModel)_host.RootNavigationRegion.BindingContext;

        var callback = new SpineRegionBackCallback(() =>
        {
            // A visible sheet takes priority: navigate within it if there is a back
            // stack, otherwise dismiss it.  Only fall through to root navigation when
            // no sheet is active.
            if (BottomSheetPageExtensions.ActiveBottomSheetDismiss is not null)
            {
                if (sheetVm.TryEndSearch())
                    return;

                if (sheetVm.BackEnabled())
                    sheetVm.BackAsync().SafeFireAndForget();
                else
                    _ = BottomSheetPageExtensions.DismissActiveBottomSheet();
                return;
            }

            var rootVm = RootVm();

            // A search that has taken the header bar's place ends before the page goes back.
            if (rootVm.TryEndSearch())
                return;

            if (rootVm.BackEnabled())
            {
                rootVm.BackAsync().SafeFireAndForget();
                return;
            }

            // At the active region's root: the tab host may still switch to the first tab
            // (TabRootBackBehavior.SwitchToFirstTab).
            _host.TryHandleRootBack();
        });

        // Enabled when the active region can navigate back, a sheet is active, or the tab host
        // can still handle root back — otherwise back presses leave the app via the default path.
        void UpdateEnabled() =>
            callback.Enabled = RootVm().BackEnabled()
                || RootVm().CurrentRegionViewModel is { SearchHidesHeaderBar: true }
                || BottomSheetPageExtensions.ActiveBottomSheetDismiss is not null
                || _host.CanHandleRootBack;

        // The active region changes on tab switches — keep the CanExecuteChanged subscription
        // pointed at the current region's back command.
        NavigationRegionViewModel? subscribedVm = null;
        void Resubscribe()
        {
            if (subscribedVm is not null)
                subscribedVm.BackCommand.CanExecuteChanged -= OnBackCanExecuteChanged;

            subscribedVm = RootVm();
            subscribedVm.BackCommand.CanExecuteChanged += OnBackCanExecuteChanged;
        }
        void OnBackCanExecuteChanged(object? sender, EventArgs e) => UpdateEnabled();

        Resubscribe();
        UpdateEnabled();
        sheetVm.BackCommand.CanExecuteChanged += (_, _) => UpdateEnabled();
        BottomSheetPageExtensions.ActiveBottomSheetChanged += UpdateEnabled;
        NavigationRegion.SearchChanged += UpdateEnabled;
        _host.ActiveRegionChanged += () =>
        {
            Resubscribe();
            UpdateEnabled();
        };

        activity.OnBackPressedDispatcher.AddCallback(activity, callback);
    }

    private sealed class SpineRegionBackCallback : OnBackPressedCallback
    {
        private readonly Action _navigateBack;

        public SpineRegionBackCallback(Action navigateBack) : base(enabled: false)
        {
            _navigateBack = navigateBack;
        }

        public override void HandleOnBackPressed() => _navigateBack();
    }
}
