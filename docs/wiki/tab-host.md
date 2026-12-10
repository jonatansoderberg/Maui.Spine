# Tab host — bottom tab navigation

Spine's tab host gives an app N root-level bottom tabs, each owning its **own navigation stack** with preserved state when switching. The tab bar is **native platform chrome**: `UITabBarController` on iOS and Mac Catalyst (the floating Liquid Glass bar on iOS 26) and Material `BottomNavigationView` on Android — it looks, animates, and ages exactly like the platform's own apps. Inside each tab, navigation is regular Spine: regions, header bar, typed navigation, back-swipe, transitions.

<p align="center">
  <img src="images/tab-host.png" width="280" alt="Three tabs in the native floating tab bar on iOS 26, with a Spine header bar and page action above">
</p>
<p align="center"><sub>An app built on Spine: three [NavigableTab] pages in UITabBarController's Liquid Glass bar, each tab with its own Spine stack</sub></p>

For sections inside one page (Class / Club / Me), use [`TopTabs`](segmented-control.md#toptabs): a segmented control over lazily created content, with no navigation stack of its own.

## Platforms

| Platform | Tab bar | Badges |
|---|---|---|
| iOS 26+ | ✅ `UITabBarController` — floating Liquid Glass bar | ✅ `UITabBarItem.BadgeValue` |
| iOS < 26 | ✅ `UITabBarController` — classic translucent bar | ✅ |
| Android | ✅ Material `BottomNavigationView` (bottom placement) | ✅ `BadgeDrawable` |
| Mac Catalyst | ✅ Native Catalyst tab bar | ✅ |
| Windows | ⚠️ MAUI `TabbedPage` top tabs — functional, unpolished in v1 | ❌ no-op |

## Declaring tabs — `[NavigableTab]`

`NavigableTab` is the third navigable kind, alongside `[NavigableRegion]` and `[NavigableSheet]`: **a region page that additionally roots a tab**. There is no registration call — declaring the attribute *is* the registration. When the assembly scan finds one or more `[NavigableTab]` pages, Spine hosts the app in the native tab host automatically; with none, behavior is exactly the classic single-region app.

```csharp
[NavigableTab(Title = "Hem", Icon = "tab_home.svg", Order = 0)]
public partial class HomePage { public HomePage() => InitializeComponent(); }

[NavigableTab(Title = "Live", Icon = "tab_live.svg", Order = 2)]
public partial class LivePage { public LivePage() => InitializeComponent(); }
```

The attribute's own properties are under [Attribute properties](#attribute-properties). `[NavigableTab]` also carries the full region surface (`SafeAreaEdges`, `IsTitleBarVisible`, `IsHeaderBarVisible`, `TitlePlacement`, …). Inside its own stack a tab root is indistinguishable from a `[NavigableRegion]` page.

Startup validation fails fast on: duplicate `Order` values, more than 5 tabs (iOS would demote extras into a "More" item; Android guidelines cap at 5), and an app root page that is not a tab when tabs exist.

### The initial tab

The `x:TypeArguments` of your `SpineApplication` stays the single source of truth for what the app opens on — it must be one of the `[NavigableTab]` pages and decides the initially selected tab:

```xml
<SpineApplication x:TypeArguments="HomePage" ... />
```

### Defaults

`options.TabDefaults` joins `RegionDefaults`/`SheetDefaults` for values not set per-attribute. Host-level knobs live on `options.Tabs`:

```csharp
.UseSpine(options =>
{
    options.Tabs.RootBackBehavior = TabRootBackBehavior.SwitchToFirstTab; // Android back at a tab root (default)
    options.Tabs.MinimizeOnScroll = true;   // iOS 26: bar minimizes while scrolling down
    options.Tabs.Style = null;              // null = untouched native look (recommended)
})
```

`options.Haptics.TabSwitch = Haptic.Selection` plays a haptic when the user switches tabs; a switch from navigation code stays silent. Off by default, like the native bars. See [Haptics](haptics.md#tabs-and-sheets).

## Navigation semantics

The attribute kind decides the verb: region pages **push**, sheet pages **present**, tab pages **switch**.

| Situation | Behavior |
|---|---|
| `NavigateToAsync<TPage>()`, `TPage` is `[NavigableRegion]` | Pushes onto the **active tab's** stack. |
| `NavigateToAsync<TPage>()`, `TPage` is `[NavigableTab]` | Switches to that tab. Stack state of every tab is preserved. A tab page can never be pushed. |
| `SwitchToTabAsync<TPage>()` | Explicit, intention-revealing tab switch. Runtime-validated to target a `[NavigableTab]` page. |
| `SwitchToTabAsync(Type)` | The same for a tab known only at run time, such as one read from `ActiveTab`. Guards run as for any tab switch. |
| `SwitchToTabAsync<TPage, TParam>(param)` | Switches to the tab and hands its root page's view model the parameter (`OnNavigationParameterAsync`), also when the tab is already shown. See [Opening another tab with something to show](#opening-another-tab-with-something-to-show). |
| `ReturnToTabAsync()` / `CanReturnToTab` | Back to the tab that the last switch made in code left, with its stack as it was. |
| `ActiveTab` | The root page type of the tab shown now, or `null` without a tab host. |
| Re-selecting the active tab in the bar | Pops that tab's stack to root (iOS convention). Already at root → `OnTabReselectedAsync()` is raised on the root's ViewModel for scroll-to-top handling. |
| `BackAsync()` / header back / back-swipe | Pops the active tab's stack only. |
| Android system back at a tab root | `TabRootBackBehavior.SwitchToFirstTab` (default) or `LeaveApp`. |
| Bottom sheet open | The sheet is a native presentation and covers the tab bar, per platform convention. Navigation routes to the sheet region exactly as without tabs. |
| `SetRootAsync<TPage>()`, `TPage` is `[NavigableTab]` | Switches to the tab and resets its stack. |
| `SetRootAsync<TPage>()`, `TPage` is a non-tab page | Replaces the whole tab host with a plain root region (logout → login), and a later tab-rooted `SetRootAsync` swaps the tab host back in. |

Tabs are **realized lazily**: a tab's region and root page are created on first selection, then kept alive — instant switching with preserved scroll positions, no startup cost for unvisited tabs.

### Opening another tab with something to show

A page in one tab often wants another tab to show something: a race's page that shows the race on the map tab, a list row that opens the calendar tab on its day. Switch with a parameter, and the tab's root page gets it the way a pushed page does ([Navigation parameters](navigation-parameters.md)):

```csharp
// From anywhere, in any tab:
await _navigation.SwitchToTabAsync<MapPage, MapTarget>(new MapTarget(race.Id));

// MapPage is [NavigableTab] and INavigableWithParameter<MapTarget>; its view model:
public Task OnNavigationParameterAsync(MapTarget target) => ShowAsync(target);
```

The parameter arrives after the switch, also when the map tab is already the one shown, and each time it is sent: the tab's root page lives on between switches, so treat the parameter as "show this now", not as the page's one start value.

Spine remembers the tab the switch left, so the page that was switched to can offer a way back without being handed one:

```csharp
// In the map tab's view model
public override Task OnAppearingAsync(NavigationDirection navigationDirection)
{
    BackToRace.IsVisible = _navigation.CanReturnToTab;
    return base.OnAppearingAsync(navigationDirection);
}

[RelayCommand]
private Task Return() => _navigation.ReturnToTabAsync();
```

- The way back is to the tab left by the **last switch made in code**: `SwitchToTabAsync` in any form, or `NavigateToAsync` to a tab page. The tab comes back with its stack as it was, so the race's page is still there.
- It holds **while the tab that was switched to is shown**, and **once**. When the user picks another tab in the bar, `CanReturnToTab` is `false` there; back in the tab that was switched to, it is `true` again until it is used or code switches somewhere else.
- `ReturnToTabAsync` returns `false` when there is no way back or a guard refuses the switch.
- A switch to the tab already shown changes nothing about the way back.

### Lifecycle

Tab roots receive `OnAppearingAsync`/`OnDisappearingAsync` on tab switches, not only on push/pop — start live polling when a tab appears, stop when it disappears. `OnTabReselectedAsync()` fires when the already-active tab is re-selected at root. When the app comes back to the foreground, `OnResumedAsync()` goes to the selected tab's current page only; the other tabs get `OnAppearingAsync` when they are selected.

### Hiding the tab bar on a pushed page

A page that is a place of its own rather than part of the tab, such as Settings, can take the tab bar away while it shows, as UIKit's `hidesBottomBarWhenPushed`:

```csharp
[NavigableRegion(Title = "Inställningar", HidesTabBar = true)]
public partial class SettingsPage { public SettingsPage() => InitializeComponent(); }
```

The bar slides out as the page is pushed and back as it is popped or swiped away; a page pushed on top of it that also hides the bar keeps it away. The page's bottom inset is then the window's own (the home indicator, the gesture bar), so its last row ends 24 points above that and not above a bar that is not there. `options.RegionDefaults.HidesTabBar` sets it for every region page. Outside the tab host it does nothing.

## Badges

`ITabBadgeService` is injectable anywhere and renders through the native badge APIs:

```csharp
public sealed class LiveMonitor(ITabBadgeService badges)
{
    public void OnLiveStarted() => badges.SetBadge<LivePage>("");   // "" = dot
    public void OnUnread(int n)  => badges.SetBadge<EventsPage>(n.ToString());
    public void Clear()          => badges.SetBadge<LivePage>(null); // null clears
}
```

Badge state is stored per tab page type, so badges set before the tab host exists (or for a not-yet-realized tab) apply when the bar materializes. Setting a badge on a non-tab page throws.

## Theming

The default is the **untouched native look** — Liquid Glass on iOS 26, Material (including dynamic color / dark mode) on Android — and that is the recommended configuration. `SpineTabBarStyle` offers opt-in overrides:

```csharp
options.Tabs.Style = new SpineTabBarStyle
{
    SelectedColor = Color.FromArgb("#E8590C"),
    UnselectedColor = Colors.Gray,
    BadgeBackgroundColor = Colors.Red,
};
```

Only non-`null` properties are applied. Setting `BarBackgroundColor` on iOS 26 replaces the Liquid Glass material with a flat color — leave it `null` unless that is the intent.

Each colour has a `…Key` twin (`SelectedColorKey`, `UnselectedColorKey`, `BadgeBackgroundColorKey`, `BadgeTextColorKey`, `BarBackgroundColorKey`) naming a `Color` in the application resources. A key is read when the bar is styled and again after every theme change, so a token that differs between light and dark follows the switch; a key that resolves wins over the fixed colour. See [Theming](theming.md).

On Android the bar follows a light/dark switch while the app is running. MAUI declares
`ConfigChanges.UiMode` on the activity, so Android does not recreate it and Material would keep the
colors it resolved at inflation; the host re-reads them from the theme when the system switches, with
the properties above applied on top ([#22](https://github.com/jonatansoderberg/Maui.Spine/issues/22)).

## Safe areas inside the tab host

Spine's explicit safe-area contract extends into tabs: the **bottom inset a tab page sees includes the native tab bar**.

- `PageEdges.All` (default): content is padded above the bar — nothing to do. A page whose scroll view reaches its bottom edge scrolls under the bar by itself, its last row 24 points clear of it ([Scrolling under a bar](regions.md#scrolling-under-a-bar)).
- Excluding `Bottom`: content renders behind the bar. A scrolling page needs nothing: it runs under the bar by default (`ScrollUnderBottomBar`), also when `TabDefaults.SafeAreaEdges` leaves only `Bottom` out; a page that sets any other edges itself turns that default off. Exclude `Bottom` yourself only for content that is not a scroll view and should draw behind the bar, and offset it via `SafeAreaInsets` exactly as for system bars.
- With the on-screen keyboard up, the tab's content ends above the keyboard, which covers the tab bar; see [The on-screen keyboard](regions.md#the-on-screen-keyboard). On Android, where the window shrinks above the keyboard, Spine hides the Material bar while the keyboard is up and fades it back when it goes, so the bar does not ride on the keys.

On Android the opaque Material bar owns the bottom edge and content lays out above it; the same page code works unchanged.

## Background

`SpineTabbedHostPage : TabbedPage` becomes the window root when tabs are discovered — MAUI's `TabbedPage` maps to `UITabBarController`/`BottomNavigationView` without imposing any navigation model. Each tab is a thin `SpineTabPage : ContentPage` hosting a full Spine `NavigationRegion`; all pushes are Spine-virtualized inside the page, so the native side only ever sees N static children and a bar. Shell is deliberately not used: Shell owns routing, page creation, and lifetimes — the machinery Spine replaces.

Reselection is observed natively (`ShouldSelectViewController` on the controller's delegate, `ItemReselected` on the Material bar), and badges/appearance are applied directly to the native controls. See `docs/proposals/spine-tab-host.md` for the design history.

## Reference

### Attribute properties

| Property | Meaning |
|---|---|
| `Title` | Header-bar title, and the tab label unless `TabTitle` is set. The text itself, or its key in the string store (see [Strings](strings.md#titles-in-attributes)). |
| `TabTitle` | Bar label when it should differ from the header-bar title. The text or its key, as `Title`. |
| `Icon` | Short SVG name (embedded resource, resolved like all Spine SVGs). Monochrome/template-style — the native bar tints selected/unselected states itself. Omit for a text-only tab. |
| `Order` | Bar position. Effectively required: assembly scan order is nondeterministic, and two tabs left at the default `0` fail startup validation as duplicates. |
| `Lifetime` | Defaults to `Singleton` (a tab's stack lives as long as the app), unlike the `Transient` region default. |

## Sample

[The reference app](reference-app.md#tabs) shows two root pages as tabs, next to the same pages without tabs.
