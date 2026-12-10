using Android.Views;
using Google.Android.Material.BottomNavigation;
using Microsoft.Maui.Platform;
using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Presentation;

internal partial class SpineTabbedHostPage
{
    private BottomNavigationView? _bottomNav;
    private bool _watchingTheme;

    partial void PlatformAttach()
    {
        if (_bottomNav is null or { IsAttachedToWindow: false })
        {
            var root = Platform.CurrentActivity?.Window?.DecorView as ViewGroup;
            var bottomNav = root is null ? null : FindBottomNavigationView(root);

            if (bottomNav is null)
                return;

            _bottomNav = bottomNav;
            bottomNav.ItemReselected += OnItemReselected;

            // The bar has no height until it has been measured, and it remeasures when the
            // window insets change (gesture bar, three-button navigation, rotation).
            bottomNav.LayoutChange += OnBottomNavLayoutChange;

            ApplyStyle(bottomNav);
            ApplyTabBarInset();

            // The bar stays beside the content, which the window resizes above the keyboard: without this it rode on
            // the keyboard between the list and the keys, where iOS hides it.
            bottomNav.ViewTreeObserver?.AddOnGlobalLayoutListener(new KeyboardWatcher(this, bottomNav));
        }

        WatchTheme();

        ApplyAllBadges();
    }

    /// <remarks>
    /// The Material bar takes its own room beside the content, so hiding it lets the tab's region
    /// reach the bottom of the window. It goes at once, before a lightbox measures where it opens
    /// from, and fades back in once the lightbox has gone.
    /// </remarks>
    partial void PlatformSetTabBarHidden(bool hidden)
    {
        _pageHidesTabBar = hidden;
        ApplyTabBarHidden();
    }

    // Why the bar is away: a page (a lightbox, HidesTabBar) or the keyboard. It comes back when neither holds.
    private bool _pageHidesTabBar, _keyboardHidesTabBar;

    private void ApplyTabBarHidden()
    {
        var hidden = _pageHidesTabBar || _keyboardHidesTabBar;

        if (_bottomNav is not { } bar || hidden == _tabBarHidden)
            return;

        var content = TabContent(bar);

        if (hidden)
        {
            bar.Animate()?.Cancel();
            bar.Visibility = ViewStates.Gone;

            // With the bar gone the content reaches the foot of the window, under the system
            // navigation the bar used to take on itself: the lightbox reaches under it, as over the
            // bar, and a page that hides the bar keeps the window's bottom inset, or its last rows
            // end under the gesture bar, the three buttons or a tablet's taskbar.
            if (content?.LayoutParameters is ViewGroup.MarginLayoutParams margins)
            {
                _contentBottomMargin = margins.BottomMargin;
                margins.BottomMargin = 0;
                content.LayoutParameters = margins;
            }

            _tabBarHidden = true;
            foreach (var slot in _slots)
                slot.Insets.SetBottomOverride(null);

            return;
        }

        if (content?.LayoutParameters is ViewGroup.MarginLayoutParams restore && _contentBottomMargin is { } margin)
        {
            restore.BottomMargin = margin;
            content.LayoutParameters = restore;
            _contentBottomMargin = null;
        }

        // Measured once the bar and the content have been laid out again.
        _tabBarHidden = false;
        bar.Post(ApplyTabBarInset);

        bar.Alpha = 0;
        bar.Visibility = ViewStates.Visible;
        bar.Animate()?.Alpha(1).SetDuration(200).Start();
    }

    private int? _contentBottomMargin;
    private bool _tabBarHidden;

    private sealed class KeyboardWatcher(SpineTabbedHostPage host, Android.Views.View bar)
        : Java.Lang.Object, ViewTreeObserver.IOnGlobalLayoutListener
    {
        public void OnGlobalLayout()
        {
            if (AndroidX.Core.View.ViewCompat.GetRootWindowInsets(bar) is not { } insets)
                return;

            var up = insets.IsVisible(AndroidX.Core.View.WindowInsetsCompat.Type.Ime());
            if (up == host._keyboardHidesTabBar)
                return;

            host._keyboardHidesTabBar = up;
            // Not inside the layout pass that reported it.
            bar.Post(host.ApplyTabBarHidden);
        }
    }

    /// <summary>The container the tabs' pages are shown in, beside the bar.</summary>
    private static Android.Views.View? TabContent(Android.Views.View bar)
    {
        var context = bar.Context;
        var id = context?.Resources?.GetIdentifier("navigationlayout_content", "id", context.PackageName) ?? 0;
        return id == 0 ? null : bar.RootView?.FindViewById(id);
    }

    private void OnBottomNavLayoutChange(object? sender, Android.Views.View.LayoutChangeEventArgs e) =>
        ApplyTabBarInset();

    /// <summary>
    /// Reports how much of the Material bar actually covers each tab's content as that tab's
    /// bottom safe-area inset.
    /// </summary>
    /// <remarks>
    /// The overlap, and not the bar's height. Whether the bar covers content or stands beside it
    /// is MAUI's decision, not Spine's: measured on Android 17 the tab page is 872 dp of a
    /// 952 dp window, ending exactly where the bar begins — the bar takes its own space, and a
    /// page told to reserve its height would reserve it a second time. That was a visible band of
    /// empty list above the bar on every scrolling page.
    /// <para>
    /// Measuring the overlap covers both arrangements without asking which one is in force. Where
    /// the bar does draw over the content the whole height comes back, which is what the earlier
    /// unconditional value assumed.
    /// </para>
    /// <para>
    /// The bar applies the system navigation inset to itself, so whatever it covers already
    /// includes it and must not be added twice.
    /// </para>
    /// </remarks>
    private void ApplyTabBarInset()
    {
        if (_tabBarHidden || _bottomNav is not { IsAttachedToWindow: true } bottomNav)
            return;

        var density = bottomNav.Context?.Resources?.DisplayMetrics?.Density ?? 1f;
        if (density <= 0)
            return;

        var barLocation = new int[2];
        bottomNav.GetLocationOnScreen(barLocation);
        var barTop = barLocation[1];

        foreach (var slot in _slots)
        {
            if (slot.Page.Handler?.PlatformView is not Android.Views.View pageView)
                continue;

            var pageLocation = new int[2];
            pageView.GetLocationOnScreen(pageLocation);

            var covered = pageLocation[1] + pageView.Height - barTop;

            slot.Insets.SetBottomOverride(covered > 0 ? covered / density : 0);
        }
    }

    /// <summary>
    /// Re-themes the native bar when the system switches between light and dark.
    /// </summary>
    /// <remarks>
    /// The MAUI activity declares <c>UiMode</c> among its <c>ConfigurationChanges</c>, so Android
    /// does not recreate it and nothing re-inflates the bar. Its Material colours were resolved
    /// from the theme when it was created and stay resolved — the page turns light while the bar
    /// keeps the previous theme's surface until the app is restarted (#22).
    ///
    /// Subscribed once and never unsubscribed: the host lives as long as the window does, and a
    /// bar that stops following the theme halfway through a session is the defect again. The
    /// theme service, not <c>RequestedThemeChanged</c>: it fires after the token dictionary has
    /// been swapped, which the style's resource keys read.
    /// </remarks>
    private void WatchTheme()
    {
        if (_watchingTheme)
            return;

        _watchingTheme = true;
        _theme.Changed += (_, _) => Dispatcher.Dispatch(ReapplyBarAppearance);
    }

    private void ReapplyBarAppearance()
    {
        if (_bottomNav is not { IsAttachedToWindow: true } bottomNav)
            return;

        ApplyThemeColors(bottomNav);

        // Spine's own overrides go on top of the theme, in the same order as at attach.
        ApplyStyle(bottomNav);
        ApplyAllBadges();
    }

    /// <summary>
    /// Reads the bar's surface and item tints out of the activity's theme as it now stands.
    /// </summary>
    /// <remarks>
    /// The theme itself does follow the configuration change; it is only the colours already
    /// resolved into the view that are stale. Resolving them again is therefore enough, and it
    /// keeps the bar on whatever the app's Material theme says rather than on a colour Spine
    /// picked for it.
    /// </remarks>
    private static void ApplyThemeColors(BottomNavigationView bottomNav)
    {
        if (bottomNav.Context is not { Theme: { } theme } context)
            return;

        // colorSurface first, because that is what the bar was inflated with: preferring
        // colorSurfaceContainer gave a bar that changed shade the first time the theme switched
        // and then never matched a freshly launched app again.
        var surface = Resolve(context, theme, "colorSurface")
            ?? Resolve(context, theme, "colorSurfaceContainer");

        if (surface is { } background)
        {
            var colour = new Android.Graphics.Color(background);

            bottomNav.SetBackgroundColor(colour);

            // The gesture-navigation strip below the bar shows the window's own background, and
            // that was resolved from the theme at startup exactly like the bar's colours were.
            // Left alone it puts a dark band under a light bar.
            //
            // The window background, not setNavigationBarColor: that setter is a no-op from
            // Android 15 for apps drawing edge-to-edge, which this one does — nothing is painted
            // over the strip any more, so what shows there is whatever is behind it.
            if (Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window is { } window)
                window.SetBackgroundDrawable(new Android.Graphics.Drawables.ColorDrawable(colour));
        }

        if (Resolve(context, theme, "colorOnSurface") is { } selected
            && Resolve(context, theme, "colorOnSurfaceVariant") is { } unselected)
        {
            var states = new[]
            {
                new[] { Android.Resource.Attribute.StateChecked },
                new[] { -Android.Resource.Attribute.StateChecked },
            };

            var stateList = new Android.Content.Res.ColorStateList(states, [selected, unselected]);

            bottomNav.ItemIconTintList = stateList;
            bottomNav.ItemTextColor = stateList;
        }
    }

    /// <summary>
    /// Looks a theme attribute up by name. The Material binding does not surface its
    /// <c>Resource.Attribute</c> constants, and a name lookup resolves against whatever theme
    /// the app actually uses rather than against a constant that may not exist in it.
    /// </summary>
    private static int? Resolve(Android.Content.Context context, Android.Content.Res.Resources.Theme theme, string attribute)
    {
        var id = context.Resources?.GetIdentifier(attribute, "attr", context.PackageName) ?? 0;

        if (id == 0)
            return null;

        var value = new Android.Util.TypedValue();

        return theme.ResolveAttribute(id, value, true) ? value.Data : null;
    }

    partial void PlatformApplyBadge(int index, string? text)
    {
        if (_bottomNav?.Menu is not { } menu || index >= menu.Size())
            return;

        var itemId = menu.GetItem(index)!.ItemId;

        if (text is null)
        {
            _bottomNav.RemoveBadge(itemId);
            return;
        }

        var badge = _bottomNav.GetOrCreateBadge(itemId);

        // An empty string renders the bare Material dot badge.
        if (text.Length == 0)
            badge.ClearText();
        else
            badge.Text = text;

        if (_options.Tabs.Style?.BadgeBackground is { } badgeBackground)
            badge.BackgroundColor = badgeBackground.ToPlatform().ToArgb();

        if (_options.Tabs.Style?.BadgeText is { } badgeText)
            badge.BadgeTextColor = badgeText.ToPlatform().ToArgb();
    }

    private void OnItemReselected(object? sender, Google.Android.Material.Navigation.NavigationBarView.ItemReselectedEventArgs e)
    {
        if (_bottomNav?.Menu is not { } menu)
            return;

        for (var i = 0; i < menu.Size(); i++)
        {
            if (menu.GetItem(i)!.ItemId == e.Item.ItemId)
            {
                OnTabReselected(i);
                return;
            }
        }
    }

    private void ApplyStyle(BottomNavigationView bottomNav)
    {
        if (_options.Tabs.Style is not { } style)
            return;

        if (style is { Selected: { } selected, Unselected: { } unselected })
        {
            var states = new[]
            {
                new[] { Android.Resource.Attribute.StateChecked },
                new[] { -Android.Resource.Attribute.StateChecked },
            };
            var colors = new[] { selected.ToPlatform().ToArgb(), unselected.ToPlatform().ToArgb() };
            var stateList = new Android.Content.Res.ColorStateList(states, colors);

            bottomNav.ItemIconTintList = stateList;
            bottomNav.ItemTextColor = stateList;
        }
        else if (style.Selected is { } selectedOnly)
        {
            bottomNav.ItemActiveIndicatorColor = Android.Content.Res.ColorStateList.ValueOf(
                selectedOnly.ToPlatform());
        }

        if (style.BarBackground is { } background)
            bottomNav.SetBackgroundColor(background.ToPlatform());
    }

    /// <summary>
    /// Wires edge-to-edge inset management for every tab page and replaces the window's bottom
    /// inset with the native tab bar's height — inside the tab host it is the bar, not the
    /// system navigation bar, that content has to clear.
    /// </summary>
    internal void InitializeEdgeToEdgeInsets(SystemInsetsProvider insetsProvider)
    {
        foreach (var slot in _slots)
        {
            // Start at zero rather than the window inset: the system navigation bar sits
            // behind the tab bar, so reporting it would pad content by the wrong amount until
            // the bar has been measured.
            slot.Insets.SetBottomOverride(0);
            slot.Page.InitializeEdgeToEdgeInsets(insetsProvider);
        }

        ApplyTabBarInset();
    }

    private static BottomNavigationView? FindBottomNavigationView(ViewGroup root)
    {
        for (var i = 0; i < root.ChildCount; i++)
        {
            switch (root.GetChildAt(i))
            {
                case BottomNavigationView bottomNav:
                    return bottomNav;
                case ViewGroup group when FindBottomNavigationView(group) is { } nested:
                    return nested;
            }
        }

        return null;
    }

    private partial bool TryGetTabItemFrame(int index, out Rect frame)
    {
        frame = default;
        if (_bottomNav is not { IsAttachedToWindow: true } bar || bar.Menu is not { } menu || index >= menu.Size()
            || menu.GetItem(index) is not { } menuItem || bar.FindViewById(menuItem.ItemId) is not { Width: > 0 } item)
        {
            return false;
        }

        frame = SpineTargets.ToWindow(item, 0, 0, item.Width, item.Height);
        return true;
    }
}
