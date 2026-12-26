# Packages

Spine ships as a set of NuGet packages built from this repository, one per project under `src/`: the libraries below, two .NET tools and the `dotnet new` templates. The layout source generator (`Plugin.Maui.Spine.Layouts.Generator`) is the one project that is not a package of its own; it ships inside `.Common`. The packages share one version number and are released together; pick the ones the app needs.

The table, the list of what each package references and the [frameworks table](#target-frameworks) are written from the project files by `python3 ci/package-tables.py`, so they say what is built; a release stops when one is out of date. What a project file cannot say (the group, what a package is, the notes) is in `ci/packages.json`, where a new package gets its entry. Every MAUI package also depends on Microsoft.Maui.Controls, which the table leaves out.

<!-- generated:packages by ci/package-tables.py from the project files and ci/packages.json; do not edit by hand -->

| Group | Package | What it is | Depends on |
|---|---|---|---|
| Core | `Plugin.Maui.Spine` | Navigation, sheets, tab host, header bar, glass buttons, shortcuts, Windows windowing, theme and string stores | `.Core`, `.Svg`, `.Common`, AsyncAwaitBestPractices, CommunityToolkit.Mvvm; on Windows WinUIEx, Microsoft.WindowsAppSDK |
| Core | `Plugin.Maui.Spine.Core` | What the controls share, without navigation: theme tracking and the accent (`SpineTheme`, `SpineAccent`), `SpineStyleOptions`, `ReducedMotion`, `PlatformValue`, and the [design tokens](design-tokens.md) (`SpineColors`, `SpineStyles`, `SpineMetrics`) with the [button styles](buttons.md). The main package forwards its types, so an app with the main package installs nothing extra and changes no `using` | `.Common` |
| Core | `Plugin.Maui.Spine.Svg` | Embedded SVG image sources, icon services, SVG-to-icon for tray and window icons | SkiaSharp.Views.Maui.Controls, Svg.Skia |
| Core | `Plugin.Maui.Spine.Svg.Icons` | 261 ready-made SVG icons, resolved by file name once referenced | — (found by `.Svg` at startup) |
| Core | `Plugin.Maui.Spine.Versioning` | [The app's version set by the build](versioning.md), `major.yyMMdd.revision` and a build id, and `SpineAppInfo.Version` / `BuildDate` to show it | — (no other Spine package) |
| Controls | `Plugin.Maui.Spine.Controls.HeroCollectionView` | `CollectionView` with a collapsing hero header | `.Svg`, `.Core`, SkiaSharp |
| Controls | `Plugin.Maui.Spine.Controls.AnimatedLabel` | Marquee and fade label on SkiaSharp; rolling numbers; metal with a glint and a leading icon | `.Svg`, `.Core`, SkiaSharp.Views.Maui.Controls |
| Controls | `Plugin.Maui.Spine.Controls.Calendar` | Month calendar with swipe navigation, year and decade pickers, week numbers and days marked from your own source | `.Core` |
| Controls | `Plugin.Maui.Spine.Controls.DataGrid` | Responsive row grid on `CollectionView` with layouts, sorting, grouping and swipe actions | `Plugin.Maui.Spine` |
| Controls | `Plugin.Maui.Spine.Controls.Charts` | [`LineChart`, `RingChart`, `BarChart` and `ColumnChart`](charts.md) for dashboards, and `ChartScroller` to scroll a chart back through its history | `.Core` |
| Controls | `Plugin.Maui.Spine.Controls.Shimmer` | Skeleton loading: `Shimmer` over placeholders, `Skeleton.IsActive` on real layouts | `.Core` |
| Controls | `Plugin.Maui.Spine.Controls.MeshBackground` | `MeshBackground`: mesh gradients from the accent, a preset or your own colours, drifting slowly | `.Core`, SkiaSharp.Views.Maui.Controls |
| Controls | `Plugin.Maui.Spine.Controls.Chat` | Experimental. [`ChatView` and `ChatComposer`](chat.md): a conversation with any `IChatClient` | `Plugin.Maui.Spine`, `.AI.Functions`, `.Controls.Markdown`, `.Controls.Shimmer`, Microsoft.Extensions.AI.Abstractions |
| Controls | `Plugin.Maui.Spine.Controls.Markdown` | [`MarkdownView`](markdown.md): markdown on native views, rebuilt block by block while it streams | `.Core`, Markdig |
| Controls | `Plugin.Maui.Spine.Controls.Avatar.Core` | The core of [avatars](avatars.md) with no MAUI: the `.spineavatar` format 1.0 (safe reader, schemas, defaults, validation), the scheduler, the driver contract with a text driver, the canonical visemes, a glTF reader and rig | — |
| Controls | `Plugin.Maui.Spine.Controls.Avatar` | [`AvatarView`](avatars.md): animated characters and ambient visuals from `.spineavatar` files, drawn with SkiaSharp and SceneKit, driven by the app, by text or by a driver | `.Controls.Avatar.Core`, `.Speech`, SkiaSharp; in the MAUI builds `Plugin.Maui.Spine`, SkiaSharp.Views.Maui.Controls |
| Controls | `Plugin.Maui.Spine.Controls.Avatar.Voice` | Experimental. `VoiceAvatarDriver`: an [`AvatarView`](avatars.md#with-a-voice-conversation) that follows a realtime [voice](voice.md) conversation | `.Controls.Avatar`, `.Voice` |
| Controls | `Plugin.Maui.Spine.Controls.Highlight` | `Highlight.Kind` on any view (Edge, Pulse, Sheen, Trace, Breathe), `Highlight.Repeat` and `.Key`, `IHighlights` | `Plugin.Maui.Spine`, AsyncAwaitBestPractices |
| Controls | `Plugin.Maui.Spine.Controls.Rows` | `SpineRow`: settings and key/value rows with icon, detail, value, accessory and chevron; `SpineEntryRow`: text-field rows with a show-password button; `SpineSliderRow`: slider rows laid out per platform; `SpineSection` from a list (`ItemsSource`, `ItemTemplate`, `ItemCommand`) | `Plugin.Maui.Spine`, `.Controls.AnimatedLabel` |
| Controls | `Plugin.Maui.Spine.Settings` | The parts every settings page has: `ThemeRow` (System, Light, Dark), `LanguageRow` ("Same as the system" first), `AboutSection` (the About row, the app's own rows, the Version row) and `AboutSheet` (the app's `about.md` as markdown) ([The settings package](settings-package.md)) | `Plugin.Maui.Spine`, `.Common`, `.Controls.Rows`, `.Controls.Markdown`, `.Versioning` |
| Controls | `Plugin.Maui.Spine.Barcodes` | QR, Data Matrix, Aztec, PDF417 and linear codes as a matrix, SVG or `BarcodeView`, with fixed sizes; `LightGridReader` for a code shown by lamps ([experimental](#experimental)) | ZXing.Net |
| Controls | `Plugin.Maui.Spine.Scanner.Core` | `BarcodeScannerView`, without the main package; Vision on Apple, ML Kit on Android. `.Scanner` forwards its types | `.Barcodes`, `.Common`; on Android Xamarin.AndroidX.Camera.Camera2, Xamarin.AndroidX.Camera.Lifecycle, Xamarin.AndroidX.Camera.View, Xamarin.Google.MLKit.BarcodeScanning, Xamarin.AndroidX.Fragment.Ktx, Xamarin.AndroidX.Collection.Ktx |
| Controls | `Plugin.Maui.Spine.Scanner` | Camera scanning in a Spine app: the `BarcodeScannerPage` sheet and `IBarcodeScanner`, which opens it and returns the code | `Plugin.Maui.Spine`, `.Scanner.Core`, `.Barcodes` |
| Controls | `Plugin.Maui.Spine.Images` | Every `UriImageSource` through a memory and disk cache, decoded at the view's size; `IImageCache`; BlurHash placeholders. Its `net10.0` build holds only the disk cache | `.Common`; in the `net10.0` build Microsoft.Extensions.Logging.Abstractions |
| Outside the window | `Plugin.Maui.Spine.Widgets` | Home-screen widgets and Live Activities from C# | `Plugin.Maui.Spine`, `.Common` |
| Outside the window | `Plugin.Maui.Spine.PushNotifications` | Push and local notifications | `.Common`, AsyncAwaitBestPractices; on Android Xamarin.Firebase.Messaging, Xamarin.AndroidX.Lifecycle.LiveData, Xamarin.AndroidX.Lifecycle.LiveData.Core, Xamarin.AndroidX.Lifecycle.Process, Xamarin.AndroidX.Fragment, Xamarin.AndroidX.Fragment.Ktx; on Windows Microsoft.WindowsAppSDK |
| Outside the window | `Plugin.Maui.Spine.BackgroundTasks` | `[BackgroundTask]` classes on BGTaskScheduler (iOS) and JobScheduler (Android), a timer while the app runs elsewhere | `Plugin.Maui.Spine`, `.Common`, AsyncAwaitBestPractices |
| Security | `Plugin.Maui.Spine.Authentication` | [Sign-in in the app](authentication.md): `ISpineAuth`, Sign in with Apple's sheet, email and password, `[RequiresSignIn]`, the `HttpClient` handler | `.Common`, Microsoft.Extensions.Http, Microsoft.Extensions.Logging.Abstractions; in the MAUI builds `Plugin.Maui.Spine` |
| Security | `Plugin.Maui.Spine.Authentication.Google` | [Sign in with Google](authentication.md#sign-in-with-google): Credential Manager on Android, the broker elsewhere | `.Authentication`; on Android Xamarin.AndroidX.Credentials, Xamarin.AndroidX.Credentials.PlayServicesAuth, Xamarin.GoogleAndroid.Libraries.Identity.GoogleId |
| Security | `Plugin.Maui.Spine.Authentication.Microsoft` | [Sign in with Microsoft](authentication.md#sign-in-with-microsoft): MSAL with the broker, via the Spine server or directly | `.Authentication`, Microsoft.Identity.Client; on Windows Microsoft.Identity.Client.Broker, Microsoft.Identity.Client.Extensions.Msal |
| Security | `Plugin.Maui.Spine.Authentication.Passkeys` | [Passkeys](authentication.md#passkeys) through the platform's sheet, iOS, Mac Catalyst and Windows | `.Authentication` |
| Security | `Plugin.Maui.Spine.Biometrics.Core` | [`IBiometricAuth`](biometrics.md#without-the-main-package): the platform's prompt (Face ID, Touch ID, fingerprint, Windows Hello), in an app with or without the main package. Brings `Xamarin.AndroidX.Biometric` on Android | `.Common`; on Android Xamarin.AndroidX.Biometric |
| Security | `Plugin.Maui.Spine.Biometrics` | `IUnlock`, `[RequiresUnlock]`, `Unlock.Command`, the app lock and `[PrivacyShield]`, on `IBiometricAuth` | `Plugin.Maui.Spine`, `.Biometrics.Core`, `.Common`, AsyncAwaitBestPractices |
| Security | `Plugin.Maui.Spine.Purchases` | `IAppPurchases` with the app's own purchase and product enums, `[RequiresPurchase]`, `Purchase.Command`, `{PurchaseActive}`, the paywall sheet, `PurchasesSection` and the test store (`ITestStore`). The real store comes from an adapter | `Plugin.Maui.Spine`, `.Common`, `.Controls.Rows`, AsyncAwaitBestPractices |
| Security | `Plugin.Maui.Spine.Purchases.RevenueCat` | The RevenueCat store for Purchases (`o.UseRevenueCat(…)`) on iOS, Mac Catalyst and Android. Brings `Plugin.RevenueCat` | `.Common`, `.Purchases`, AsyncAwaitBestPractices; except on Windows Plugin.RevenueCat |
| AI | `Plugin.Maui.Spine.AI.Functions` | Experimental. [Functions](ai-server.md#functions) the model calls, declared once for the app and the server: the side each runs on, the caller's context hidden from the model, the log of every call. No MAUI or ASP.NET Core | `.Common`, Microsoft.Extensions.AI.Abstractions, Microsoft.Extensions.Logging.Abstractions |
| AI | `Plugin.Maui.Spine.AI` | Experimental. [AI in the app](ai-client.md): one `IChatClient` per named feature, on the device or the server, with fallback and on-device usage; the app's functions for on-device models and server features; generated images from the server on any `Image` | `.Common`, `.AI.Functions`, Microsoft.Extensions.AI.Abstractions, Microsoft.Extensions.AI |
| AI | `Plugin.Maui.Spine.Speech` | [Speech](speech.md): text-to-speech with the installed voices and their quality, and each word as the voice reaches it | — |
| AI | `Plugin.Maui.Spine.Voice` | Experimental. [Voice](voice.md): spoken conversations with a realtime model (`IVoiceSession`) on the full-duplex audio engine with the platform's echo cancellation; functions in the app or forwarded to the server | `.Common`, `.AI.Functions`, `.Speech`, Microsoft.Extensions.AI.Abstractions, Microsoft.Extensions.AI |
| Server | `Plugin.Maui.Spine.Common` | Contracts shared by app and server, the string store, `BlurHash` and the widget layout generator; no MAUI | — |
| Server | `Plugin.Maui.Spine.Server` | The push backend for ASP.NET Core and Azure Functions | `.Common`, Azure.Data.Tables, FirebaseAdmin, the Microsoft.AspNetCore.App framework |
| Server | `Plugin.Maui.Spine.Server.Authentication` | [Sign-in on the server](authentication-server.md): ID tokens checked, own access and refresh tokens, email and password, account deletion | `.Common`, Azure.Data.Tables, Fido2, Microsoft.AspNetCore.Authentication.JwtBearer, the Microsoft.AspNetCore.App framework |
| Server | `Plugin.Maui.Spine.Server.Purchases` | The purchases ledger per caller: free credits, consumables from RevenueCat's webhook, spends once per reference, the subscriptions RevenueCat reports, and `IPurchaseLedger` for the app's endpoints. In memory or Azure Tables | `.Common`, Azure.Data.Tables, the Microsoft.AspNetCore.App framework |
| Server | `Plugin.Maui.Spine.Server.AI` | Experimental. [AI on the server](ai-server.md): named features, metering, prices, budgets and limits on Microsoft.Extensions.AI; functions with the caller's context | `.Common`, `.AI.Functions`, Azure.Data.Tables, Microsoft.Extensions.AI, the Microsoft.AspNetCore.App framework |
| Server | `Plugin.Maui.Spine.Server.AI.Assets` | **[Experimental](#experimental)** with messaging. [Generated assets](ai-assets.md): images from a Server.AI feature made once through messaging, archived in blob storage | `.Server.AI`, `.Server.Messaging`, Azure.Storage.Blobs, the Microsoft.AspNetCore.App framework |
| Server | `Plugin.Maui.Spine.Server.Messaging` | **[Experimental](#experimental).** [Messaging](messaging.md): typed queues with routing, priority, scheduling, retries, large payloads and cleanup; in-memory transport | the Microsoft.AspNetCore.App framework |
| Server | `Plugin.Maui.Spine.Server.Messaging.AzureStorage` | **[Experimental](#experimental).** Storage Queues as the transport, and blob storage for payloads and failed messages | `.Server.Messaging`, Azure.Storage.Blobs, Azure.Storage.Queues |
| Server | `Plugin.Maui.Spine.Server.Messaging.ServiceBus` | **[Experimental](#experimental).** Azure Service Bus as the transport | `.Server.Messaging`, `.Server.Messaging.AzureStorage`, Azure.Messaging.ServiceBus |
| Server | `Plugin.Maui.Spine.Server.AzureFunctions` | The endpoints of the server packages (push, sign-in, purchases, AI) as Azure Functions on fixed routes: a Functions backend references it and writes no route functions ([Azure Functions](server-azure-functions.md)) | `.Server`, `.Server.Authentication`, `.Server.Purchases`, `.Server.AI`, Microsoft.Azure.Functions.Worker, Microsoft.Azure.Functions.Worker.Extensions.Http.AspNetCore, the Microsoft.AspNetCore.App framework |
| Tool | `Plugin.Maui.Spine.Avatar.Tool` | The `spine-avatar` .NET tool for [`.spineavatar` files](avatars.md#making-a-package): inspect, validate (with the shipping profile), pack with rendered posters, strip `source/`, render sheets, report | `.Controls.Avatar.Core`, `.Controls.Avatar`, SkiaSharp, SkiaSharp.NativeAssets.Linux.NoDependencies (of `.Controls.Avatar` its Skia renderers, from its `net10.0` build) |
| Tool | `Plugin.Maui.Spine.Symbols.Tool` | The `spine-symbols` .NET tool: writes an app's own SVGs into an asset catalog as custom symbols, for the icon of a [Control Center control](widgets.md#controls) on iOS | SkiaSharp, Svg.Skia |
| Tool | `Plugin.Maui.Spine.Templates` | The `dotnet new` templates: `spine-app`, a small app from [the reference app](reference-app.md), and `spine-page`, the three files of a page ([Getting started](getting-started.md)) | — (content only; the app it creates references Spine at the package's own version) |

<!-- /generated:packages -->

<!-- generated:graph by ci/package-tables.py from the project files and ci/packages.json; do not edit by hand -->

```
Spine ──► Core, Svg, Common
Core ──► Common
Svg (no other Spine package)
Svg.Icons (loaded by Svg at startup)
Versioning (no other Spine package)
Controls.HeroCollectionView ──► Svg, Core
Controls.AnimatedLabel ──► Svg, Core (not the main package)
Controls.Calendar ──► Core (not the main package)
Controls.DataGrid ──► Spine
Controls.Charts ──► Core (not the main package)
Controls.Shimmer ──► Core (not the main package)
Controls.MeshBackground ──► Core (not the main package)
Controls.Chat ──► Spine, AI.Functions, Controls.Markdown, Controls.Shimmer
Controls.Markdown ──► Core (not the main package)
Controls.Avatar.Core (no other Spine package)
Controls.Avatar ──► Controls.Avatar.Core, Speech; in the MAUI builds Spine
Controls.Avatar.Voice ──► Controls.Avatar, Voice
Controls.Highlight ──► Spine
Controls.Rows ──► Spine, Controls.AnimatedLabel
Settings ──► Spine, Common, Controls.Rows, Controls.Markdown, Versioning
Barcodes (no other Spine package)
Scanner.Core ──► Barcodes, Common (not the main package)
Scanner ──► Spine, Scanner.Core, Barcodes
Images ──► Common
Widgets ──► Spine, Common
PushNotifications ──► Common
BackgroundTasks ──► Spine, Common (runs Widgets' refresh through Common)
Authentication ──► Common; in the MAUI builds Spine
Authentication.Google ──► Authentication
Authentication.Microsoft ──► Authentication
Authentication.Passkeys ──► Authentication
Biometrics.Core ──► Common
Biometrics ──► Spine, Biometrics.Core, Common
Purchases ──► Spine, Common, Controls.Rows
Purchases.RevenueCat ──► Common, Purchases
AI.Functions ──► Common
AI ──► Common, AI.Functions
Speech (no other Spine package)
Voice ──► Common, AI.Functions, Speech
Common (no other Spine package)
Server ──► Common
Server.Authentication ──► Common
Server.Purchases ──► Common
Server.AI ──► Common, AI.Functions
Server.AI.Assets ──► Server.AI, Server.Messaging
Server.Messaging (no other Spine package)
Server.Messaging.AzureStorage ──► Server.Messaging
Server.Messaging.ServiceBus ──► Server.Messaging, Server.Messaging.AzureStorage
Server.AzureFunctions ──► Server, Server.Authentication, Server.Purchases, Server.AI
Avatar.Tool ──► Controls.Avatar.Core, Controls.Avatar (a .NET tool, not a library; Controls.Avatar's net10.0 build)
Symbols.Tool (a .NET tool, SkiaSharp and Svg.Skia only)
Templates (dotnet new templates, no assembly and no dependency)
```

<!-- /generated:graph -->

## Experimental

Parts of Spine that no app has used yet. They are released with everything else and work as documented, but their API has not been tried by an app and may change between releases without the usual care. The compiler says so: the first use stops the build with the diagnostic below, and a project accepts it in its project file.

| Diagnostic | What it marks | Accept it with |
|---|---|---|
| `SPINEMESSAGING001` | Every public type of `Plugin.Maui.Spine.Server.Messaging`, `.Server.Messaging.AzureStorage` and `.Server.Messaging.ServiceBus` ([Messaging](messaging.md)), and of `Plugin.Maui.Spine.Server.AI.Assets` ([Generated assets](ai-assets.md)), which is built on messaging | `<NoWarn>$(NoWarn);SPINEMESSAGING001</NoWarn>` |
| `SPINELIGHTGRID001` | The light-grid reader in `Plugin.Maui.Spine.Barcodes` (`LightGridReader`, `LightGridOptions`, `LightGridResult`) and the properties that turn it on: `BarcodeScannerView.LightGrid` and `BarcodeScanOptions.LightGrid` ([Light grids](barcodes.md#light-grids)). The rest of the barcode and scanner packages is not experimental | `<NoWarn>$(NoWarn);SPINELIGHTGRID001</NoWarn>` |
| `SPINEAVATAR001` | The renderer door of `Plugin.Maui.Spine.Controls.Avatar`: `AvatarRenderer` and `SpineAvatarOptions.Renderers` | `<NoWarn>$(NoWarn);SPINEAVATAR001</NoWarn>` |

```xml
<PropertyGroup>
	<NoWarn>$(NoWarn);SPINEMESSAGING001</NoWarn>
</PropertyGroup>
```

A mark comes off when an app has used the part through a release or two and its API has held.

Experimental without a diagnostic: the AI, chat and voice packages (`Plugin.Maui.Spine.AI`, `.AI.Functions`, `.Server.AI`, `.Controls.Chat`, `.Voice` and `.Controls.Avatar.Voice`). Apps use them, and their API is still settling, so it may change between releases; their READMEs and package descriptions say so. The compiler does not stop a build for them, by decision: a diagnostic there would break every app that uses them until it adds a `NoWarn`.

## Which packages for which app

| The app wants | Install |
|---|---|
| Navigation only | `Plugin.Maui.Spine` (brings `.Svg`) |
| Navigation with the built-in icon set | `Plugin.Maui.Spine`, `Plugin.Maui.Spine.Svg.Icons` |
| Widgets or Live Activities | `Plugin.Maui.Spine.Widgets` (brings the main package and `.Common`) |
| Push or local notifications | `Plugin.Maui.Spine.PushNotifications` (brings `.Common`; the main package is not required) |
| Work while the app is closed, or widgets kept fresh by a sync | `Plugin.Maui.Spine.BackgroundTasks` (brings the main package and `.Common`) |
| Sign-in against the app's own server, a page or command behind it | `Plugin.Maui.Spine.Authentication` in the app (and `.Authentication.Google`, `.Authentication.Microsoft`, `.Authentication.Passkeys`), `Plugin.Maui.Spine.Server.Authentication` on the server |
| Face ID, fingerprint or Windows Hello before a page or a command | `Plugin.Maui.Spine.Biometrics` (brings the main package, `.Common` and `.Biometrics.Core`) |
| Face ID, fingerprint or Windows Hello in an app without the main package | `Plugin.Maui.Spine.Biometrics.Core` (brings `.Common`; the main package is not required) |
| Subscriptions and one-time purchases, a paywall | `Plugin.Maui.Spine.Purchases` (brings the main package, `.Common` and `.Controls.Rows`) |
| A settings page's theme and language rows, About section and About sheet | `Plugin.Maui.Spine.Settings` (brings the main package, `.Common`, `.Controls.Rows`, `.Controls.Markdown` and `.Versioning`) |
| QR codes and other barcodes on screen | `Plugin.Maui.Spine.Barcodes` (no camera, no permissions) |
| Scanning codes with the camera | `Plugin.Maui.Spine.Scanner` (brings the main package, `.Scanner.Core` and `.Barcodes`); `Plugin.Maui.Spine.Scanner.Core` for the camera view alone, without the main package |
| Lists of remote photos, prefetching, BlurHash placeholders | `Plugin.Maui.Spine.Images` (brings `.Common`; the main package is not required) |
| A server that computes BlurHashes on upload | `Plugin.Maui.Spine.Common` (`BlurHash.Encode`) |
| The push backend | `Plugin.Maui.Spine.Server` in the server project (brings `.Common`) |
| A control or library of your own that follows the theme, the accent and Reduce Motion, without the main package | `Plugin.Maui.Spine.Core` (brings `.Common`) |
| A chat with a model, on any `IChatClient` | `Plugin.Maui.Spine.Controls.Chat` (brings the main package, Markdown, Shimmer and `.AI.Functions`); with `Plugin.Maui.Spine.AI` for features on the app's server |
| Markdown text: help, release notes, chat answers | `Plugin.Maui.Spine.Controls.Markdown` (brings `.Core` and Markdig; the main package is not required) |
| A spoken conversation with a realtime model on the app's server, or the microphone and speaker at once with echo cancellation | `Plugin.Maui.Spine.Voice` (brings `.Common`, `.AI.Functions` and `.Speech`), plus `NSMicrophoneUsageDescription` |
| That conversation drawn: bars, a ring or a character | `Plugin.Maui.Spine.Controls.Avatar.Voice` with `VoiceAvatarDriver` (brings `.Controls.Avatar` and `.Voice`) |
| An animated character or ambient visual from a `.spineavatar`: for an assistant, a guide, text mouthed or read aloud | `Plugin.Maui.Spine.Controls.Avatar` (brings the main package, `.Controls.Avatar.Core` and `.Speech`; no microphone, no voice package) |
| Text read aloud with the best installed voice, word by word | `Plugin.Maui.Spine.Speech` |
| Text read aloud by a voice on the app's server, with mouth shapes for an avatar | `ServerSpeech` in `Plugin.Maui.Spine.Voice`, and a `Kind: Speech` feature in `Plugin.Maui.Spine.Server.AI` |
| A `.spineavatar` checked, packed with posters and stripped for shipping | The `spine-avatar` tool, `Plugin.Maui.Spine.Avatar.Tool` |
| An app's own SVG as the icon of a Control Center control on iOS | The `spine-symbols` tool, `Plugin.Maui.Spine.Symbols.Tool` (Spine's own icons are built in) |
| A new app, or a new page in one | `dotnet new install Plugin.Maui.Spine.Templates`, then `dotnet new spine-app -n MyApp` or `dotnet new spine-page -n OrdersPage` |
| A voice assistant with a face: an avatar following a realtime conversation | `Plugin.Maui.Spine.Controls.Avatar.Voice` (brings the avatar and the voice packages) |
| Language models in the app, on the device or through the app's server | `Plugin.Maui.Spine.AI` (brings `.Common`; the main package is not required), plus the app's own on-device client such as Microsoft.Maui.Essentials.AI |
| Language or image models from the server, with costs and budgets | `Plugin.Maui.Spine.Server.AI` in the server project, plus the vendor's Microsoft.Extensions.AI adapter |
| Sign-in against the app's own server: Apple, Google, Microsoft, OpenID Connect, email and password | `Plugin.Maui.Spine.Server.Authentication` in the server project |
| Generated images made once and served from storage, ordered when missing | `Plugin.Maui.Spine.Server.AI.Assets` beside `.Server.AI` and a messaging transport |
| Queues on the server: work handled by Azure Functions or a hosted pump | `Plugin.Maui.Spine.Server.Messaging.AzureStorage` (or `.ServiceBus`) in each server project that publishes or handles |
| A domain or test project that builds widget trees without MAUI | `Plugin.Maui.Spine.Common` |
| Widget trees and Live Activities as XML files bound to a model (`*.layout.xml`), compiled at build time | `Plugin.Maui.Spine.Common`, which carries the generator ([widget-layout-files.md](widget-layout-files.md)) |
| A server or test project that encodes barcodes or reads a light grid | `Plugin.Maui.Spine.Barcodes` (its `net10.0` build has no MAUI) |

## Registration

`UseSpine()` registers every Spine package the app references; `MauiProgram` needs no other Spine call unless it changes a package's options. The packages declare themselves at build time (see [Build assets](#build-assets-in-the-packages)), so there is no assembly scanning or reflection at startup, and the list is trim- and AOT-safe.

| Package | With `UseSpine()` | Without `UseSpine()` |
|---|---|---|
| `Plugin.Maui.Spine.Svg` | Set up by `UseSpine`; call `UseSpineSvgIcon(o => …)` only to change `SvgIconOptions` | `UseSpineEmbeddedSvgImages(...)`, `UseSpineSvgIcon()` |
| `Plugin.Maui.Spine.Svg.Icons` | Nothing | Nothing (found by `.Svg`) |
| `Plugin.Maui.Spine.Versioning` | Nothing | Nothing (build files and a static class) |
| `Plugin.Maui.Spine.Widgets` | Registered; call `UseSpineWidgets(o => …)` only to configure | Needs the main package, so always with `UseSpine` |
| `Plugin.Maui.Spine.PushNotifications` | Registered; call `UseSpinePushNotifications(o => …)` to set the backend, channels, handler | `UseSpinePushNotifications(o => …)` |
| `Plugin.Maui.Spine.BackgroundTasks` | Registered; call `UseSpineBackgroundTasks(o => …)` only to change intervals or the catch-up run | Needs the main package, so always with `UseSpine` |
| `Plugin.Maui.Spine.Authentication` | Registered; configured with `o.AddAuthentication(a => …)` inside `UseSpine` | Needs the main package, so always with `UseSpine` |
| `Plugin.Maui.Spine.Authentication.Google` | Nothing to register: `a.AddGoogle(g => …)` inside `o.AddAuthentication(...)` | Needs `.Authentication` |
| `Plugin.Maui.Spine.Authentication.Microsoft` | Registered (passes MSAL the broker's answers); `a.AddMicrosoft(m => …)` or `a.UseMicrosoft(m => …)` inside `o.AddAuthentication(...)` | Needs `.Authentication` |
| `Plugin.Maui.Spine.Authentication.Passkeys` | `a.AddPasskeys()` inside `o.AddAuthentication(...)`, and `<SpinePasskeyDomain>` in the project | Needs `.Authentication` |
| `Plugin.Maui.Spine.Biometrics.Core` | Registered | `UseSpineBiometricAuth()` |
| `Plugin.Maui.Spine.Biometrics` | Registered; call `UseSpineBiometrics(o => …)` only to change how long an unlock counts, what happens without a screen lock, or to turn on the app lock | Needs the main package, so always with `UseSpine` |
| `Plugin.Maui.Spine.Purchases` | Not registered by `UseSpine()`: call `UseSpinePurchases<TPurchase, TProduct>(o => …)` once, before or after `UseSpine()` | Needs the main package, so always with `UseSpine` |
| `Plugin.Maui.Spine.Purchases.RevenueCat` | Nothing to register: `o.UseRevenueCat(r => …)` inside `UseSpinePurchases(...)` | Needs `.Purchases` |
| `Plugin.Maui.Spine.Controls.AnimatedLabel` | Registered | `UseSpineAnimatedLabel()` |
| `Plugin.Maui.Spine.Controls.HeroCollectionView` | Nothing | Nothing |
| `Plugin.Maui.Spine.Controls.Calendar` | Nothing: strings register from the control's static constructor | Nothing |
| `Plugin.Maui.Spine.Controls.DataGrid` | Registered | `UseSpineDataGrid()` (on Android, keeps row swipes out of scrolls; the grid works without it) |
| `Plugin.Maui.Spine.Controls.Charts`, `.Controls.Shimmer`, `.Controls.Markdown`, `.Controls.Chat` | Nothing | Nothing |
| `Plugin.Maui.Spine.Controls.MeshBackground` | Registered | `UseSpineMeshBackground()` |
| `Plugin.Maui.Spine.Controls.Highlight` | Registered (`IHighlights`); the attached properties need nothing | `UseSpineHighlights()` for `IHighlights` |
| `Plugin.Maui.Spine.Controls.Avatar` | Registered; call `UseSpineAvatar(o => …)` only to change `SpineAvatarOptions` | `UseSpineAvatar()` |
| `Plugin.Maui.Spine.Controls.Avatar.Voice` | Nothing to register: `.Controls.Avatar` and `.Voice` register themselves | `UseSpineAvatar()` and `UseSpineVoice(o => …)` |
| `Plugin.Maui.Spine.Controls.Rows` | Nothing (the marquee detail uses AnimatedLabel, which `UseSpine` registers) | Nothing; `UseSpineAnimatedLabel()` for details that roll (the default) |
| `Plugin.Maui.Spine.Settings` | Registered: the About sheet; call `UseSpineSettings(o => …)` only to change `SpineSettingsOptions` | Needs Spine |
| `Plugin.Maui.Spine.Barcodes` | Nothing | Nothing |
| `Plugin.Maui.Spine.Scanner` | Registered: the scan sheet and `IBarcodeScanner` | Needs Spine; reference `.Scanner.Core` instead |
| `Plugin.Maui.Spine.Scanner.Core` | Registered: the camera handlers and the scanner's strings | `UseSpineScannerView()` |
| `Plugin.Maui.Spine.Images` | Registered; call `UseSpineImages(o => …)` only to change `SpineImagesOptions` | `UseSpineImages()` |
| `Plugin.Maui.Spine.Speech` | Registered | `UseSpineSpeech()` |
| `Plugin.Maui.Spine.Voice` | Registered; call `UseSpineVoice(o => …)` to set the session endpoint or a pipeline | `UseSpineVoice(o => …)` |
| `Plugin.Maui.Spine.AI` | Registered; call `UseSpineAI(o => …)` to set the backend and the features | `UseSpineAI(o => …)` |

Every call is `UseSpine…`, and every one works before or after `UseSpine()`:

- **`UseSpine()` itself is called once.** A second call is ignored, with its options, and says so in one `[Spine]` console line: the first call has read its options by then (platform setup, page discovery, shortcuts, strings).
- **Every `UseSpineXxx()` in the table but `UseSpinePurchases` is idempotent.** The first call registers the package; a later call only applies its `configure` delegate to the same options instance, so the options end up with both. Settings that decide what gets registered (a widget background-refresh handler, a push handler) are applied after every call, and the platform callbacks read the options when they run, not when they are registered.
- **`UseSpinePurchases` is called once**, because it names the app's purchase and product enums and its store: a second call throws an `InvalidOperationException` that says so.
- **A package with pages of its own** (the sign-in sheet, the paywall, the scan sheet, the About sheet) adds them when `UseSpine()` has run, whichever call came first: `builder.AddSpinePages(assembly, services => …)` does nothing before `UseSpine()`, and the package's `SpineModule` registration, which `UseSpine()` runs, calls it again.

The names without `Spine` (`UseAnimatedLabel`, `UseDataGrid`, `UseHighlights`, `UseMeshBackground`, `UseSvgIcon`, `UseEmbeddedSvgImages`) still compile for one release, marked obsolete, and forward to the new ones. `UseHeroCollectionView` did nothing and is marked obsolete without a new name.

### Usings

`UseSpine`, `UseSpineWidgets` and `UseSpinePushNotifications` need no `using`: each of the three packages adds the class with its call to the consuming project's global usings, as `global using static`, so nothing else of the namespace comes along. `<SpineGlobalUsings>false</SpineGlobalUsings>` in the project file turns it off; the app then writes `using Plugin.Maui.Spine;`, `using Plugin.Maui.Spine.Widgets;` and `using Plugin.Maui.Spine.PushNotifications;`. A `using` of the classes' old homes (`Plugin.Maui.Spine.Extensions`, `Plugin.Maui.Spine.Widgets.Extensions`, `Plugin.Maui.Spine.PushNotifications.Extensions`) still compiles; the last two namespaces hold nothing else and go away in a later release. Every other package's call is in the package's own namespace, which the app imports for its types anyway (`using Plugin.Maui.Spine.Scanner;`).

On a server the options are `SpineAIServerOptions` and `SpinePushNotificationsServerOptions`, so a project that references both sides has no two types with one name. The old names are obsolete derived types for one release.

`UseSpine()` runs the package registrations last, after navigation, the SVG pipeline and strings are in place, in the order the build lists them. They do not depend on each other's order: Widgets and PushNotifications turn Live Activity push tokens on whichever of the two registers first.

`SpineTheme.Track` and `SpineStrings.Current` work without `UseSpine()` as well: the theme tracker follows `Application.RequestedThemeChanged` and `SpineStrings.Changed` itself until `SpineApplication` hands it to the `IThemeService`, and `SpineStrings` answers from the packages' built-in defaults.

### Adding a module to a package

A package that has to touch the `MauiAppBuilder` (handlers, SkiaSharp, lifecycle events, services) becomes a module; one that only needs its strings registers them from the control's static constructor with `SpineStrings.Current.AddDefaults(...)` instead, and needs nothing below.

1. Make the extension idempotent: return early when a marker (or the package's options instance) is already in `builder.Services`; with options, apply `configure` to the registered instance on every call. Read options in callbacks, not at registration.
2. Add `build/<PackageId>.props`:
   ```xml
   <Project>
   	<ItemGroup>
   		<SpineModule Include="<AssemblyName>" Register="<Namespace>.<Type>.<UseMethod>" />
   	</ItemGroup>
   </Project>
   ```
   `Include` is the assembly name (only referenced assemblies are registered); `Register` is a static method whose first parameter is the `MauiAppBuilder` and whose other parameters are optional.
3. Pack it: `<None Include="build\**" Pack="true" PackagePath="build\;buildTransitive\" />` in the csproj (already there when the package has a `build` folder).
4. Say in the package README and wiki page that `UseSpine()` registers it, and when the explicit call is still needed.

A package that has to run something before the app's `Main`, where no builder exists yet, adds a `SpineModuleStartup` item beside its module. The same initializer calls it, after the registrations are handed over. Push uses it to add the remote-notification delegate methods to the `AppDelegate` class, which UIKit reads inside `UIApplication.Main`:

```xml
<SpineModuleStartup Include="<AssemblyName>" Call="<Namespace>.<Type>.<StaticMethod>" Arguments="&quot;AppDelegate&quot;" />
```

`Arguments` is the argument list as C#, and optional. Nothing of MAUI exists when it runs, so only what cannot wait belongs there, it must not throw, and it gets an opt-out property.

A package with types for XAML also declares their namespace in the same props file, so apps write them without a prefix (see [Page pattern → Global XAML namespaces](page-pattern.md#global-xaml-namespaces)):

```xml
<ItemGroup>
	<SpineXmlns Include="<AssemblyName>" Namespace="<Namespace>" />
</ItemGroup>
```

The samples reference the projects, not the packages; `samples/Directory.Build.props` imports every `src/*/build/*.props` and `samples/Directory.Build.targets` the main package's generator, so a new module is picked up there without further changes.

### Hooks in the main package for packages

A package uses these small public hooks instead of the main package's internals. The exceptions: `.Controls.Avatar` sees the main package's internals for the frame timer, and `.Controls.Charts` and `.Controls.DataGrid` see `.Core`'s for the helper that walks the native view tree. The main package itself sees `.Core`'s internals: the theme service drives the repaint registry there.

| Hook | What it gives a package |
|---|---|
| `SpineOverlay.Show(view, back, passTouches)` | A view over the whole window, sheets included (see [Guards](guards.md#the-whole-screen)); with `passTouches`, decoration that takes no touches, such as a glow |
| `SpineScreen` | The pages on screen and a change event, when the app can first show something, keeping the window out of captures (see [Guards](guards.md#the-whole-screen)) |
| `ReducedMotion.IsOn`, `ReducedMotion.Changed` | Reduce Motion, Remove animations or Animation effects off, and a weak event when it changes on iOS, Mac Catalyst and Android (Android's comes half a second late, once the app's own animator scale has followed) |
| `SpineTargets.TryGetFrame(target, out frame)` | The frame of a view, a `PageAction`'s button or a tab's item in window coordinates, the ones an overlay lays out in |
| `Tap.Executed` | Raised after a tap ran a view's `Tap.Command`: a way to react to taps without adding a second tap handler, which would take the tap from Tap on Android |
| `IEmptyResultException` (in `.Common`) | A failure that means "nothing to show": `TaskState` gives `Empty` instead of `Error`. Spine.AI's `AIFeatureOffException` is one, so a feature that is off shows as empty |
| `ElementVisuals.Add(element, visual, order)` (Windows) | Composition visuals above an element's content, shared: an element takes one child visual, so Tap and other packages add theirs to one container in a fixed order |

## Target frameworks

<!-- generated:frameworks by ci/package-tables.py from the project files and ci/packages.json; do not edit by hand -->

| Package | Frameworks |
|---|---|
| `Plugin.Maui.Spine.Controls.Avatar` | `net10.0` (the Skia renderer and the drivers, for tests and the `spine-avatar` tool) and the four MAUI frameworks (adding `AvatarView` and `UseSpineAvatar`) |
| `Plugin.Maui.Spine.Controls.Avatar.Voice` | `net10.0` (the driver, for tests) and the four MAUI frameworks |
| `Plugin.Maui.Spine.Barcodes` | `net10.0` (encoding, `LightGridReader`) and the four MAUI frameworks (adding `BarcodeView`) |
| `Plugin.Maui.Spine.Images` | `net10.0` (the disk cache only, for tests) and the four MAUI frameworks |
| `Plugin.Maui.Spine.Authentication` | `net10.0` (the server client, the session and the `HttpClient` handler, for tests) and the four MAUI frameworks (adding `o.AddAuthentication`, the sheet, `[RequiresSignIn]` and Apple) |
| `Plugin.Maui.Spine.AI` | `net10.0` (the server client, the fallback chain and the meter, for tests and non-MAUI clients) and the four MAUI frameworks (adding `UseSpineAI`) |
| `Plugin.Maui.Spine.Speech` | `net10.0` (the utterance, the queue every engine shares and the choice of a voice, for tests) and the four MAUI frameworks (adding the engines and `UseSpineSpeech`) |
| `Plugin.Maui.Spine.Voice` | `net10.0` (the meter, the queue, the resampler and the shared engine, for tests) and the four MAUI frameworks (adding the platform engines and `UseSpineVoice`) |
| `Plugin.Maui.Spine.Avatar.Tool` | `net10.0`, as a .NET tool (`dotnet tool install -g Plugin.Maui.Spine.Avatar.Tool`, command `spine-avatar`) |
| `Plugin.Maui.Spine.Symbols.Tool` | `net10.0`, as a .NET tool (`dotnet tool install -g Plugin.Maui.Spine.Symbols.Tool`, command `spine-symbols`) |
| `Plugin.Maui.Spine.Templates` | None: a template package (`dotnet new install Plugin.Maui.Spine.Templates`). The app it creates targets .NET 10, or .NET 11 with `--framework net11.0` |
| `Plugin.Maui.Spine`, `Plugin.Maui.Spine.Core`, `Plugin.Maui.Spine.Svg`, `Plugin.Maui.Spine.Versioning`, `Plugin.Maui.Spine.Controls.HeroCollectionView`, `Plugin.Maui.Spine.Controls.AnimatedLabel`, `Plugin.Maui.Spine.Controls.Calendar`, `Plugin.Maui.Spine.Controls.DataGrid`, `Plugin.Maui.Spine.Controls.Charts`, `Plugin.Maui.Spine.Controls.Shimmer`, `Plugin.Maui.Spine.Controls.MeshBackground`, `Plugin.Maui.Spine.Controls.Chat`, `Plugin.Maui.Spine.Controls.Markdown`, `Plugin.Maui.Spine.Controls.Highlight`, `Plugin.Maui.Spine.Controls.Rows`, `Plugin.Maui.Spine.Settings`, `Plugin.Maui.Spine.Scanner.Core`, `Plugin.Maui.Spine.Scanner`, `Plugin.Maui.Spine.Widgets`, `Plugin.Maui.Spine.PushNotifications`, `Plugin.Maui.Spine.BackgroundTasks`, `Plugin.Maui.Spine.Authentication.Google`, `Plugin.Maui.Spine.Authentication.Microsoft`, `Plugin.Maui.Spine.Authentication.Passkeys`, `Plugin.Maui.Spine.Biometrics.Core`, `Plugin.Maui.Spine.Biometrics`, `Plugin.Maui.Spine.Purchases`, `Plugin.Maui.Spine.Purchases.RevenueCat` | `net10.0-android`, `net10.0-ios`, `net10.0-maccatalyst`, `net10.0-windows10.0.19041.0` |
| `Plugin.Maui.Spine.Svg.Icons`, `Plugin.Maui.Spine.Controls.Avatar.Core`, `Plugin.Maui.Spine.AI.Functions`, `Plugin.Maui.Spine.Common`, `Plugin.Maui.Spine.Server`, `Plugin.Maui.Spine.Server.Authentication`, `Plugin.Maui.Spine.Server.Purchases`, `Plugin.Maui.Spine.Server.AI`, `Plugin.Maui.Spine.Server.AI.Assets`, `Plugin.Maui.Spine.Server.Messaging`, `Plugin.Maui.Spine.Server.Messaging.AzureStorage`, `Plugin.Maui.Spine.Server.Messaging.ServiceBus`, `Plugin.Maui.Spine.Server.AzureFunctions` | `net10.0` |

<!-- /generated:frameworks -->

Platform minimums: Android API 21 (API 23 with `Plugin.Maui.Spine.PushNotifications`, which Firebase requires and the package's build checks in the app, with `Plugin.Maui.Spine.Scanner` and `.Scanner.Core`, which CameraX requires, with `Plugin.Maui.Spine.Biometrics.Core` and `.Biometrics`, which read whether a screen lock is set, and with `Plugin.Maui.Spine.Authentication.Google`, which Credential Manager requires), iOS 15, Mac Catalyst 15, Windows 10 17763.

## Feature availability

Some features depend on the platform or the device. Spine answers the question the same way everywhere, so an app can hide or adapt the UI for a feature that would do nothing:

- **`IsSupported`**: the platform and the device can do this at all. Fixed for the app's lifetime, synchronous, cheap, and it never asks the user for a permission. A static property on the static or attached-property class, an instance property on a service.
- **`IsEnabled`**, or an existing specific name such as `AreActivitiesEnabled`: a state the user or the system can change while the app runs (Live Activities switched off in Settings, Reduce Motion). Read it when you need it. It is never folded into `IsSupported`; a permission has its own status, such as `IPushNotificationService.Status`.

| Feature | Supported | Enabled now |
|---|---|---|
| [Motion](motion.md#platforms) | `Motion.IsSupported` | `Motion.IsEnabled` (not under Reduce Motion) |
| [Haptics](haptics.md#platforms) | `Haptics.IsSupported` | |
| [Remote and keyboard focus](key-focus.md#platforms) | `KeyFocus.IsSupported`; `KeyPress.IsSupported` for a page that takes keys | |
| [FitLabel](fit-label.md#platforms) | `FitLabel.IsSupported` | |
| [Fading edges](scroll-fade.md#platforms) | `ScrollFade.IsSupported` | |
| [Materials](materials.md#platforms) | `Material.IsSupported(MaterialKind)` | |
| [Scanner](barcodes.md#platforms) | `BarcodeScannerView.IsSupported` | `IsTorchSupported` per camera, once it runs |
| [Search index](searchable-items.md#platforms) | `ISearchIndex.IsSupported` | |
| [Widgets](widgets.md#platforms) | `IWidgetService.IsSupported` | |
| [Live Activities](widgets.md#platforms) | `ILiveActivityService.IsSupported` | `ILiveActivityService.AreActivitiesEnabled` |
| [Controls](widgets.md#platforms) | `IControlService.IsSupported` | |
| [Push](push-notifications.md#permission-tags-registration) | `IPushNotificationService.IsSupported` | `IPushNotificationService.Status` |
| [Local notifications](push-notifications.md#local-notifications) | `ILocalNotificationService.IsSupported` | |
| [Speech](speech.md) | `ISpineSpeech.IsSupported` | |
| [Voice](voice.md) | `IVoiceAudio.IsSupported` | |
| [Colour picker](pickers.md#colorpicker) | `ColorPicker.IsSupported` (iOS and Mac Catalyst) | |
| [Biometrics](biometrics.md#in-code) | No `IsSupported`: `IBiometricAuth.GetAvailabilityAsync()` answers with the kind, whether it is enrolled and whether the device has a passcode | |
| [Background tasks](background-tasks.md) | Every platform; `IBackgroundTasks.RunsWhileClosed` says whether the system runs them while the app is closed | |

## Build assets in the packages

These packages carry MSBuild files that run in the consuming app's build, imported automatically through `buildTransitive/`:

| Package | What its build files do |
|---|---|
| `Plugin.Maui.Spine` | Adds `UseSpine` to the project's global usings (`SpineGlobalUsings=false` turns that off, here and in `.Widgets` and `.PushNotifications`). Writes `SpineModules.g.cs` into the app: a `[ModuleInitializer]` that hands each referenced package's registration to `UseSpine()` (from the `SpineModule` items below). Only in an app project; `SpineGenerateModuleRegistrations=false` turns it off. The same initializer names the app's assembly, where `UseSpine()` looks for pages. Writes `SpineXmlns.g.cs` into every project with XAML: one `XmlnsDefinition` per XAML namespace of the referenced Spine packages (from the `SpineXmlns` items below; `SpineGenerateXmlns=false` turns it off), then the project's own: `RootNamespace`, one per folder with a XAML file and the `SpineAppXmlns` items (`SpineGenerateAppXmlns=false` turns those off). Nests each page's `*.View.xaml` and `*.ViewModel.cs` under its code-behind in the IDE (`SpinePageNesting=false`), and embeds the string documents in `Resources/Strings/` (`SpineEmbedStrings=false`) |
| `Plugin.Maui.Spine.Widgets`, `.PushNotifications`, `.BackgroundTasks`, `.Biometrics`, `.Biometrics.Core`, `.Controls.AnimatedLabel`, `.Controls.Avatar`, `.Controls.DataGrid`, `.Controls.Highlight`, `.Controls.MeshBackground`, `.Scanner`, `.Scanner.Core`, `.Images`, `.AI`, `.Speech`, `.Voice`, `.Authentication`, `.Authentication.Microsoft`, `.Purchases`, `.Settings` | Declare their `SpineModule` in `<PackageId>.props` |
| Every package with types for XAML (the controls, `.Svg`, `.Images`, `.Barcodes`, `.Scanner`, `.Scanner.Core`, `.Purchases`, `.Authentication`, `.Biometrics`, `.Speech`, `.AI`, `.Widgets`) | Declare their XAML namespace as a `SpineXmlns` item in `<PackageId>.props` |
| `Plugin.Maui.Spine.Common` | Gives the layout generator the project's `*.layout.xml`, `*.resources.xml` and `Strings/strings*.xml` as additional files, in a project that has a layout file and in no other (`SpineLayouts=false` turns the search off); writes the app's iOS entitlements file once from the `SpineEntitlement` items the other packages contribute, and one partial `Info.plist` with `UIBackgroundModes` and `BGTaskSchedulerPermittedIdentifiers` from the `SpineBackgroundMode` and `SpineBackgroundTaskIdentifier` items, merged with the app's own; and one partial `Info.plist` with `CFBundleURLTypes` from the `SpineUrlScheme` items, beside the app's own entries |
| `Plugin.Maui.Spine.Widgets` | Compiles the WidgetKit extension and the bridge framework with `swiftc` on iOS; generates the manifest overlay and provider metadata on Android |
| `Plugin.Maui.Spine.PushNotifications` | Contributes the `aps-environment` entitlement, with the value the provisioning profile allows; has the app's module initializer add the remote-notification delegate methods before `Main` on iOS and Mac Catalyst (a `SpineModuleStartup` item; `SpinePushNotificationsInstall=false` turns it off); compiles the Notification Service Extension on iOS when `SpinePushNotificationsImages` is on |
| `Plugin.Maui.Spine.Svg` | Embeds the SVG files under `Resources\Svg` in the app (`SpineEmbedSvg=false` turns it off), and writes `SpineAppIcons.g.cs` into the app: an `AppIcons` class with a constant for each SVG the app embeds or ships as a `MauiImage` (`SpineAppIcons=false` turns it off) |
| `Plugin.Maui.Spine.Versioning` | Sets the app's versions before the project file is read: `ApplicationDisplayVersion`, `ApplicationVersion`, `Version`, `AssemblyVersion`, `FileVersion`, `InformationalVersion`, each only when the project does not set it ([Versioning](versioning.md)). Reads the commit count from git before the manifests and the assembly attributes are written, and on Windows refreshes the app manifest's version. In `build` only, so it versions the project that references it |
| `Plugin.Maui.Spine.Svg.Icons` | Keeps the assembly in a trimmed build (`.Svg` finds it by name), and gives the set's SVGs to the main package's build for `SpineShortcutIcon` |
| `Plugin.Maui.Spine.Authentication` | Adds the `com.apple.developer.applesignin` entitlement when the app sets `SpineSignInWithApple=true`; on Android, writes the manifest overlay for the browser sign-in's callback from `SpineAuthenticationCallbackScheme` |
| `Plugin.Maui.Spine.Authentication.Microsoft` | Stops an iOS app build whose Info.plist lacks MSAL's `msauthv2` and `msauthv3` query schemes or the `msauth.<ApplicationId>` URL scheme (`SpineMicrosoftCheckInfoPlist=false` skips the check); on Android, writes the manifest overlay for MSAL's callback activity and the brokers |
| `Plugin.Maui.Spine.Authentication.Passkeys` | Contributes the Associated Domains entitlement (`webcredentials:<domain>`) from `SpinePasskeyDomain` on iOS and Mac Catalyst |
| `Plugin.Maui.Spine.Voice` | Contributes the `audio` background mode on iOS when the app sets `SpineVoiceBackground=true`, and the sandbox's audio-input entitlement on Mac Catalyst |
| `Plugin.Maui.Spine.Biometrics.Core` (and so `.Biometrics`) | Stops an iOS app build whose Info.plist lacks `NSFaceIDUsageDescription` (`SpineBiometricsCheckFaceIdUsage=false` skips the check) |
| `Plugin.Maui.Spine.BackgroundTasks` | Contributes `fetch` (and `processing` with `SpineBackgroundTasksProcessing`) and the `<ApplicationId>.spine.refresh` / `.spine.processing` task identifiers on iOS |

The Swift sources ship under `native/` in the packages; nothing has to be added to the app for them. The native steps run only for inner iOS builds on macOS, so a Windows host and design-time builds are untouched.

## Versioning

All packages carry the same version. Releases follow [semantic versioning](https://semver.org/): a `0.x` release may change the API between minor versions; from `1.0` a breaking change means a new major version. Prereleases are `-preview.N`.

Consuming apps should reference every Spine package at the same version:

```xml
<!-- Directory.Packages.props -->
<PackageVersion Include="Plugin.Maui.Spine" Version="0.1.0" />
<PackageVersion Include="Plugin.Maui.Spine.Widgets" Version="0.1.0" />
<PackageVersion Include="Plugin.Maui.Spine.PushNotifications" Version="0.1.0" />
```

How a release is made is described in [Releasing](releasing.md).
