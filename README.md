<p align="center"><img src="assets/spine-logo.png" width="160" alt="Spine"></p>

# Plugin.Maui.Spine

**Plugin.Maui.Spine** is a navigation framework for .NET MAUI that replaces Shell with a clean, code-first model built around stack-based region navigation and native bottom sheets. Pages are auto-discovered via attribute scanning — no route tables, no manual DI registration — and every navigation call is a single, strongly-typed async method.

---

## Why Spine?

| Problem with Shell | Spine's answer |
|---|---|
| Route strings are stringly-typed and easy to break | Generic `NavigateToAsync<TPage>()` — compile-time safety |
| Passing parameters requires URI encoding | `NavigateToAsync<TPage, TParam>(param)` — typed, no boxing |
| Returning data from a page is not supported natively | `NavigateToWithResultAsync<TPage, TResult>()` — awaitable result pattern |
| Shell navigation style is fixed | Pluggable `ISpineTransitions` — swap animations without touching pages |
| Bottom sheets require platform code | Declarative `[NavigableSheet]` attribute with detents, overlays, and dismiss guards |
| No shortcut / tray icon integration | Built-in shortcut pipeline for dock, jump list, and system tray |

---

## Key features

- **Region navigation** — push/pop full-screen pages with animated transitions and an interactive back-swipe gesture on mobile
- **Bottom sheets** — modal sheets with configurable snap points (detents), background overlays, nested navigation stacks, and dismiss guards
- **Typed navigation parameters** — pass strongly-typed data to any page before it appears
- **Typed navigation results** — await a page and receive a typed result when it closes
- **Header bar & page actions** — built-in header bar with back button, title, and pluggable action buttons (text or SVG icon)
- **Liquid Glass buttons** — `Glass.Style` turns any `Button` or `ImageButton` into glass on iOS 26; the header bar's own buttons are glass by default
- **Haptics** — success, warning, error, selection and impacts from the platform's own generators, on a tap, a header action, a tab switch or a sheet detent
- **App shortcuts** — the app-icon menu on iOS and Android, the jump list and the tray menu, with icons from SVG, through a single handler interface
- **Windows desktop support** — window size, position persistence, tray icon, single-instance enforcement, and custom title bar
- **Platform-aware defaults** — mobile defaults differ from desktop defaults out of the box; override per-page or globally
- **Zero route registration** — Spine scans your assembly for `[NavigableRegion]` and `[NavigableSheet]` attributes at startup

---

## In pictures

<p align="center">
  <img src="docs/wiki/images/hero-collection-view-expanded.png" width="160" alt="HeroCollectionView with an expanded header">
  <img src="docs/wiki/images/sheet-detents-medium.png" width="160" alt="A bottom sheet at its medium detent">
  <img src="docs/wiki/images/glass-buttons.png" width="160" alt="Liquid Glass buttons on iOS 26">
  <img src="docs/wiki/images/live-activity-lock-screen.png" width="160" alt="A Live Activity on the lock screen">
  <img src="docs/wiki/images/widget-gallery-medium.png" width="160" alt="A home-screen widget built from C#">
</p>
<p align="center"><sub>The Showcase on iOS: a hero header, a sheet, Liquid Glass, a Live Activity and a widget. More on each wiki page.</sub></p>

---

## Platforms

| Platform | Status |
|---|---|
| Android | ✅ Supported |
| iOS | ✅ Supported |
| Mac Catalyst | ✅ Supported, exercised less than iOS |
| Windows (WinUI 3) | ✅ Supported |

---

## Packages

One version for every package, all on [nuget.org](https://www.nuget.org/packages?q=Plugin.Maui.Spine). Install what the app needs; see [Packages](docs/wiki/packages.md) for the dependency graph and [Releasing](docs/wiki/releasing.md) for how a version is published.

<!-- generated:packages by ci/package-tables.py from the project files and ci/packages.json; do not edit by hand -->

| Group | Package | What it is |
|---|---|---|
| Core | `Plugin.Maui.Spine` | Navigation, sheets, tab host, header bar, glass buttons, shortcuts, Windows windowing |
| Core | `Plugin.Maui.Spine.Core` | What the controls share, without navigation: theme tracking, the accent, style options, Reduce Motion (a dependency of the main package; all that Calendar, Charts, Markdown, Shimmer, MeshBackground and AnimatedLabel need) |
| Core | `Plugin.Maui.Spine.Svg` | Embedded SVG image sources and icon services (a dependency of the main package) |
| Core | `Plugin.Maui.Spine.Svg.Icons` | 261 ready-made SVG icons, resolved by file name once referenced |
| Core | `Plugin.Maui.Spine.Versioning` | The app's version set by the build, `major.yyMMdd.revision` and a build id, and `SpineAppInfo` to show it; needs no other Spine package |
| Controls | `Plugin.Maui.Spine.Controls.HeroCollectionView` | `CollectionView` with a collapsing hero header |
| Controls | `Plugin.Maui.Spine.Controls.AnimatedLabel` | Marquee and fade label on SkiaSharp |
| Controls | `Plugin.Maui.Spine.Controls.Calendar` | Month calendar with swipe navigation, year and decade pickers, week numbers and days marked from your own source |
| Controls | `Plugin.Maui.Spine.Controls.DataGrid` | Responsive row grid: named layouts, sorting, grouping, swipe actions, load more |
| Controls | `Plugin.Maui.Spine.Controls.Charts` | `RingChart`, `BarChart`, `ColumnChart` and `LineChart` for dashboards, and `ChartScroller` to scroll a chart back through its history |
| Controls | `Plugin.Maui.Spine.Controls.Shimmer` | Skeleton loading: a shimmer over placeholders, `Skeleton.IsActive` on real layouts |
| Controls | `Plugin.Maui.Spine.Controls.MeshBackground` | `MeshBackground`: mesh gradients (accent, Aurora, Sunset or your own colours) that drift slowly behind glass |
| Controls | `Plugin.Maui.Spine.Controls.Chat` | Experimental. `ChatView` and `ChatComposer`: a conversation with any `IChatClient`, answers streamed as markdown that follow the end, Stop, suggestions, tool cards |
| Controls | `Plugin.Maui.Spine.Controls.Markdown` | `MarkdownView`: markdown on native views (lists, code with Copy, quotes, tables, images), themed; a streamed answer rebuilds only its last block |
| Controls | `Plugin.Maui.Spine.Controls.Avatar.Core` | The core of avatars with no MAUI: the `.spineavatar` format, the scheduler, the driver contract and the canonical visemes (a dependency of `.Controls.Avatar`) |
| Controls | `Plugin.Maui.Spine.Controls.Avatar` | `AvatarView`: animated characters and ambient visuals from `.spineavatar` files, driven by state, text or speech; built-in `bars` and `ring` that show sound in and out |
| Controls | `Plugin.Maui.Spine.Controls.Avatar.Voice` | Experimental. `VoiceAvatarDriver`: an `AvatarView` that follows a realtime voice conversation (brings `.Controls.Avatar` and `.Voice`) |
| Controls | `Plugin.Maui.Spine.Controls.Highlight` | `Highlight.Kind` on any view: a moving rim while a model works, rings that say tap here, a sweep, a running light or a breathing halo; once per install with a key |
| Controls | `Plugin.Maui.Spine.Controls.Rows` | `SpineRow`: settings and key/value rows with icon, detail, value, accessory and chevron; `SpineEntryRow`: text-field rows with a show-password button; `SpineSliderRow`: slider rows laid out per platform; `SpineSection` from a list with `ItemsSource` |
| Controls | `Plugin.Maui.Spine.Settings` | The parts every settings page has: `ThemeRow` (System, Light, Dark), `LanguageRow` ("Same as the system" first), `AboutSection` (the About row, the app's own rows, the Version row) and `AboutSheet` (the app's `about.md` as markdown) ([The settings package](docs/wiki/settings-package.md)) |
| Controls | `Plugin.Maui.Spine.Barcodes` | QR, Data Matrix, Aztec, PDF417 and linear codes as a matrix, SVG or `BarcodeView`, with fixed sizes such as 12 × 12 |
| Controls | `Plugin.Maui.Spine.Scanner.Core` | The camera view behind it, `BarcodeScannerView`, without the main package (a dependency of `.Scanner`) |
| Controls | `Plugin.Maui.Spine.Scanner` | Camera barcode scanning in a Spine app: a scan sheet and `IBarcodeScanner`, including codes shown by a grid of lamps |
| Controls | `Plugin.Maui.Spine.Images` | Remote images that keep a list light: memory and disk cache, decoding at the view's size off the main thread, prefetching, BlurHash placeholders |
| Outside the window | `Plugin.Maui.Spine.Widgets` | Home-screen widgets and Live Activities from C# |
| Outside the window | `Plugin.Maui.Spine.PushNotifications` | Push and local notifications |
| Outside the window | `Plugin.Maui.Spine.BackgroundTasks` | `[BackgroundTask]` classes run by BGTaskScheduler and JobScheduler while the app is closed |
| Security | `Plugin.Maui.Spine.Authentication` | Sign-in against the app's own server: Sign in with Apple's sheet, email and password in a ready-made sheet, any OpenID Connect provider in the system browser, `[RequiresSignIn]` on a page or a command, refresh tokens in secure storage, an `HttpClient` handler |
| Security | `Plugin.Maui.Spine.Authentication.Google` | Sign in with Google: Credential Manager's sheet on Android, the server's broker in the browser elsewhere |
| Security | `Plugin.Maui.Spine.Authentication.Microsoft` | Sign in with Microsoft through MSAL and the broker (Authenticator, Company Portal, WAM), via the Spine server or straight to an Entra-protected API |
| Security | `Plugin.Maui.Spine.Authentication.Passkeys` | Passkeys through the platform's own sheet: sign-in, sign-up, "Add a passkey" and AutoFill; iOS, Mac Catalyst and Windows |
| Security | `Plugin.Maui.Spine.Biometrics.Core` | The biometric prompt alone (`IBiometricAuth`), for an app without the main package |
| Security | `Plugin.Maui.Spine.Biometrics` | Face ID, Touch ID, fingerprint and Windows Hello; `[RequiresUnlock]` on a page or a command, an app lock and `[PrivacyShield]` |
| Security | `Plugin.Maui.Spine.Purchases` | Subscriptions and one-time purchases: `IAppPurchases` with the app's own purchase and product enums, `[RequiresPurchase]` on a page or a command, the paywall sheet and a test store; the real store comes from an adapter |
| Security | `Plugin.Maui.Spine.Purchases.RevenueCat` | The RevenueCat store for Purchases (`o.UseRevenueCat(…)`) on iOS, Mac Catalyst and Android |
| AI | `Plugin.Maui.Spine.AI.Functions` | Experimental. Functions the model calls, declared once for the app and the server: on the device, on the server or either in an order, with the caller's context hidden from the model, every call logged |
| AI | `Plugin.Maui.Spine.AI` | Experimental. One `IChatClient` per named feature: on the device first (Apple Intelligence), then the app's server, streamed; no keys in the app; off, budget and rate limits in one shape; the app's functions for on-device models and server features; generated images from the server on any `Image` |
| AI | `Plugin.Maui.Spine.Speech` | Text-to-speech with the installed voices and their quality, and each word as the voice reaches it |
| AI | `Plugin.Maui.Spine.Voice` | Experimental. Spoken conversations with a realtime model on the app's server (`IVoiceSession`: barge-in, transcript for `ChatView`, functions in the app or on the server, no key in the app) on an audio engine with the platform's echo cancellation, levels and 24 bands each way (iOS and Mac Catalyst first) |
| Server | `Plugin.Maui.Spine.Common` | Contracts shared by app and server, and the string store; no MAUI |
| Server | `Plugin.Maui.Spine.Server` | The push backend for ASP.NET Core and Azure Functions |
| Server | `Plugin.Maui.Spine.Server.Authentication` | Sign-in on the server: Apple, Google, Microsoft and OpenID Connect ID tokens checked, email and password with codes and lockout, the app's own access tokens and rotating refresh tokens, account deletion that revokes Apple's tokens |
| Server | `Plugin.Maui.Spine.Server.Purchases` | The purchases ledger per caller: free credits, consumables from RevenueCat's webhook, spends once per reference, and `IPurchaseLedger` for the app's endpoints; in memory or Azure Tables |
| Server | `Plugin.Maui.Spine.Server.AI` | Experimental. AI on the server: named features with the provider in configuration, every token priced, budgets and per-user limits, functions with the signed-in user's context, endpoints for ASP.NET Core and Azure Functions |
| Server | `Plugin.Maui.Spine.Server.AI.Assets` | Experimental with messaging. Generated images made once and served from blob storage: a lookup that orders what is missing, a queue handler that generates, checks and archives under a versioned path, failures visible to the app |
| Server | `Plugin.Maui.Spine.Server.Messaging` | Experimental. Queues on the server: typed messages with routing, priority, scheduling, retries and failed messages, large payloads through blob storage, cleanup; handled in Azure Functions or a hosted pump |
| Server | `Plugin.Maui.Spine.Server.Messaging.AzureStorage` | Experimental. Storage Queues as the transport, and blob storage for every transport's payloads and failed messages |
| Server | `Plugin.Maui.Spine.Server.Messaging.ServiceBus` | Experimental. Azure Service Bus as the transport: one topic, correlation filters, native scheduling |
| Server | `Plugin.Maui.Spine.Server.AzureFunctions` | The endpoints of the server packages (push, sign-in, purchases, AI) as Azure Functions on fixed routes: a Functions backend references it and writes no route functions ([Azure Functions](docs/wiki/server-azure-functions.md)) |
| Tool | `Plugin.Maui.Spine.Avatar.Tool` | The `spine-avatar` .NET tool: inspect, validate and pack `.spineavatar` files |
| Tool | `Plugin.Maui.Spine.Symbols.Tool` | The `spine-symbols` .NET tool: an app's own SVG as the icon of a Control Center control on iOS |
| Tool | `Plugin.Maui.Spine.Templates` | `dotnet new spine-app` and `dotnet new spine-page`: a small app and the three files of a page |

<!-- /generated:packages -->

---

## Quick start

A new app from the template, with a list, a detail page, a form in a sheet and a settings page to start from:

```bash
dotnet new install Plugin.Maui.Spine.Templates
```

```bash
dotnet new spine-app -n MyApp
```

`--tabs` puts the list and the settings in the tab bar; `dotnet new spine-page -n OrdersPage` adds a page to an app. The pages are described file by file in [The reference app](docs/wiki/reference-app.md).

To add Spine to an app that already exists:

### 1. Install

```bash
dotnet add package Plugin.Maui.Spine
```

### 2. Register in `MauiProgram.cs`

```csharp
builder
    .UseMauiApp<App>()
    .UseSpine(options =>
    {
        options.AddAssembly(typeof(MauiProgram).Assembly);
        options.AppTitle = "My App";
    });
```

### 3. Wire up the application

```xml
<!-- App.xaml -->
<SpineApplication
    xmlns="http://schemas.microsoft.com/dotnet/maui/global"
    xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
    x:TypeArguments="MainPage"
    x:Class="MyApp.App" />
```

### 4. Create a page (three-file pattern)

```csharp
// Pages/MainPage.cs
[NavigableRegion(Title = "Home")]
public partial class MainPage { public MainPage() => InitializeComponent(); }
```

```xml
<!-- Pages/MainPage.View.xaml -->
<SpinePage
    xmlns="http://schemas.microsoft.com/dotnet/maui/global"
    xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
    x:Class="MyApp.Pages.MainPage"
    x:TypeArguments="MainPageViewModel"
    x:DataType="MainPageViewModel">

    <VerticalStackLayout Padding="{x:Static HeaderBarConstants.PagePadding}">
        <Button Text="Open Settings" Command="{Binding OpenSettingsCommand}" />
        <Button Text="Show Sheet"    Command="{Binding ShowSheetCommand}" />
    </VerticalStackLayout>

</SpinePage>
```

```csharp
// Pages/MainPage.ViewModel.cs
public partial class MainPageViewModel(INavigationService _navigation) : ViewModelBase
{
    [RelayCommand] private async Task OpenSettings() => await _navigation.NavigateToAsync<SettingsPage>();
    [RelayCommand] private async Task ShowSheet()    => await _navigation.NavigateToAsync<MySheetPage>();
}
```

### 5. Declare a bottom sheet

```csharp
[NavigableSheet(
    Title = "Options",
    BackgroundPageOverlay = BackgroundPageOverlay.Dimmed,
    AllowedDetents = [SheetDetent.Medium, SheetDetent.FullScreen])]
public partial class MySheetPage { public MySheetPage() => InitializeComponent(); }
```

---

## Core concepts

| Concept | Description | Guide |
|---|---|---|
| **Navigable** | Interface/attribute that marks a page as discoverable by Spine | [Page Pattern](docs/wiki/page-pattern.md) |
| **Region** | Full-screen stack-navigation page (`[NavigableRegion]`) | [Regions](docs/wiki/regions.md) |
| **Sheet** | Bottom-sheet modal page (`[NavigableSheet]`) | [Sheets](docs/wiki/sheets.md) |
| **Navigation parameters** | Pass typed data into a page | [Navigation Parameters](docs/wiki/navigation-parameters.md) |
| **Navigation results** | Await a typed result from a page | [Navigation Results](docs/wiki/navigation-results.md) |
| **Page actions** | Header bar buttons driven by the ViewModel | [Page Actions](docs/wiki/page-actions.md) |
| **Search** | `[PageSearch]` on a string property: a search field with the header bar, in a row below it or at its trailing end on iPad and Mac, kept in step with the property | [Search](docs/wiki/search.md) |
| **Shortcuts** | OS dock/jump-list/tray menu integration | [Shortcuts](docs/wiki/shortcuts.md) |
| **Searchable items** | The app's content in Spotlight (and as shortcuts on Android); a tapped result opens its page with a typed parameter, also from a cold start | [Searchable items](docs/wiki/searchable-items.md) |
| **Links** | Custom-scheme and app links on every platform from a scheme and hosts named once; one table of routes (`/game/{id:int}`) for them, a notification's route and a widget's link; a link at a cold start waits for the first page | [Links](docs/wiki/links.md) |
| **Menu buttons** | A button or header action that opens the platform's own menu: sections, pickers, submenus, toggles, destructive rows | [Menu buttons](docs/wiki/menus.md) |
| **Context menus** | A long press or right click on any view opens the system's context menu, lifted with its shape on iOS; one shared menu for every row of a list | [Context menus](docs/wiki/menus.md#context-menus) |
| **Code field** | A short code typed into one cell per character, in groups: the numeric keyboard and iOS's one-time code for digits, misread characters read right, a tap to fix one, and cells that pulse, light up or shake as the code is checked | [Code field](docs/wiki/code-field.md) |
| **Segmented control and top tabs** | The platform's own segmented control with text or SVG icons, and `TopTabs` that build each tab's content when it is first picked and keep it | [Segmented control](docs/wiki/segmented-control.md) |
| **Action sheets** | `ShowActionsAsync` from a view model: the platform's action sheet with icons and destructive rows, the picked row as the result, a popover at the button on iPad | [Action sheets](docs/wiki/menus.md#action-sheets) |
| **Alerts and prompts** | `ShowAlertAsync`, `ShowConfirmAsync` and `ShowPromptAsync` from a view model: the platform's alert with Spine's localised buttons, a destructive confirming button, one line of text as the result | [Alerts, confirmations and prompts](docs/wiki/menus.md#alerts-confirmations-and-prompts) |
| **Windows options** | Window chrome, tray, single-instance | [Windows Options](docs/wiki/windows-options.md) |
| **macOS options** | Translucent window, menu bar, Mac pitfalls | [macOS Options](docs/wiki/macos-options.md) |
| **Custom transitions** | Replace the built-in slide animation | [Custom Transitions](docs/wiki/custom-transitions.md) |
| **Shared elements and zoom** | One `Transition.Tag` on each page: a view flies from one page to the next and back, or the page grows out of the view it opens from and shrinks back into it under the finger | [Shared Elements and Zoom](docs/wiki/transitions.md) |
| **Lightbox** | `[NavigableLightbox]` and a `Lightbox`: photos full screen on black that open out of their thumbnail, page sideways, pinch and double-tap zoom, drag down to close into the thumbnail, Share and Save | [Lightbox](docs/wiki/lightbox.md) |
| **Widgets** | Home-screen widgets, Live Activities, Control Center controls and Quick Settings tiles built from C# | [Widgets](docs/wiki/widgets.md) |
| **Background tasks** | `[BackgroundTask]` classes the system runs while the app is closed, with their status, a run on request or from a push, and the widgets rebuilt after them | [Background tasks](docs/wiki/background-tasks.md) |
| **Glass buttons** | `Button`/`ImageButton` as Liquid Glass on iOS 26, normal buttons elsewhere | [Glass buttons](docs/wiki/glass-buttons.md) |
| **Materials** | Glass, blur, tinted and solid surfaces for any `Border`: system materials on iOS, a real blur on Android 12+, acrylic on Windows | [Materials](docs/wiki/materials.md) |
| **Motion** | `Motion.Depth` moves a view as the device tilts: layers at different depths give parallax, and a light inside a material panel sweeps over it | [Motion](docs/wiki/motion.md) |
| **Haptics** | Success, warning, error, selection and impacts from the platform's own generators, on a tap, a header action, a tab switch or a sheet detent | [Haptics](docs/wiki/haptics.md) |
| **Reorder** | Drag the items of any `CollectionView` to a new place: a long-press or a grip handle, with haptics and screen-reader actions | [Reorder](docs/wiki/reorder.md) |

---

## Documentation

| Guide | Description |
|---|---|
| [Getting Started](docs/wiki/getting-started.md) | Full setup walkthrough from scratch |
| [Three-File Page Pattern](docs/wiki/page-pattern.md) | Code-behind, XAML, and ViewModel explained |
| [The reference app](docs/wiki/reference-app.md) | Pages to copy, each with its three files in full: a fetched list, a detail page, a form in a sheet, a settings page, the tabs variant and a custom transition |
| [Regions](docs/wiki/regions.md) | Stack navigation, lifecycle hooks, back-swipe gesture |
| [Sheets](docs/wiki/sheets.md) | Bottom sheets, detents, overlays, dismiss guards |
| [Tab host](docs/wiki/tab-host.md) | `[NavigableTab]` pages in the native tab bar: badges, reselection, the floating bar on iOS 26 |
| [Navigation Parameters](docs/wiki/navigation-parameters.md) | Pass typed data to a page |
| [Navigation Results](docs/wiki/navigation-results.md) | Await a typed result from a page |
| [Page Actions](docs/wiki/page-actions.md) | Header bar buttons (text and SVG icons) |
| [Search](docs/wiki/search.md) | `[PageSearch]` and `PageSearch`: the field with the header bar, its placement per platform, `IsActive` and `IsVisible` from code, the search key's command |
| [Shortcuts](docs/wiki/shortcuts.md) | App shortcuts and tray menu |
| [Searchable items](docs/wiki/searchable-items.md) | Spotlight and searchable items that open a page |
| [Links](docs/wiki/links.md) | `SpineLinkScheme`, `SpineLinkHost`, `options.Links`: routes, typed parameters, what the build writes and what the app hosts |
| [Windows Platform Options](docs/wiki/windows-options.md) | Window size, tray, single-instance, title bar |
| [macOS Platform Options](docs/wiki/macos-options.md) | Translucent window, menu bar, and what goes wrong in a Mac app |
| [Spine on a television](docs/wiki/tv-apps.md) | Layout and D-pad navigation for an Android TV app, from one built on Spine |
| [Custom Transitions](docs/wiki/custom-transitions.md) | Replace the default slide animation |
| [Shared Elements and Zoom](docs/wiki/transitions.md) | `Transition.Tag` on a view on each page for a shared element, on the page itself for a zoom; a focus view inside the zooming page; the back-swipe zoom |
| [Lightbox](docs/wiki/lightbox.md) | A full-screen photo viewer page: opening from the thumbnail, paging, zoom, drag down to close, Share, Save and the page's own actions |
| [Widgets and Live Activities](docs/wiki/widgets.md) | Home-screen widgets, Dynamic Island, Control Center and Quick Settings, built from C# |
| [Widget layout files](docs/wiki/widget-layout-files.md) | A widget or Live Activity as a `*.layout.xml` file bound to a model, compiled to `W.*` calls at build time |
| [Code field](docs/wiki/code-field.md) | `CodeField`: cells over one hidden `Entry`, an alphabet and substitutions, a caret by tap, `CompletedCommand`, and `State` for checking, accepted and turned down |
| [Segmented control and top tabs](docs/wiki/segmented-control.md) | `SegmentedControl` on `UISegmentedControl`, Material segmented buttons and `SelectorBar`; `TopTabs` with lazy, kept tab content that the header bar follows |
| [Background tasks](docs/wiki/background-tasks.md) | `[BackgroundTask]` on BGTaskScheduler and JobScheduler: what runs when on each platform, status, requests, `spine.task` from a push, and the widgets' refresh as a task |
| [Push (client)](docs/wiki/push-notifications.md) | Permission, tokens, tags, and the handler that sees every message |
| [Push (server)](docs/wiki/push-notifications-server.md) | The backend half: register, tag expressions, APNs and FCM |
| [Sign-in (app)](docs/wiki/authentication.md) | `o.AddAuthentication`: Sign in with Apple, Google, Microsoft, browser sign-in, the mode without a server, email and password, `[RequiresSignIn]`, tokens and the `HttpClient` handler, the push link |
| [Speech](docs/wiki/speech.md) | `ISpineSpeech`: text read aloud with the platform's voices, each word as the voice reaches it, for a caption or an avatar's mouth |
| [Voice](docs/wiki/voice.md) | `IVoiceSession`: a spoken conversation with a realtime model, barge-in, the transcript, functions on either side; `IVoiceAudio`: the full-duplex engine with echo cancellation, the playback queue and barge-in, `VoiceFrame` levels and bands, and what was measured on an iPhone |
| [AI in the app](docs/wiki/ai-client.md) | `UseSpineAI`: features as keyed `IChatClient`s, the fallback between device and server, the answers in one shape, on-device usage |
| [AI on the server](docs/wiki/ai-server.md) | `AddSpineAI`: named features on Microsoft.Extensions.AI, providers in one line, metering and prices, budgets, rate limits, exposed features streamed as server-sent events, the usage report |
| [Biometrics](docs/wiki/biometrics.md) | `[RequiresUnlock]` on a page or a command, `Unlock.Command`, `IUnlock`, the app lock and `[PrivacyShield]`, on Face ID, Touch ID, fingerprint and Windows Hello |
| [Guards](docs/wiki/guards.md) | An attribute on a page or a command, answered by a guard (`IGuard`) the app registers before the page opens or the command runs: the mechanism behind unlock, sign-in and purchases |
| [Purchases](docs/wiki/purchases.md) | `IAppPurchases`, `[RequiresPurchase]`, the paywall sheet, `PurchasesSection` for a settings page and the test store |
| [Purchases: the stores](docs/wiki/purchases-stores.md) | What to set up in App Store Connect, Google Play and RevenueCat before a real purchase works |
| [Sign-in (server)](docs/wiki/authentication-server.md) | `AddSpineAuthentication`: ID tokens from the platforms' sheets, Spine's own ES256 access tokens and rotating refresh tokens, email and password, account deletion, the push register's user from the token |
| [Generated assets](docs/wiki/ai-assets.md) | `AddSpineAIAssets`: images from a Server.AI feature made once through messaging, the app's prompt and check, versioned blob paths with a cache-buster, failures and cool-down, order limits |
| [Messaging](docs/wiki/messaging.md) | `AddSpineMessaging`: typed queues on Storage Queues or Service Bus, Azure Functions triggers and hosted pumps, routing, priority lanes, scheduling and cancelling, large payloads through blob storage, retries and failed messages, cleanup, Aspire |
| [HeroCollectionView](docs/wiki/hero-collection-view.md) | Collapsing sticky header, adaptive overlay |
| [AnimatedLabel](docs/wiki/animated-label.md) | SkiaSharp marquee label with scroll and fade |
| [Calendar](docs/wiki/calendar.md) | Month calendar: swipe between months, year and decade pickers, ISO week numbers, marked days, theme and culture aware |
| [Charts](docs/wiki/charts.md) | `LineChart`, `RingChart`, `BarChart` and `ColumnChart` for dashboards; `ChartScroller` to scroll a chart back through its history |
| [DataGrid](docs/wiki/data-grid.md) | Row grid on `CollectionView`: Wide/Narrow layouts, sorting, grouping, swipe actions, a row context menu, load more, pull-to-refresh |
| [Loading states](docs/wiki/loading-states.md) | `TaskState` and `StateView`: loading, error with retry, empty and content from one load that lives with the page |
| [Remote and keyboard focus](docs/wiki/key-focus.md) | `KeyFocus`: a ring on any view for a D-pad or a keyboard, first focus and restore, sections kept in view (Android); `OnKey` on the page for its keys (Android, Mac, iPad) |
| [Small helpers](docs/wiki/small-helpers.md) | XAML expressions in place of `Not` and `HasText` converters, `PlatformValue.IsDesktop`, a `Poll` that follows the clock, and `Setting<T>` over the preferences |
| [Shimmer and Skeleton](docs/wiki/shimmer.md) | Skeleton loading that follows the theme and Reduce Motion; `Skeleton.IsActive` turns a real layout into its own skeleton |
| [Highlight](docs/wiki/highlight.md) | Edge, Pulse, Sheen, Trace and Breathe on any view, drawn by the platform's compositor: once, a number of times, forever or until tapped, once per install with a key, still under Reduce Motion |
| [Chat](docs/wiki/chat.md) | `ChatView` and `ChatComposer`: the conversation the app owns, streaming and following the end, Stop and Try again, the composer in the footer, styling |
| [Avatars](docs/wiki/avatars.md) | `AvatarView` and `.spineavatar` files: animated characters and ambient visuals driven by state, text, speech or a voice conversation; the `spine-avatar` tool |
| [Markdown](docs/wiki/markdown.md) | `MarkdownView`: what each block becomes, line breaks, streaming that rebuilds only the last block, links, style options |
| [MeshBackground](docs/wiki/mesh-background.md) | Mesh gradients on SkiaSharp: points from the accent, a preset or your own list, a slow drift at a capped frame rate, still under Reduce Motion; a background for materials |
| [Rows and taps](docs/wiki/rows.md) | `SpineRow` settings and key/value rows with pop-up menus, status marks and destructive rows; `SpineEntryRow` text fields as rows; `SpineSliderRow` slider rows; sections from a list (`ItemsSource`, `ItemCommand`); `WrapLayout` for swatches and chips; `Tap.Command` with native press feedback on any view; `Semantic.Merge` for one screen-reader element |
| [The settings package](docs/wiki/settings-package.md) | `ThemeRow`, `LanguageRow`, `AboutSection` and `AboutSheet`: the theme and language menus, the About section with the version, and the app's `about.md` as a sheet |
| [Layouts](docs/wiki/layouts.md) | `MasonryLayout`: cards of different heights in as many columns as fit, with no holes; `WrapLayout`: swatches, tags and chips that wrap onto lines |
| [Colour and time pickers](docs/wiki/pickers.md) | `ColorWell` (iOS's colour well on every platform), `ColorPicker.PickAsync` on the system's picker (iOS, Mac), `WheelTimePicker` with its wheels in the page |
| [Colour swatches](docs/wiki/color-swatches.md) | `ColorSwatches`: a choice of colour as discs with a ring round the one in use, lined up with the rows of a section, with a light and a dark colour per disc and no ring for a colour from the system's picker |
| [Settings pages](docs/wiki/settings-pages.md) | The convention for a settings page: layout, opening at once, the order of sections, which row for which setting, icon colours, the About section |
| [Control conventions](docs/wiki/control-conventions.md) | What a control calls its text, icon, colours, state, selection and commands, what every control does unasked, and where today's controls differ |
| [The shape of a wiki page](docs/wiki/page-template.md) | The sections every feature page has, in order, and how `ci/wiki-check.py` checks links, anchors and the order |
| [Upgrading](docs/wiki/upgrading.md) | What an app can delete after an upgrade: the hand-made code each release replaces |
| [Remote images](docs/wiki/images.md) | Every `UriImageSource` through a memory and disk cache, decoded at the view's size off the main thread; `IImageCache` to prefetch and clear; `ImageOptions.BlurHash` placeholders; a copy for a widget |
| [Barcodes and scanning](docs/wiki/barcodes.md) | `Barcode.Encode` and `BarcodeView` for QR, Data Matrix and more; `BarcodeScannerView` and a scan sheet; reading a code shown on a word clock |
| [SVG](docs/wiki/svg.md) | SVG-to-bitmap rendering with theme-aware tinting, and SVG-to-icon files for tray and window icons |
| [Glass buttons](docs/wiki/glass-buttons.md) | `Glass.Style` on `Button` and `ImageButton`: Liquid Glass on iOS 26, no-op elsewhere |
| [Materials](docs/wiki/materials.md) | `Material.Kind` on a `Border`, `ContentView` or layout: glass, blur, tinted, solid; `MaterialContainer` for glass that merges |
| [Motion](docs/wiki/motion.md) | `Motion.Depth` on any view: parallax from the device's tilt with the system's motion effects on iOS and the rotation sensor on Android; a highlight that sweeps over a material |
| [Haptics](docs/wiki/haptics.md) | `Haptics.Success()` … `Impact()`, `Haptics.OnTap` on buttons and rows, `PageAction.Haptic`, opt-in haptics for tab switches and sheet detents |
| [Reorder](docs/wiki/reorder.md) | `Reorder.Mode` on any `CollectionView`: long-press or handle, `Reorder.IsEnabled` for an Edit button, the list moved for you, `Reorder.Command` after the drop, Move up/down for screen readers |
| [Theming](docs/wiki/theming.md) | `IThemeService`: a stored light/dark choice, token dictionaries, tab bar colours from keys, a repaint hook for code-drawn views |
| [Strings](docs/wiki/strings.md) | `ISpineStrings`: embedded XML per culture, `{String}` with arguments and plurals, a runtime language switch, overridable control text |
| [Continuous corners](docs/wiki/continuous-corners.md) | `StrokeShape="{ContinuousCorners 22}"`: the corners iOS draws on any `Border`, the same on every platform |
| [FitLabel](docs/wiki/fit-label.md) | A label that finds room for its text: a little smaller, then more lines, then an ellipsis; `IsAlwaysWhole` for a time or a price |
| [Fading edges](docs/wiki/scroll-fade.md) | `ScrollFade.Length` on a list or a `ScrollView` inside a page: it fades out where there is more to scroll to |
| [Buttons](docs/wiki/buttons.md) | A `Button` style for each role (`PrimaryButton`, `SecondaryButton`, `TonalButton`, `DestructiveButton`, `PlainButton`) at the platform's size, `Tap.Command` for every other view that is tapped, and a press that finishes before the page it opens |
| [Design tokens](docs/wiki/design-tokens.md) | Colours, text styles and measures by name, with each platform's values: `SecondaryText`, `Separator`, `Destructive`, `FootnoteLabel`, `SpineMetrics.RowHeight` |
| [Typography](docs/wiki/typography.md) | `Text.FontFeatures` (tabular digits and other OpenType features) and `Text.TrimToCapHeight` on `Label` |
| [Packages](docs/wiki/packages.md) | Every package, what depends on what, which to install |
| [Releasing](docs/wiki/releasing.md) | Releases to nuget.org from GitHub Actions, the version worked out from the commit |
| [Releasing an app](docs/wiki/app-release.md) | One script and a reusable workflow that build an app and upload it to TestFlight and Google Play's testing tracks; the app keeps a settings file |
| [Versioning](docs/wiki/versioning.md) | The recommended version scheme for apps and packages: `major.yyMMdd.revision (build id)`, set by the build from the date and git |
| [Agent skills](docs/wiki/agent-skills.md) | Skills for AI coding agents: set up and use Spine from NuGet the way the samples do |

---

## The Showcase

The `samples/MauiSpineSampleApp` project is the Showcase. It shows each feature on a page of its own:

| Demo | Page |
|---|---|
| Pages written the way an app writes them, to copy from ([The reference app](docs/wiki/reference-app.md)) | `MainPage` → `ReferencePage` → `NotesPage`, `NotePage`, `EditNoteSheet`, `SettingsPage` (`templates/spine-app`) |
| Region navigation | `MainPage` → any sample page |
| Bottom sheet with multiple detents | `MainPage` → `SamplePage` (medium + 75% + fullscreen) |
| Singleton sheet with blur overlay | `MainPage` → `SimpleBottomSheetPage` |
| Fullscreen sheet | `MainPage` → `FullscreenSheetPage` |
| Compact (small) sheet | `MainPage` → `SmallSheetPage` |
| Navigation parameter | `MainPage` → `PersonDetailPage` |
| Navigation result | `MainPage` → `FullscreenSheetPage` (awaits `FullscreenSheetResult`) |
| App shortcuts → navigation | `ShortcutHandler` → `ShortcutsPage`, `LiveActivitiesPage`, `WidgetsPage`, the scanner sheet on `BarcodesPage`, `ThemePage` |
| Windows tray icon + close-to-background | `MauiProgram.cs` options |
| Home-screen and Lock Screen widgets with buttons (iOS, Android) | `Widgets/Hockey/ScoreWidget.cs`, `Widgets/SampleWidget.cs`, `WidgetsPage` |
| A sparkline the widget draws itself, with a target band (the medium sample widget) | `Widgets/SampleWidget.cs` |
| Live Activity updated from the app, with a lock-screen button (iOS, Android 16) | `Widgets/Hockey/ScoreActivity.cs`, `LiveActivitiesPage` |
| Background tasks: a scheduled task that rebuilds a widget, one that fails, status and Run now | `BackgroundTasks/SampleSyncTask.cs`, `BackgroundTasksPage` |
| An unlock before a page or a command: `[RequiresUnlock]`, `Fresh`, `Unlock.Command`, `IUnlock` | `BiometricsPage`, `PinPage` |
| The app lock, `[PrivacyShield]` and a page that locks again (`Relock`) | `BiometricsPage`, `StatementPage` |
| A guard of the app's own on a page and on commands | `Pages/Guards/ConfirmGuard.cs`, `GuardsPage` |
| Liquid Glass buttons (iOS 26) | `GlassPage` (**Liquid Glass** on the start page) |

### Push in the Showcase

The Showcase's Push notifications and Local notifications pages, with `samples/MauiSpineSampleApp.Server`, show
Spine.PushNotifications end to end: permission, tags, a send from the app itself, buttons and replies, and a log of
everything the handler received. Start the server with `dotnet run`, then the Showcase.

Outside the repo you need an App ID with Push Notifications ticked and an APNs `.p8` for Apple, and a
Firebase project's `google-services.json` for Android, with an Android app for the Showcase's package. See [Push (client)](docs/wiki/push-notifications.md).

### Run the sample

The Showcase runs on .NET 11 (MAUI 11) while the Spine packages stay on .NET 10, so it has a `global.json` of its own:
build it from its folder, with the .NET 11 SDK and its `maui` workload. The Apple builds use Xcode 27.2 from
`/Applications/Xcode_27.2.app` (or `-p:XcodeLocation=…`), whichever Xcode is selected.

```bash
cd samples/MauiSpineSampleApp

# Android
dotnet build -t:Run -f net11.0-android

# iOS simulator
dotnet build -t:Run -f net11.0-ios -r iossimulator-arm64

# Mac
dotnet build -t:Run -f net11.0-maccatalyst

# Windows
dotnet build -t:Run -f net11.0-windows10.0.19041.0
```

---

## Dependencies

<!-- generated:dependencies by ci/package-tables.py from the project files and ci/packages.json; do not edit by hand -->

| Package | Purpose |
|---|---|
| `AsyncAwaitBestPractices` | Safe fire-and-forget async helpers |
| `CommunityToolkit.Mvvm` | Source-generated MVVM (`[ObservableProperty]`, `[RelayCommand]`) |
| `WinUIEx`, `Microsoft.WindowsAppSDK` | Windows only: window chrome, size and position |
| `Plugin.Maui.Spine.Core` | Theme tracking, the accent, style options, Reduce Motion and values per platform, shared with the control packages |
| `Plugin.Maui.Spine.Svg` | SVG image support for page action icons |
| `Plugin.Maui.Spine.Common` | Contracts shared with the other packages and the server, and the string store |

<!-- /generated:dependencies -->

---

## License

MIT

