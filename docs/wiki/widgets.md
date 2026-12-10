# Widgets and Live Activities

Spine widgets let an app build a **home-screen widget**, a **Live Activity** and a **Control Center control or Quick Settings tile** from C#, with no Xcode project, no app-specific Swift and no Android platform code. The app builds a small view tree, Spine serializes it, and a generic native renderer draws it — with SwiftUI in a widget extension on iOS and the Mac, with `RemoteViews` in the app's own process on Android, as an Adaptive Card on the Windows widget board.

The reasoning behind the design — why C# cannot run inside a WidgetKit extension, and why a serialized tree is the answer — is in the [Spine.Widgets proposal](../proposals/spine-widgets.md).

<p align="center">
  <img src="images/widget-home-screen.png" width="300" alt="The sample widget on the iOS home screen">
  <img src="images/widget-gallery-medium.png" width="200" alt="The medium family in the widget gallery">
</p>
<p align="center"><sub>The sample widget, built from a C# tree: a timer, a progress bar and a button that runs without opening the app</sub></p>

## Platforms

| Platform | Home-screen widget | Live Activity |
|---|---|---|
| iOS 17+ | ✅ WidgetKit extension built at compile time | ✅ Lock Screen and Dynamic Island (all regions) |
| Mac Catalyst 17+ (macOS 14) | ✅ The same WidgetKit extension, built for the Mac: widgets on the desktop and in Notification Center. Needs a Team ID App Group and a signed build, see [Mac Catalyst](#mac-catalyst) | ❌ ActivityKit does not exist on the Mac: `AreActivitiesEnabled` is `false`, `StartAsync` returns `null`. macOS 26 mirrors an iPhone activity by itself |
| Android 5+ | ✅ `AppWidgetProvider` receivers drawn from the tree with `RemoteViews`; size- and theme-adaptive from Android 12 | ✅ Android 16+ as a **Live Update**: the promoted template, or the Lock Screen tree drawn as on iOS (see [Live Updates](#live-updates)); `StartAsync` returns `null` below |
| Windows 11 | ✅ The widget board (Win+W), for an app packaged as MSIX: Adaptive Cards drawn from the tree by a provider in the app's own process, see [Windows](#windows) | — |

On every platform without an implementation the services are still injectable and every call is a no-op; `IWidgetService.IsSupported` says which you are on.

### What you can build

| Surface | Where it shows | Built from |
|---|---|---|
| **Home-screen widget** | iOS home screen and Today view; Android launcher; the Windows 11 widget board | A [timeline](#the-timeline) of trees, one per family or one [adaptive](#adaptive-trees) tree |
| **Lock-screen accessory** | iOS Lock Screen: a circle, a rectangle, or the line above the clock | The same provider, with trees for the `Accessory…` families; see [Lock-screen widgets](#lock-screen-widgets) |
| **Live Activity** | iOS Lock Screen banner and the Dynamic Island (compact, expanded, minimal); Android 16 status-bar chip and promoted notification | A [`LiveActivityLayout`](#live-activities), updated by the app or by push |
| **Control** | iOS 18 Control Center, Lock Screen and Action button; Android Quick Settings tile | A [`ControlState`](#controls) — a toggle or a button — from an `IControlProvider` |

What every one of them can show is the [tree vocabulary](#the-tree): stacks, text, system-drawn timers, SVG icons, stored pictures, a progress bar, a ring, a sparkline, and buttons that run C# without opening the app. What they cannot show — a bar chart, a custom font, a rotated or clipped shape — the app can still draw itself, as a picture; see [Pictures drawn by the app](#pictures-drawn-by-the-app).

### Families

`Families` on the `<SpineWidget>` item is what the widget offers in the gallery; `WidgetFamily` in C# is how a tree is picked for it.

| Family | iOS | Android | Windows widget board |
|---|---|---|---|
| `Small` | Home screen, a square | 2×2 cells | Small, a strip about 300 × 144 points |
| `Medium` | Home screen, two squares wide | 4×2 cells | Medium, about 300 × 304 |
| `Large` | Home screen, four squares | 4×4 cells | Large, about 300 × 458 |
| `ExtraLarge` | iPad only | 5×4 cells | Large |
| `AccessoryCircular` | Lock Screen, a small circle | Ignored | Ignored |
| `AccessoryRectangular` | Lock Screen, a two- or three-line rectangle | Ignored | Ignored |
| `AccessoryInline` | Lock Screen, one line of text beside the date above the clock | Ignored | Ignored |

On Android the smallest declared family is the widget's minimum size and the largest its maximum; from Android 12 the launcher picks the tree for the size the user resized to. A kind that declares **only** accessory families still appears in the Android picker, as a 2×2 widget drawing its first tree — so declare a lock-screen-only kind knowing that, or give it a home-screen tree too. On the Windows widget board a kind offers the sizes of its families and always medium, where the board adds a new widget; `WindowsFamilies` chooses them instead (see [Windows](#windows)).

## Setup

### 1. Reference and register

```bash
dotnet add package Plugin.Maui.Spine.Widgets
```

```csharp
builder
    .UseSpine(options => options.AddAssembly(typeof(MauiProgram).Assembly));
```

`UseSpine` registers the package: `IWidgetService`, `ILiveActivityService` and `IControlService`, the `[Widget]` and `[Control]` providers in the assemblies `UseSpine` was given, and the route from the widget's open URL back into the app. Call `UseSpineWidgets(o => …)` only to change the options (`OpenWith<TPage>()`, `UseBackgroundRefresh<T>()`, …); before or after `UseSpine` both work, and every call configures the same options instance.

Spine's icons (`W.Icon(SpineIcons.Bell)`) are in `Plugin.Maui.Spine.Svg.Icons`. Neither this package nor the main package references it, so an app that uses them adds that package too.

### 2. Declare each widget to the build

The native side is generated from MSBuild items, not from the attribute — the attribute is C#, and the widget has to exist in the app's bundle or manifest before any C# runs:

```xml
<ItemGroup>
  <SpineWidget Include="next-start"
               DisplayName="Next start"
               Description="The countdown to your next start."
               Families="Small,Medium" />
</ItemGroup>
```

| Metadata | Meaning |
|---|---|
| `Include` | The kind. Must match `[Widget("…")]` exactly. Nothing checks this at startup: a kind with no provider is never built, and a tap on it logs `Opened from widget "…" but no provider is registered for it.` |
| `DisplayName` | The name in the widget gallery. Defaults to the kind. |
| `Description` | The gallery's subtitle. |
| `Families` | `Small`, `Medium`, `Large`, `ExtraLarge`, `AccessoryCircular`, `AccessoryRectangular`, `AccessoryInline`, separated by commas or semicolons. Defaults to `Small`. See [Families](#families). |
| `PreviewImage` | A PNG, relative to the project: the Android picker's picture below Android 15 (from 15 the picker shows the widget itself; see [Picker preview](#picker-preview)), and the screenshot of the Windows widget board's picker. |
| `WindowsFamilies` | Windows only: the widget board's sizes, `Small`, `Medium`, `Large`, instead of those of `Families`. See [Windows](#windows). |

A WidgetKit bundle holds at most ten widgets and Spine reserves one for Live Activities, so nine `<SpineWidget>` items is the limit. Android has the same cap: the package carries nine fixed receivers and the build wires the items to them in declaration order.

On iOS the items become the widget extension; on Android they become manifest entries and the picker's metadata (see [Android](#how-it-maps-on-android)). The properties below are iOS-only except `SpineWidgetsLiveActivities`, `SpineWidgetsBackgroundRefresh`, `SpineWidgetsEnabled` and `SpineWidgetsWindowsClassId`.

| Property | Default | Meaning |
|---|---|---|
| `SpineWidgetsAppGroup` | `group.$(ApplicationId)` | The App Group the app and the extension share. |
| `SpineWidgetsLiveActivities` | `true` | Whether the bundle includes the Live Activity and the app declares `NSSupportsLiveActivities`. On Android: whether the manifest gets the notification permissions a Live Update needs. Set to `true` in the project, it does both for an app with no `<SpineWidget>` at all; see [A Live Activity without widgets](#a-live-activity-without-widgets). |
| `SpineWidgetsFrequentUpdates` | `false` | Declares `NSSupportsLiveActivitiesFrequentUpdates`, which raises the push budget of Live Activities. |
| `SpineWidgetsLiveActivitySmall` | `false` | Declares the small activity family on iOS 18 and later, so CarPlay and the Apple Watch Smart Stack draw `LiveActivityLayout.Small`. See [CarPlay and Apple Watch](#carplay-and-apple-watch). |
| `SpineWidgetsBackgroundRefresh` | `true` | Adds `UIBackgroundModes: fetch` and the task identifier for [background runs](#background-runs); on Android, the alarm receiver. With `Plugin.Maui.Spine.BackgroundTasks` the identifier is that package's instead. |
| `SpineWidgetsMinimumOSVersion` | `17.0` | Deployment target of the extension. |
| `SpineWidgetsExtensionName` | `SpineWidgets` | Bundle name of the appex. |
| `SpineWidgetsCodesignProvision` | *(empty)* | Names the extension's own provisioning profile. Empty means the installed profile whose App ID matches is used. |
| `SpineWidgetsEnabled` | `true` | Set to `false` to build the app without the extension. |
| `SpineWidgetsPush` | `false` | iOS 26's widget push: a server reloads the widgets through APNs without waking the app. **Builds the extension for iOS 26**, so on older iOS the app has no widgets. See [Reloading by push](#reloading-by-push). |
| `SpineWidgetsAssetCatalog` | *(empty)* | An `.xcassets` folder compiled into the extension, for the app's own control symbols. See [Write the provider](#write-the-provider). |
| `SpineWidgetsWindowsClassId` | *(derived from `ApplicationId`)* | Windows: the COM class id of the widget provider. See [Windows](#windows). |

### 3. Give the app the App Group entitlement

The app and the extension talk through an App Group container, so the **app** must carry the entitlement. The extension's own is generated.

```xml
<!-- Platforms/iOS/Entitlements.plist -->
<key>com.apple.security.application-groups</key>
<array><string>group.com.companyname.myapp</string></array>
```

```xml
<PropertyGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'ios'">
  <CodesignEntitlements>Platforms\iOS\Entitlements.plist</CodesignEntitlements>
</PropertyGroup>
```

The build fails with a named error if the group is missing from that file. With no `CodesignEntitlements` at all the build falls back to a generated one that carries only the group.

A sample that uses `<ProjectReference>` rather than the NuGet package also has to import the targets explicitly:

```xml
<Import Project="..\..\src\Plugin.Maui.Spine.Widgets\build\Plugin.Maui.Spine.Widgets.targets" />
```

### 4. Register the extension in the developer portal, for device builds

The extension is a bundle of its own, with its own bundle id — `$(ApplicationId).$(SpineWidgetsExtensionName)` — so Apple wants a separate App ID and a separate profile for it. A device build needs four things, not two:

| | |
|---|---|
| App ID | the app's, with the capabilities the app uses |
| App ID | the extension's, `com.example.myapp.SpineWidgets` |
| App Group | one group, **enabled and assigned on both App IDs** |
| Profiles | one per App ID, each including the device |

Both App IDs need the group. The app alone is not enough: the extension carries the App Group entitlement too, and signing rejects an entitlement the profile does not grant. For the same reason a wildcard App ID cannot be used — wildcards cannot enable App Groups.

Spine copies the extension's profile into the `.appex` before signing. The .NET iOS SDK does not: it embeds a profile in the app bundle only, and an extension contributed through `AdditionalAppExtensions` gets signed without one. Point `SpineWidgetsCodesignProvision` at a profile by name when several match; otherwise the build takes the installed profile whose App ID matches, preferring the one that expires last.

Changing capabilities on an App ID invalidates every profile that includes it — the portal says so when you save. Regenerate and download them again, or the build picks up an invalid one.

### Mac Catalyst

The same `<SpineWidget>` items build a widget extension for the Mac: the extension and the bridge compile against the macOS SDK for Mac Catalyst, and the widgets appear in the widget gallery (right-click the desktop, **Edit Widgets…**). Timelines, pictures, icons, buttons and links work as on iOS. There is no Live Activity.

macOS 15 guards App Group containers more strictly than iOS. A sandboxed app and its extension may use a group only if it is theirs:

- a `group.…` id needs a **provisioning profile** for the app and for the extension that lists the group;
- a `<TeamID>.…` id needs no profile, only a signature from that team.

Without either, macOS blocks the container ("Data Access Blocked") and the widget stays empty. The simplest setup uses the Team ID form on the Mac and keeps `group.…` for iOS:

```xml
<PropertyGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'maccatalyst'">
  <SpineWidgetsAppGroup>ABCDE12345.com.companyname.myapp</SpineWidgetsAppGroup>
  <CodesignKey>Apple Development: Your Name (XXXXXXXXXX)</CodesignKey>
</PropertyGroup>
```

```xml
<!-- Platforms/MacCatalyst/Entitlements.plist; the app is sandboxed on the Mac -->
<key>com.apple.security.app-sandbox</key><true/>
<key>com.apple.security.application-groups</key>
<array><string>ABCDE12345.com.companyname.myapp</string></array>
```

- The extension gets `com.apple.security.app-sandbox` and the group by itself, and is re-signed with the app's identity.
- The build warns when a Mac Catalyst build uses a `group.…` id without `CodesignProvision`, and when it is signed ad hoc, since both leave the widget empty.
- Keep a personal `CodesignKey` out of the repository in `<project>.csproj.user`, which MSBuild imports by itself; the sample does that.
- A Release build is universal (arm64 and x64): each architecture's bundle is built and the SDK merges them. Spine gives both the same App Intents metadata before the merge, since the tool that writes it orders it differently on every run, and signs the merged extension, which the SDK does not.
- Mac Catalyst debug builds register the extension when the app is opened. A build moved or rebuilt elsewhere may leave an old copy registered with the same bundle id; `pluginkit -m -A -D -v | grep <bundle id>` lists them.

### Windows

The same providers, timelines and layout files put the widgets on the Windows 11 widget board (Win+W). Nothing in the app's C# changes; the app has to be packaged.

<p align="center">
  <img src="images/widget-windows-board.png" width="300" alt="The sample widget on the Windows 11 widget board, medium size">
</p>
<p align="center"><sub>The Showcase's sample widget on the widget board: the same tree as on iOS and Android, drawn as an Adaptive Card</sub></p>

The board shows widgets of **MSIX-packaged** apps only: it finds a provider in the package manifest and starts it through COM. An app built with `WindowsPackageType` `None` (unpackaged) gets no widgets and `IsSupported` is `false`.

```xml
<PropertyGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'windows'">
  <WindowsPackageType>MSIX</WindowsPackageType>
  <PackageCertificateThumbprint>…</PackageCertificateThumbprint>
  <AppxPackageSigningEnabled>true</AppxPackageSigningEnabled>
</PropertyGroup>
```

The `<SpineWidget>` items need nothing more. A packaged build adds to the manifest MAUI generates, leaving `Platforms/Windows/Package.appxmanifest` as it is:

- **A COM server class:** the app's own exe, started with `-RegisterProcessAsComServer`. The class id is derived from `ApplicationId`, so it stays the same from build to build; `SpineWidgetsWindowsClassId` sets another.
- **The `com.microsoft.windows.widgets` app extension**, with one definition per item: its kind as the id, `DisplayName`, `Description`, and the board's sizes. They follow `Families`, plus medium, since the board adds a new widget at medium and greys out **Add widget** for one without it. `WindowsFamilies` chooses them instead:

```xml
<!-- A leaf drawn for a square: on the board at medium only, which is near square; its small is a low strip. -->
<SpineWidget Include="today" Families="Small,AccessoryCircular" WindowsFamilies="Medium" />
```

  A `WindowsFamilies` without `Medium` builds with a warning, since the board cannot add that widget.
- **The board's icon and screenshot** for the widget: the app's logo, or `PreviewImage` when the item has one, the same picture Android's picker shows.

**Signing.** Windows installs an MSIX only when it trusts the certificate it is signed with. For the Store, Partner Center signs. For sideloading on your own machine, make a test certificate whose subject is the manifest's `Publisher`, and trust it once from an elevated PowerShell:

```powershell
$cert = New-SelfSignedCertificate -Type Custom -Subject "CN=Spine Showcase Test" -KeyUsage DigitalSignature `
  -FriendlyName "Spine Showcase widget test" -CertStoreLocation Cert:\CurrentUser\My `
  -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3", "2.5.29.19={text}")
Export-Certificate -Cert $cert -FilePath SpineShowcaseTest.cer
Import-Certificate -FilePath SpineShowcaseTest.cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople   # elevated
```

Set `PackageCertificateThumbprint` to `$cert.Thumbprint`, preferably in `<project>.csproj.user`. Then install the package from `AppPackages\`:

```powershell
Add-AppxPackage .\AppPackages\<App>_<version>_x64_Debug_Test\<App>_<version>_x64_Debug.msix
```

**The version.** An MSIX version is four parts of at most 65535, so a packaged app's manifest gets `FileVersion` (`0.26.1123.1595`) from `Plugin.Maui.Spine.Versioning` instead of the app's `0.261123.1595`; see [versioning](versioning.md). Windows refuses to install a different build under the same version. A rebuild of the same commit needs `-p:SpineMsixVersion=0.26.1123.1596`.

### Build requirements

- **macOS with Xcode for iOS and Mac Catalyst.** The extension and the bridge are compiled with `swiftc` during the iOS and Mac Catalyst builds (a few seconds); everything else is untouched. The Android build needs nothing beyond the SDK and runs on any host.
- **A real App Group in the provisioning profile** for device and TestFlight builds, on both App IDs — see [above](#4-register-the-extension-in-the-developer-portal-for-device-builds). Simulator builds sign ad hoc and need no identity — the targets set `CodesignKey=-` themselves when none is configured.
- **App Store uploads** need `UIRequiredDeviceCapabilities` = `arm64` in the extension's Info.plist, or App Store Connect rejects the build with ITMS-90502 ("has a 64-bit architecture slice"). The build script writes it for iOS (not for Mac Catalyst); the push-notification service extension carries it too.
- Only iOS and Mac Catalyst **inner** builds (those with a `RuntimeIdentifier`) run the native step. Design-time builds, other platforms and Windows hosts skip it entirely.
- **Release builds carry the widgets' debug symbols.** The extension and the bridge are compiled with debug info, stripped, and their dSYMs — `SpineWidgets.appex.dSYM` and `SpineWidgetBridge.framework.dSYM` — land beside the app's in the archive, so a crash in a widget is symbolicated like one in the app.

## Building a widget

The trees below are written with `W.*` in C#. The same tree can be written as an XML file bound to a model, which a source generator turns into these calls at build time: see [widget-layout-files.md](widget-layout-files.md), the better choice for a tree that is more than a picture or two. Its section "Moving a widget from C# to a file" is how two of the apps replaced their C# trees without changing the JSON.

### Previewing in the app

`WidgetPreview` draws a tree or a Live Activity inside the app, at the size of the place it is shown, so a layout can be checked without a build and a run per surface:

```xml
<widgets:WidgetPreview Activity="{Binding Layout}" Place="IslandCompact" Platform="Android" />
<widgets:WidgetPreview Tree="{Binding Tree}" Family="Medium" IsDark="True" />
```

`Place` is `LockScreen`, `IslandExpanded`, `IslandCompact`, `IslandMinimal`, `CarPlay` (the activity's `Small`), `Notification` (Android's Live Update: its text, then the tree) or `HomeScreen` (a widget at `Family`). The preview draws from the JSON the platforms get, with shared nodes put in and the overrides for `Platform` and the place applied, the app's icons and stored images included; `Notes` is what `Explain()` says there. It is drawn with MAUI views, close to SwiftUI's and RemoteViews' layout without being either: the real surface still has the last word. The Showcase's *Layout preview* page shows every place and size of a layout at once.

A provider is a class with `[Widget]`. It is constructed through DI on every refresh, so inject services the way a view model does.

```csharp
[Widget("next-start")]
public sealed class NextStartWidget(IRaceService _races, IWidgetService _widgets) : IWidgetProvider
{
    public async Task<WidgetTimeline> BuildTimelineAsync(WidgetContext context, CancellationToken cancellationToken)
    {
        var start = await _races.NextStartAsync(cancellationToken);

        return WidgetTimeline
            .Single(new Dictionary<WidgetFamily, WidgetNode>
            {
                [WidgetFamily.Small] = W.VStack(6,
                    W.Text("Next start").Caption().Secondary(),
                    W.Timer(start.Time).Title().Bold().Color(WidgetColor.Green)),

                [WidgetFamily.Medium] = W.VStack(6,
                    W.HStack(W.Icon("figure.run", WidgetColor.Green), W.Text(start.Event).Headline().Bold(), W.Spacer()),
                    W.Text(start.Class).Caption().Secondary(),
                    W.Timer(start.Time).Title().Bold()),
            })
            .Refresh(TimeSpan.FromMinutes(30))
            .OpenUrl(_widgets.LinkFor(context.Kind));
    }
}
```

### The tree

`W` builds every node; each call returns a node, so a tree reads the way it renders.

| Node | Renders as |
|---|---|
| `W.VStack` / `W.HStack` / `W.ZStack` | Stacks, with optional spacing in points |
| `W.Text(string)` | A run of text |
| `W.Timer(until, prefix)` | A countdown the **system** redraws every second, with optional text in front of it |
| `W.Relative(date, compact, prefix, rounded, ago)` | Relative text ("3 min ago"), also system-drawn. `ago` gives "now", then "3 minutes ago"; `rounded` gives whole minutes, then hours and minutes (see [Choosing a time node](#choosing-a-time-node)) |
| `W.Icon(name, color, size)` | A monochrome SVG named after the symbol, tinted with the color (see [Icons](#icons)); an SF Symbol of that name is the fallback on iOS |
| `.LineWidthScale(3)` / `.RoundLineEnds()` on an icon | Heavier lines and round ends for the icon's SVG, as `SvgImageSource` has them in the app: a trend arrow beside a large value |
| `W.Image(assetId, height)` | A bitmap the app stored with `StoreAssetAsync` |
| `W.Progress(value, color)` | A linear bar, 0 to 1 |
| `W.Ring(value, color, size)` | A share (0 to 1, null for unknown) as a ring: a faint track all round, the value clockwise from 12 o'clock. Put it in a `ZStack` with a text for the number. SwiftUI draws it; Android draws it as a picture |
| `W.Sparkline(points, from, to, step, color, height)` | A line through values over time, drawn by the platform, with an optional target band, a fading area and a dot on the last value. It is small enough to push to a Live Activity. See [Sparklines](#sparklines) |
| `W.Spacer()` / `W.Divider()` | Flexible space, separator |
| `W.Button(actionId, child)` | A tappable child that sends `actionId` to the provider (see [Buttons](#buttons)) |
| `W.Adaptive(fallback, trees)` | A different subtree per family inside one tree (see [Adaptive trees](#adaptive-trees)) |
| `W.Use(name, height)` | A Live Activity layout's shared node, at its own height (see [Shared nodes](#shared-nodes)) |

A stack takes `.Expand()` (or `.Fill()`, the same), which gives it an equal share of its parent's axis instead of the
width of its content: three expanded stacks in a row are three equal columns, the shape of every scoreboard, and they
come out the same on both platforms.

**Alignment.** A stack lines its children up across its axis with `.Alignment(…)`:

| Stack | `WidgetAlignment` | Default |
|---|---|---|
| `VStack` | `Start`, `Center`, `End` (leading, centre, trailing) | `Start` |
| `HStack` | `Start`, `Center`, `End` (top, middle, bottom), `Baseline` | `Center` |
| `ZStack` | `Center`, `Start`, `End`, `Top`, `Bottom`, `TopStart`, `TopEnd`, `BottomStart`, `BottomEnd` | `Center` |

`.CenterItems()` is `.Alignment(WidgetAlignment.Center)` on a VStack: a ring with its label above and its time below,
all on the ring's centre. One child of a VStack is placed on its own with `.HorizontalOptions(WidgetLayoutOptions.Center)`
(`Start`, `Center`, `End`, `Fill`), as MAUI's `HorizontalOptions`: a centred line under a leading column needs no spacers
either side. `Fill` stretches it across the column (Android 12 and later). A child of an HStack or a ZStack keeps to its
stack's alignment; iOS cannot place one child there without growing the whole stack. Text lines are aligned within the
text's own width with `.HorizontalTextAlignment(…)`, as MAUI's property; `.Centered()` and `.Trailing()` are the same.

An `HStack` takes `.Evenly()`, which leaves the same space at its ends as between
its children, the children at their own width: two ring tiles spread 1-*-1-*-1 rather than as two columns, whose gaps
come out 1-2-1. `.AlignBaselines()` (`.Alignment(WidgetAlignment.Baseline)`) lines an HStack's text up on the first baseline instead of
centring it: a 15-point name and a caption-sized age beside it, centred, sit about a point off each other's line. On
Android the children without text then keep to the top. Regions of a Dynamic Island are laid out by the system and
cannot share a baseline; text that must is put in one region.

Text-like nodes take fluent styling: `.LargeTitle()`, `.Title()`, `.Headline()`, `.Body()`, `.Caption()`, `.Bold()`, `.FontDesign(TextDesign.Rounded)`, `.FontSize(points)`, `.Trailing()`, `.SingleLine()`, `.Secondary()`, `.Color(…)`, `.Centered()`.

**MAUI's names.** The same nodes and settings also go by the names a MAUI developer knows, and write exactly the same JSON:

| MAUI-style | Same as |
|---|---|
| `W.Label(text)` | `W.Text(text)` |
| `W.Elapsed(since, ElapsedFormat.Ago)` (`Precise`, `Clock`, `Minutes`, `Ago`) | `W.Relative(since, compact:, rounded:, ago:)` |
| `W.Countdown(until, prefix)` | `W.Timer(until, prefix)` |
| `.Spacing(8)` | the spacing argument, `W.VStack(8, …)` |
| `.TextColor(color)` on text, `.Tint(color)` on an icon, ring, progress bar or sparkline | `.Color(color)`, the `color` argument |
| `.FontSize(TextRole.Caption)` | `.Caption()` |
| `.FontAttributes(WidgetFontAttributes.Bold \| WidgetFontAttributes.Italic)` | `.Bold()`, and italics, which are new |
| `.MaxLines(2)`, `.ShrinkToFit(0.7)` | `.MaxLines(1).ShrinkToFit(0.7)` is `.SingleLine(0.7)` |

Italics are drawn on both platforms, on Android only on plain text (a span; a clock cannot take one). `ShrinkToFit` is iOS only. A stack skips a `null` child, so `W.HStack(value, hasGraph ? graph : null)` needs no branches. Stacks take `.Padding(…)`, `.Background(…)` and `.CornerRadius(…)` (see [Backgrounds and boxes](#backgrounds-and-boxes)). Any node takes `.Margin(…)` and `.Pending()` (see [Buttons](#buttons)). Each call returns a new node, so a styled node can be reused.

**A system-drawn time takes all the width it is offered**, and draws its digits from the leading edge, so spacers either side cannot centre it and a label beside it cannot be centred with it. `W.Timer(start, prefix: "Face-off in ")` makes the label and the digits one text, and `.Centered()` centres it in the width it takes. `.Centered()` is alignment only — it claims no width — so a centred node in a Dynamic Island's centre region does not squeeze the regions beside it. `.Trailing()` is the same toward the trailing edge: `W.HStack(W.Text(name), W.Spacer(), W.Relative(at, ago: true).Trailing())` puts the name top left and the age top right, as a card does. Without it the age's digits start from the leading edge of the width it took, next to the name. In the expanded island's narrow trailing region a long age such as "för 3 minuter sedan" wraps and meets the island's rounded corner. `.SingleLine(minimumScale)` keeps it on one line: the text shrinks to as little as that share of its size (0.7 by default) and is cut off with an ellipsis past it. Android cannot size a widget's text to fit and only keeps it on one line. A row that should keep its full size fits better in `ExpandedBottom`, which spans the whole width.

There is no shorter self-updating age, such as "2 min sedan": iOS writes the units' full names in every live format a widget can use (`.reference`, `.offset`), and the relative style's short form ("2 min, 5 sek") counts seconds.

`WidgetColor` is either one of the platform's semantic colors (`Primary`, `Secondary`, `Accent`, `Surface`, `OnAccent`, `Green`, `Red`, `Orange`, `Yellow`, `Blue`), which adapt to light and dark, or a fixed value from `WidgetColor.FromHex("#2E8B57")` (or `#AARRGGBB` with alpha) / `WidgetColor.From(mauiColor)`. Prefer semantic colors for anything but a brand accent — a fixed color is a fixed color in dark mode too. A color of the app's own that should change with the appearance is a pair, as MAUI's `AppThemeBinding`: `WidgetColor.Pair("#1C1C1E", "#FFFFFF")`, light then dark. iOS resolves it in the appearance it draws in (the dark one on a dark Lock Screen, as semantic colors); Android sets both from Android 12 and lets the launcher or the notification switch, and picks the current one below 12. It travels as `"#1C1C1E/#FFFFFF"`, which an app built with an older Spine reads as `Primary`.

How the renderers lay the tree out, so a design can be planned before it is run:

- **`VStack` aligns its children to the leading edge, `HStack` centers them vertically, `ZStack` centers them, unless `.Alignment(…)` says otherwise.** A ZStack is as wide as its content on both platforms, the full width with a background. A `W.Spacer()` in a stack is how something is pushed to the far edge. The default spacing is 4 points; Android applies spacing from Android 12.
- **Text roles are the platform's type ramp**: `LargeTitle` is SwiftUI's `.largeTitle` and 28 sp on Android, `Title` `.title2` and 22 sp, `Headline` `.headline` and 16 sp, `Body` `.body` and 14 sp, `Caption` `.caption` and 12 sp. A role follows the user's text size on both platforms; `.FontSize(points)` fixes it instead. There is no custom font.
- **`.FontDesign(TextDesign.Rounded)` draws the text in SF Pro Rounded**, as Health and Fitness show their values; `Monospaced` and `Serif` are there too. iOS only: `RemoteViews` cannot set a typeface, so Android draws the default. `.FontSize(points)` replaces the role's size with a fixed one (sp on Android), for a region with an exact amount of room such as the Dynamic Island's; a role follows the user's text size and is the better choice anywhere else.
- **`W.Icon` is 18 points square on iOS and 20 dp on Android** unless it is given a `size`, tinted with its color. The SVG is rasterized at 128 px, sharp up to about 40 points on a 3x screen. Android resizes the icon from Android 12; below it the icon stays 20 dp.
- **`W.Image` keeps its aspect ratio.** With a `height` it is scaled to that height; without one it is scaled to fit the room it is offered. See [Images](#images).
- **The tree is the whole widget.** iOS gives it the system's content margins; Android pads it by 16 dp and centers it vertically. Nothing is drawn outside the tree except the [surface](#backgrounds-and-boxes).

### Sparklines

`W.Sparkline` draws a line through values over time, such as the last hour of a reading, a price or a queue. The platform draws it from the values, so unlike a picture made with `StoreAssetAsync` it can travel in a server's push to a Live Activity.

```csharp
var graph = W.Sparkline(readings.Select(r => (r.Time, r.Value)), now.AddHours(-1), now, TimeSpan.FromMinutes(1), Teal, height: 56)
    .Band(3.9, 10, above: Amber, below: Coral)   // the line takes these colours outside the target band
    .Area()                                       // a soft fill under the line, fading downwards
    .Dot()                                        // the last value marked, in its colour
    .Scale(2, 14);                                // the same scale as the app's own chart
```

- **The axis is even.** The points are put one value per `step`, from `from` to `to`, keeping the latest of each step. A step with no point is bridged, and so is a short run of them (up to a tenth of the steps, at least two), so a reading that came a little early or late leaves no hole. A longer run, such as a sensor that was off, breaks the line. With no `step`, the span is cut into 60. `W.Sparkline(values)` takes plain values spread across the width instead.
- **It is compact.** Values are rounded to a hundredth of their range, finer than the line is wide, and times are not repeated per point. An hour at one value a minute takes just under 500 bytes of the 4 KB a Live Activity push may carry, and at one value every five minutes about 250. Three graphs in one layout, on the Lock Screen, in the expanded island and in CarPlay, fit with the rest of a card.
- **It is drawn smooth but true.** The curve is a monotone cubic, so it never swings above or below the values around it. The vertical scale fits the values with 15 % room above and below, so the graph is relative. The band does not stretch the scale. It colours the line, and `shaded: true` also draws it faintly behind the line, wherever it falls.
- **One scale for one subject.** `.Scale(min, max)` fixes the value at the bottom and top edges, so the Lock Screen, the expanded island, CarPlay and the app's own chart put a value at the same height whatever the last hour held. A value outside the scale widens it rather than leaving the graph. Give every graph of the subject the same `min`, `max` and `step`.
- **Colour by value.** Inside the band, or without one, the line is `color` (the accent when null). Above the band it is `above` and below it `below`; each defaults to `color`. The curve is split where it crosses an edge of the band, so each colour ends in a cut square to the line rather than a horizontal one. The area under the line takes the line's colour, softened over about 10 points so a change of colour fades across rather than cutting. It is strongest at the height of the line's highest point and fades slowly downwards to clear at the bottom, and it is drawn only under the line. Past the line's two ends it reaches 2 points further and fades out over 4. The dot takes the colour of the last value.
- **The area is a picture.** The extension draws the area into an image (`ImageRenderer`), and the platform only shows that image. The iPhone's Lock Screen (iOS 27) draws nothing of a gradient mask, nor of a gradient whose colours are all translucent, and it drew a gradient filled path cut off under the line. It also crushes translucent pixels towards black. The Dynamic Island and the simulator drew all of them, so check a graph on a phone. In the island, which is always black, the area is blended onto black beforehand and drawn opaque. The Lock Screen darkens the dim shades of the picture (a share k of the line's colour shows as about k^1.6). The island and CarPlay draw them as they are, so they apply the same curve themselves and all three look alike.
- **Edges.** The last value sits on the graph's trailing edge, so the graph ends where text aligned to the same edge ends; its dot, and the area's fade, reach over by a few points into the margin. With an area the line starts 2 points in from the leading edge, which leaves room for the fade. In the Dynamic Island, which clips its regions, and on Android, whose picture cannot reach over, the dot stays inside.
- **Size.** The line fills the width it is offered, at `height` points (48 by default), on both platforms. Android draws it as a picture of its column's width, worked out from the widget's size or the notification's width through the tree's padding, margins, spacing and `Expand` shares; where that width cannot be known (beside a text, whose width is only known once drawn) it is `Aspect` times as wide as it is high (3 by default), at the end of its column, where the iOS line ends. `.MaxAspect(4)` caps the width on both. A notification is measured in the orientation it is posted in. Android's Live Update template draws the first one as its large icon, and the `Layout` presentation draws it in the tree.

### Parts

A node can say what it is in a Live Activity with `.Part(ActivityPart.…)`: `Subject` (who or what it is about), `Value`, `Symbol` (a mark beside the value), `Detail`, `Time`, `Graph`, `Progress`. Parts place nothing: every region is laid out as written. They give meaning where layout cannot:

- **Android's notification text**, when the layout gives no `Android` text: the title is the subject, the value and the symbol, the text the detail, the chip the value and the symbol, the chronometer the time, the large icon the graph. A text part says its text, an icon its `.AltText("↘")`, a stack its texts in order. Without parts the title is still guessed from the tree's texts, as before.
- **What a screen reader says** (see [Accessibility](#accessibility)).

`Explain()` warns when two nodes of a region are the same part, and on Android when an activity has neither notification text nor a subject or value part.

### Accessibility

A widget or a Live Activity's region reads as **one sentence** to VoiceOver and TalkBack: its texts and the descriptions of its icons and pictures, in order. A `.Description("…")` on the root replaces that sentence; on any other node it is what that node says, as MAUI's `SemanticProperties.Description`. `.Decorative()` leaves a node out, as MAUI's `IsInAccessibleTree="False"`.

```csharp
W.Icon(SpineIcons.ArrowDownRight).LineWidthScale(3).RoundLineEnds().Description("sjunker")
W.Image(team.LogoAsset).Decorative()                    // the team's name is beside it
W.Sparkline(lastHour).Description("stiger från 6,7 till 9,3 senaste timmen")
```

iOS combines each region into one element (`accessibilityElement(children: .combine)`), except a region with a button, which stays apart so the button can be reached. Android puts the sentence on the root view's content description; icons and pictures are not in the accessibility tree on their own. A graph or a ring means nothing to a screen reader until the app says what it shows, so `Explain()` names every icon, picture, sparkline or ring with neither a description nor `Decorative`.

### Overrides by platform, place and size

One tree serves every platform and place. Where one of them needs something else, a node says so with `.On(…)`, which writes a small patch of that node's own properties; the renderer applies the ones that match where it draws:

```csharp
W.Label(value).FontSize(40).On(WidgetPlatform.Android, n => n.FontSize(36))
W.Elapsed(at, ElapsedFormat.Ago).On(WidgetPlace.Notification, n => n.Hidden())
W.Label(names).On(WidgetFamily.Small, n => n.MaxLines(1))
W.Label(note).On(WidgetPlatform.iOS, WidgetPlace.LockScreen, n => n.Italic())
W.Label(text).On(null, null, null, minVersion: 18, n => n.Bold())   // iOS 18 / Android 18 and later
```

- **Where:** `WidgetPlatform` (`iOS`, `Android`, `Windows`), `WidgetPlace` (`HomeScreen`, `LockScreen`, `Island`, `Notification`, `StatusChip`, `CarPlay`, `Watch`, combined with `|`), a `WidgetFamily`, a lowest OS version. Every condition given must hold. A Live Activity's Lock Screen tree is drawn on `LockScreen` on iOS and on `Notification` on Android; its island regions on `Island`; `Small` on `CarPlay` and `Watch`. A widget's lock-screen sizes are on `LockScreen`, the rest on `HomeScreen`.
- **Order:** several `.On` apply in the order they were added, and the last one wins. An override changes the node's own properties, never its children; a place that needs other children gets a tree of its own.
- **`.Hidden()`** leaves a node out. `.Hidden(false)` keeps one that Spine would leave out: Android's drawn notification leaves out the age or timer its header already counts, unless that node says `.On(WidgetPlace.Notification, n => n.Hidden(false))`, and drops the root's padding unless an override for the notification sets padding.
- **On the wire** an override is `"on":[{"when":{"platform":"android"},"set":{"size":36}}]`, only on the nodes that have one. An app built with an older Spine ignores the key and draws the tree as written.

`layout.Explain(WidgetPlatform.Android)` (and `tree.Explain(platform, place, size)`) lists what a platform will draw differently from the tree: the overrides that apply, the nodes left out, Spine's own rules for the place, and what the platform cannot draw as written (baselines on Android, the rounded design, shrinking, clocks for `Ago`). Spine logs it at Debug level when a Live Activity starts.

### Backgrounds and boxes

A stack can carry a box — padding, a background color, rounded corners — which is what a card, a label or a rounded logo is built from. The sample widget's button is one:

```csharp
W.Button("bump", W.HStack(W.Text("Bump").Caption().Bold().Color(surface))
    .Background(mint).Padding(6).CornerRadius(8))
```

Padding and margin take MAUI's `Thickness`: one value for every side, `(horizontal, vertical)`, or `(left, top, right, bottom)`, where left and right are the start and end of the line, so a right-to-left language mirrors them. Padding is on stacks, inside their background; margin is on any node, outside its background.

```csharp
W.HStack(W.Use("title")).Padding(10, 6)        // 10 at the sides, 6 above and below
W.VStack(value, unit).Padding(16, 10, 16, 6)   // a little less at the bottom
W.Text(note).Caption().Margin(0, 4, 0, 0)      // 4 above the note
```

Uneven padding travels as `insets` beside `padding`, which then holds the smallest side: iOS reads `padding` as a number, and an app built with an older Spine would fail to read the whole layout if it were a list, whereas it ignores `insets` and draws the smallest padding all round. A margin is a key of its own, `margin`, which older apps ignore. On Android below 12, where RemoteViews cannot set a margin, the node sits in a frame padded by it; that frame does not take a filled stack's share of a row.

The surface under the whole tree is colored from the timeline, and for a Live Activity from the layout:

```csharp
WidgetTimeline.Single(tree).Background(WidgetColor.FromHex("#1B5E3F"));
new LiveActivityLayout { LockScreen = tree, Background = WidgetColor.FromHex("#1B5E3F") };
```

A widget's surface can also be a gradient, with a picture over it:

```csharp
WidgetTimeline.Single(tree)
    .Background(new WidgetGradient([green, mint], WidgetGradientDirection.Diagonal))
    .BackgroundImage("cover.png");   // stored with IWidgetService.StoreAssetAsync
```

The Showcase's *Spine picture* widget is one, and its remote widget gets a gradient from the server.

An entry can carry a surface of its own, a `WidgetSurface`, which the platform switches to at the entry's date together with its tree — a holiday picture from midnight, another color once an event has started — without the app running:

```csharp
var timeline = new WidgetTimeline().Background(paper);             // every entry without its own
timeline.Add(today, Page(today));
timeline.Add(midsummerEve, Page(midsummerEve), new WidgetSurface(paper, "midsummer.png"));
timeline.Add(midsummerEve.AddDays(1), Page(midsummerEve.AddDays(1)));
```

`WidgetSurface` takes a color or a gradient, each with an optional picture, or a picture alone. The main sample's widget switches to a gradient of its own when its countdown reaches zero.

- **Only stacks take a box.** Put a text or an image in a `W.HStack` to give it one.
- **A stack with a background fills the width it is offered**, except inside a `W.HStack` or a button, where it wraps its content — the same on both platforms, so a label in a row stays a label.
- **A gradient replaces the color, and the other way round.** The picture goes over either, scaled to fill and cropped at the edges; the color or gradient shows through a transparent picture, and in its place until one is stored.
- **An entry's surface replaces the timeline's whole surface** — color, gradient and picture alike — for as long as the entry is shown. A `WidgetSurface` with only a picture draws it over the platform's widget background, not over the timeline's color, so repeat the color or gradient in it to keep them. An entry added without one, or with `null`, is drawn on the timeline's surface, so a timeline that never passes one looks as it always has. The entries of a remote source's document follow the same rule, over the surface that document's timeline gets.
- **Store an entry's picture before the timeline is written.** The platform switches to the entry while the app may not be running, so the picture has to be in the store already; until it is, the entry's color or gradient shows in its place, as for the timeline's own picture.
- **The switch is as punctual as the entry's.** iOS switches at the entry's date. Android redraws at an inexact alarm there, which Doze can hold back by some minutes, and the new surface arrives with it.
- **On Android the gradient and the picture are bitmaps** in views behind the tree, clipped to the rounded corners from Android 12. The picture is scaled to at most 1024 pixels on its long side, and semantic colors in a gradient are resolved once, in the app's theme.
- **Give text on a fixed surface fixed colors.** The surface stays the same in dark mode; `Primary` and `Secondary` do not, and turn dark on it in light mode.
- **A transparent widget works on Android only.** `WidgetColor.FromHex("#00000000")` lets the wallpaper through on Android. iOS ignores a clear container background and draws its own opaque one instead — white in light mode, so white text on it disappears. A material or SwiftUI's `glassEffect` as the background does not change that (tried on iOS 26.4), and `widgetTexture(.glass)` is visionOS only.
- **Liquid Glass on iOS is the user's choice.** In the *Clear* and *Tinted* Home Screen appearances iOS removes the widget's background and draws glass itself, as for its own widgets — a Spine widget included, with no code. Everything is then tinted alike, so a stack's box is drawn at a quarter of its strength there; at full strength it would swallow the text on it.
- **Tinted and Clear draw everything white.** In those Home Screen appearances iOS removes the surface — color, gradient and picture alike — and draws the content white. `.Accented()` puts a node in the accent group (`widgetAccentable`), but iOS 26 tints that group white too, so on iOS it groups rather than colors (verified on iOS 26.2, and what Apple documents). What does show is `.FullColor()` on a `W.Image`: without it the picture turns solid white, with it it keeps its colors (iOS 18). Android ignores both.
- **System colors follow the user's theme.** `WidgetColor.Surface` is the platform's widget surface and `WidgetColor.OnAccent` the color for text on an `Accent` fill. On Android 12 and later those two, `Accent` and `Primary` resolve in the launcher's theme — Material You, from the wallpaper; below that, in the app's theme. On iOS they are `systemBackground`, white, the app's accent color and the primary label color.
- **A Live Activity's `Background` colors the Lock Screen only.** It replaces the default translucent black, and an opaque color is drawn solid, not as Liquid Glass — only a faint glass rim remains at the edge (iOS 26.2). The Dynamic Island is always black.
- **`SystemBackground = true` asks for the system's own Lock Screen material** instead of Spine's translucent black, which stays the default so an activity that sets neither looks as before. The material follows the wallpaper and the appearance — dark glass on a dark wallpaper even in light mode, light on a light one — so give the tree semantic colors, `WidgetColor.Primary` and `Secondary`, rather than fixed ones. `Background` wins when both are set, and the extension logs it.
- **Choose it when the activity starts.** iOS holds on to a tint once it is set: a running activity that had a `Background` keeps that color when an update drops it for `SystemBackground` (iOS 26.2). One started with `SystemBackground` gets the material.
- **`ActionColor` colors the buttons iOS itself puts on the activity.**

| | iOS | Android |
|---|---|---|
| `WidgetTimeline.Background` | `containerBackground` | Tints the root's rounded background (API 31+); a flat, square color below |
| `WidgetTimeline.Background(gradient)` | A `LinearGradient` in `containerBackground` | A bitmap behind the tree, stretched to it |
| `WidgetTimeline.BackgroundImage` | The picture over the surface, `scaledToFill` | A bitmap behind the tree, cropped; at most 1024 px |
| `WidgetSurface` on an entry | The entry's own `containerBackground`, the same three layers; WidgetKit switches it with the entry | The entry drawn now decides the surface, the same three layers; the entry alarm redraws at the next date |
| `.Accented()` / `.FullColor()` | `widgetAccentable` / `widgetAccentedRenderingMode(.fullColor)` | Ignored |
| `WidgetColor.Surface` / `OnAccent` | `systemBackground` / white | `colorBackground` / `textColorPrimaryInverse`, in the launcher's theme from API 31 |
| `LiveActivityLayout.Background` | `activityBackgroundTint` | Ignored: `Template` would not be promoted with a color, and `Layout` draws on the notification's surface |
| `LiveActivityLayout.SystemBackground` | `activityBackgroundTint(nil)` | Ignored; `Layout` is always on the notification's surface |
| `LiveActivityLayout.ActionColor` | `activitySystemActionForegroundColor` | Ignored |
| `.Padding` / `.Background` | `padding` (`EdgeInsets` for uneven sides) / `background` | `setViewPadding` / `setBackgroundColor`; ignored in a Live Update |
| `.Margin` | `padding` outside the node | `setViewLayoutMargin` from Android 12, a padded frame below |
| `.CornerRadius` | Clips the background and the children | The same from API 31; square below |

### The timeline

A widget is a series of snapshots, not a live view. `WidgetTimeline` can hold several dated entries, and the platform switches between them **without waking the app**:

```csharp
var timeline = new WidgetTimeline();
timeline.Add(now, Countdown(start));      // shown until the start
timeline.Add(start, Running(start));      // the platform switches here by itself
timeline.Refresh(TimeSpan.FromMinutes(30));
```

An entry can carry its own surface as well, switched with it; see [Backgrounds and boxes](#backgrounds-and-boxes). Pre-computing entries is nearly free; reloads are not (see below). `Refresh(after)` asks the platform to call the provider again that long after the last entry — a request, not a promise.

What to know about entries:

- **Start with an entry for now.** The platform shows the latest entry whose date has passed. With every entry in the future, iOS shows the first one at once and Android does the same, so a timeline that starts tomorrow shows tomorrow today.
- **`Refresh(after)` counts from the last entry, not from now.** A timeline that runs sixty days with `Refresh(TimeSpan.FromHours(1))` asks to be rebuilt sixty days and an hour from now. What keeps a long timeline fresh is the app itself — the rebuild at launch, at background and in [background runs](#background-runs) — and the timeline is written so that the widget is right even when none of them happens.
- **A per-family dictionary must cover every declared family.** iOS draws the family's own tree, then a shared one; a family with neither shows a dash. Android falls back to any tree it has, so the gap only shows on iOS. `W.Adaptive` inside one shared tree has no such gap: its fallback renders everywhere.
- **An empty timeline changes nothing.** A provider that returns no entries is logged (`built an empty timeline`) and the widget keeps what it showed.
- **Nothing in C# runs when an entry turns.** The extension on iOS and the receiver on Android draw the entry the app wrote. Anything an entry depends on — a picture, an icon — has to be in the store when the timeline is written, not when the entry is shown.

#### When the provider runs

The provider is C#, so it runs only in the app's process: at launch, when the app moves to the background, in a [background run](#background-runs), after a [button](#buttons) tap, on `RefreshAsync`, on Android at the `Refresh(after)` alarm, and on a [push](#reloading-by-push) that wakes the app. WidgetKit's own reloads on iOS — the budgeted ones — never reach it: they read the last document the app wrote, or fetch the [remote source](#remote-source).

#### A timeline that runs for weeks

Content that is known in advance — a calendar page per day, a schedule, the phases of the moon — belongs in one long timeline with an entry at each change, and the platform turns it without the app. An almanac widget writes one entry per local midnight for sixty days:

```csharp
var today = DateOnly.FromDateTime(DateTime.Now);
var timeline = new WidgetTimeline().Background(Paper);

for (var i = 0; i < 60; i++)
{
    var day = today.AddDays(i);
    var midnight = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue));   // local midnight
    timeline.Add(i == 0 ? DateTimeOffset.Now : midnight, Page(day), SurfaceFor(day));
}

return timeline.OpenUrl(_widgets.LinkFor(context.Kind));
```

`SurfaceFor` returns `null` for an ordinary day, so that entry is drawn on the timeline's surface, and a `WidgetSurface` for a holiday. Sixty days is a margin, not a requirement: every launch and every background rebuilds it from today, so in practice the widget never runs out. Leave out `Refresh(after)` — with a sixty-day timeline it would only ask for something sixty days away.

For a widget that changes once a day (a calendar, a habit tracker, a countdown), `Daily` builds one entry per day, the first dated now and the rest at local midnight, so the platform turns the page without the app:

```csharp
return WidgetTimeline
    .Daily(60, date => DayTree(date))          // or date => trees per family
    .Refresh(TimeSpan.FromHours(6));
```

Pictures for such a timeline can use `WidgetAsset.Rolling("today", date)` as their ids: a stored asset cannot be deleted, so the ids rotate through a fixed set of slots (64 by default, more than the days a timeline covers) and the store stays a fixed size.

### Adaptive trees

A timeline can hold one tree per family, but often only a line or two differs. `W.Adaptive` puts that difference inside one tree: the fallback renders everywhere, a family with its own entry renders that instead. The sample's widget is a single tree where the medium size adds a subtitle and the build time:

```csharp
W.Adaptive(W.Text("Spine").Headline().Bold(), new Dictionary<WidgetFamily, WidgetNode>
{
    [WidgetFamily.Medium] = W.Text("Spine sample").Headline().Bold(),
})
```

Surfaces without a family — the regions of a Live Activity — render the fallback.

### Refreshing from the app

```csharp
await _widgets.RefreshAsync<NextStartWidget>();  // one widget
await _widgets.RefreshAsync("next-start");       // by kind
await _widgets.RefreshAllAsync();                // all of them
```

Every widget is also rebuilt automatically when the app launches and when it moves to the background, so the home screen shows the state the user just left. Turn that off with `UseSpineWidgets(o => o.RefreshOnBackground = false)`. On Android `Refresh(after)` is honoured by the app itself: an alarm wakes the widget receiver, which runs the provider in the background without any UI.

Refreshes often overlap — the launch refresh with a background run, a button tap with a push. Those of the same kind run one at a time: a second call waits for the first and then builds again, so the timeline written last is the one built last. Different kinds still build side by side, and `StoreAssetAsync` replaces a picture whole, so providers that store the same asset can run together.

### Background runs

Beyond the reloads a widget asks for, the app books a **background run** of its own every `BackgroundRefreshInterval` (default 30 minutes) — a `BGAppRefreshTask` on iOS, an alarm on Android. Each run rebuilds every widget, and first runs the app's `IBackgroundRefreshHandler` if one is registered, so data can be synced before the trees are built:

```csharp
builder.UseSpineWidgets(o => o.UseBackgroundRefresh<SyncHandler>());

public sealed class SyncHandler(IRaceService _races) : IBackgroundRefreshHandler
{
    public Task RefreshAsync(CancellationToken cancellationToken) => _races.SyncAsync(cancellationToken);
}
```

A run has little time: about 30 seconds on iOS, 20 on Android. The handler's token is cancelled when it runs out, so pass it on to every HTTP call and database query. On Android a handler that is still running 5 seconds after that is left behind: the run is ended without it, so the system does not report the app as not responding, and a warning naming the handler is logged. A widget's `Refresh(after)` alarm and a button tap have the same limit on Android.

**With `Plugin.Maui.Spine.BackgroundTasks` in the app**, this run is that package's built-in task `spine.widgets`, scheduled together with the app's own `[BackgroundTask]` classes under one iOS identifier and as a `JobScheduler` job on Android; the options above stay the same. See [Background tasks](background-tasks.md#widgets). A task that fetches data for one widget can name it with `Widgets = ["kind"]` instead of going through the handler. Without that package, the rest of this section applies.

The interval is a request: iOS decides when a task actually runs from how the app is used (typically a few times an hour, sometimes not for hours), Android batches alarms in Doze. `TimeSpan.Zero` turns the runs off. The build adds `UIBackgroundModes: fetch` (beside the modes the app declares itself) and the task identifier to `Info.plist` (`SpineWidgetsBackgroundRefresh=false` to leave them out) and the alarm receiver to the Android manifest. On iOS the task cannot be exercised in the simulator; on a device, pause in the debugger and run `e -l objc -- (void)[[BGTaskScheduler sharedScheduler] _simulateLaunchForTaskWithIdentifier:@"<ApplicationId>.spine-widgets.refresh"]`.

### Remote source

A widget can fetch its own content while the app sleeps. Point the timeline at a URL that answers with a timeline document, and the platform GETs it at every reload — the widget extension on iOS, the widget receiver on Android — and shows that instead of the entries the app built, which remain the fallback while the fetch fails:

```csharp
return WidgetTimeline
    .Single(Placeholder())
    .RemoteSource(new Uri($"https://api.example.com/widgets/next-start?user={me.Id}"))
    .Refresh(TimeSpan.FromMinutes(15));
```

The server builds the document with the same types and `WidgetTimeline.ToJson()`; those types live in `Plugin.Maui.Spine.Common`, a plain `net10.0` library that never references MAUI, so a backend references it directly. `Refresh(after)` sets the pace and the platform's budget still applies (see [Update budgets](#update-budgets)); without a refresh the platform is asked every 15 minutes.

Three things to know before relying on it:

- **The app has to build the widget once.** The address travels in the document the app writes, so a widget added before the app has run has nothing to fetch from. After that the app can stay closed.
- **Let the fallback say so.** The entries the app built are shown whenever the fetch fails — a server that is down, a timeout after 15 seconds, an answer that is not a timeline document — and a fallback that looks like the real thing reads as a widget that works. The failure is logged: `[SpineWidgets] remote source for <kind> failed` in the device log on iOS, `SpineWidgets` in logcat on Android.
- **The platform does the fetching, not the app.** On iOS that is the widget extension, which on a physical device must reach the server over the network — `localhost` is the phone itself. On Android it is a receiver in the app's own process, so an emulator or a phone on a cable reaches a server on your machine through `adb reverse`.

The Showcase has a widget that does exactly this: `remote` fetches from the Showcase server's `/widget/remote`, which answers "From the server" and its own clock, and falls back to "From the app" when the server is not running.

### Reloading by push

A server can reload the widgets through `IPushSender.RefreshWidgetsAsync` in `Plugin.Maui.Spine.Server` ([Push (server)](push-notifications-server.md#widgets)). By default that is a silent push which wakes the app, and the app rebuilds — as long as iOS delivers it, which it throttles and stops doing after a force quit. iOS 26 has a road that skips the app: WidgetKit gives the extension a push token, and a push to it reloads the widgets. Turn it on in the project:

```xml
<SpineWidgetsPush>true</SpineWidgetsPush>
```

Nothing else changes in the app. Spine fetches the token at launch and whenever it rotates, and Spine.PushNotifications carries it in the installation as `WidgetToken`; the server then takes the widget road for that installation and the silent one for the rest. What to know:

- **The extension becomes iOS 26 only.** Swift cannot give a widget a push handler on iOS 26 and none before — neither the widget nor the bundle may branch on the OS version — so the extension is built for iOS 26. The app still runs on older iOS, without widgets. The build says so every time.
- **The token comes once a widget is on the home screen.** WidgetKit subscribes only for an extension with placed widgets that support push, so until the user adds one the installation has no `WidgetToken` and the server takes the silent road. The app picks the token up at its next launch, or at once if it is running.
- **A push reloads every widget.** The token belongs to the extension, not a kind, so `kind` only narrows the silent road.
- **It reloads, it does not carry content.** The timeline provider in the extension runs, which means the widget shows what the app last wrote — or what its [remote source](#remote-source) answers. With neither, write the new content first: a silent push, or the app itself.
- **Device builds need Push Notifications on the extension's App ID**, and a profile that includes it. The build writes `aps-environment` into the extension's entitlements with the same value as the app's: what the provisioning profile the app is signed with allows, or `SpinePushNotificationsEnvironment` when the app sets it ([Push notifications](push-notifications.md#apple)).

### Buttons

`W.Button(actionId, child)` makes its child tappable without opening the app. The tap reaches the provider's `IWidgetActionHandler` with the widget's kind, the action id and the time of the tap, and the widget is rebuilt when the handler returns, so what the tap changed shows:

```csharp
W.HStack(6, W.Button("bump", W.Text("Bump").Caption().Bold()), W.Text($"{bumps} bumps").Caption().Secondary())

public Task OnActionAsync(WidgetAction action)
{
    if (action.ActionId == "bump") Preferences.Default.Set("bumps", bumps + 1);
    return Task.CompletedTask;
}
```

The handler runs at once, in the app's process, on both platforms — with the app in the foreground, in the background, or not running at all. On Android the button's broadcast reaches the widget's receiver, which starts the process when it has to. On iOS the button runs an `AppIntent`, and iOS runs it in the app's process: the app is launched in the background when it is not running, the handler runs, and the intent returns once the widget has been rebuilt, so the effect is on the home screen when the tap's animation ends. That is what `LiveActivityIntent` asks for; Spine's intent conforms to it and is declared in both the extension and the app, which is the arrangement iOS requires, and the same route Flutter's `home_widget` takes.

To show that a tap is being worked on, mark the nodes it changes with `.Pending()`: iOS dims them from the tap until the reload that follows the handler (WidgetKit's `invalidatableContent`), and the sample marks its stamp line that way. The button itself cannot be dimmed — that modifier on or inside a button, even switched off, stops WidgetKit from routing the tap to the intent, and the tap opens the app instead; Spine never applies it there, and a `.Pending()` on a button or inside its child is ignored. The dimming is per widget, not per button: a tap on any button dims every marked node. Android shows nothing until the rebuild, which is usually too quick to notice. Apple gives the intent 30 seconds, launch included. A cold start of a .NET app takes a few of them, so a tap on an app that is not running shows its effect after a short pause rather than instantly; with the app suspended in the background it is immediate. Keep the handler's own work short.

`WidgetAction.At` is the tap's own time. It matters on iOS when the intent ran in the extension after all — an app bundle that lost its `Metadata.appintents`, say — since then the tap is recorded and handled the next time the app is active, hours later perhaps. Use it for anything the tap's time belongs to — a stamp, an ordering, an age — rather than `DateTimeOffset.Now`.

### Opening the app from the widget

`OpenUrl` sets the URL the widget is tapped with. `IWidgetService.LinkFor(kind)` gives the canonical one — `<ApplicationId>://widget/<kind>` — and the scheme is registered by the build (in `Info.plist` on iOS, as an intent filter on Android), so nothing has to be chosen or kept in sync. Add query values to carry what the tap should open:

```csharp
.OpenUrl(new Uri($"{_widgets.LinkFor(context.Kind)}?competition={competition.Id}"))
```

A provider with nothing to decide can leave `IWidgetLinkHandler` out and let the options name the page the app opens at:

```csharp
.UseSpineWidgets(options => options.OpenWith<HomePage>())
```

With neither, the link goes to the app's [link routes](links.md) as `/widget/<kind>`, with the link's query values:

```csharp
builder.UseSpine(options => options.Links.OpenWith<CompetitionPage, int>("/widget/next-event", link => link.Get<int>("competition")));
```

A provider that also implements `IWidgetLinkHandler` is called on the main thread when the app is opened that way, cold start included, and wins over both:

```csharp
public Task OnWidgetOpenedAsync(WidgetLink link) =>
    HttpUtility.ParseQueryString(link.Url.Query)["competition"] is { Length: > 0 } id
        ? _navigation.ShowAsync<ParticipantsPage, ParticipantsTarget>(new(CompetitionId.From(id)))
        : _navigation.SwitchToTabAsync<HomePage>();
```

`ShowAsync` rather than `NavigateToAsync`: a widget tapped while its page is already open goes back to that page instead of stacking another copy.

### Icons

`W.Icon("fish")` is drawn from an **SVG named after the symbol, with dots as underscores** (`fish.svg`, `figure_run.svg` for `figure.run`), on every platform. The app rasterizes it once as a white mask beside the widget's data and the renderer tints it with the node's color, so one SVG serves light and dark. The SVGs are found through the same resource cache as `SvgImageSource`, and with `Plugin.Maui.Spine.Svg.Icons` referenced its icons are in it — `fish`, `bell`, `clock`, `house` and the rest need no file of the app's; the samples use `fish`. For any other name, embed a matching SVG in an assembly `UseSpine` was given:

```xml
<EmbeddedResource Include="Resources\Svg\*.svg" />
```

Do not name a file `figure.run.svg`: the .NET SDK reads `.run` as a culture (Kirundi) and moves the file to a satellite assembly where nothing finds it.

**Icons are SVGs only, by two kinds of name:** the icons of `Plugin.Maui.Spine.Svg.Icons` by their constants, `W.Icon(SpineIcons.ArrowUpRight)`, and the app's own by file name. The build writes a constant for each SVG the app embeds or ships as a `MauiImage`, `AppIcons.Drop` for `drop.svg`, so a misspelt or removed icon is a build error (`<SpineAppIcons>false</SpineAppIcons>` turns it off). Both platforms draw the same SVG. A name with no SVG is drawn nowhere and logged once; only an SF Symbol's dotted name (`"arrow.up.right"`, from before) still finds its PascalCase SVG and, failing that, falls back to the symbol on iOS. That form is kept for existing trees and should not be used for new ones.

**An icon's line weight is set where it is drawn.** Spine's icons have a 2-unit line, right for a row or a header and too thin beside a large value. `.LineWidthScale(3)` multiplies the SVG's line widths and `.RoundLineEnds()` rounds their ends and corners, the same two settings as `SvgImageSource` in the app; filled parts stay as they are. Each combination is stored as a picture of its own, under the icon's name and the variant (`ArrowUpRight@3r`, the node's `Asset`).

```csharp
W.HStack(4, W.Text("7,4").Title().Bold(), W.Icon(SpineIcons.ArrowUpRight, color).LineWidthScale(3).RoundLineEnds())
```

**Icons a server may push** must be on the device before the push: the app draws the icons of every tree it writes itself, but a Live Activity updated by a server can name one the app has never shown. List them once, and Spine draws them when the app starts:

```csharp
builder.UseSpineWidgets(options =>
{
    options.Icons.Add(SpineIcons.ArrowUp);
    options.Icons.Add(W.Icon(SpineIcons.ArrowUpRight).LineWidthScale(3).RoundLineEnds().Asset);   // drawn heavier: stored as that variant
    options.Icons.Add(AppIcons.Drop);
});
```

### Images

A bitmap has to be placed in the shared container first:

```csharp
await _widgets.StoreAssetAsync("arena", pngStream);
// …later, in a tree:
W.Image("arena", height: 64)
```

A picture that ships with the app (a `MauiAsset` under `Resources/Raw`) goes in with one call, copied only the first time and after an update changed it:

```csharp
await _widgets.StorePackageAssetAsync("logo.png");   // asset id "logo.png"
W.Image("logo.png", height: 40)
```

Keep them small. The extension is killed at roughly 30 MB.

A picture can be the whole tree, which is how an app draws its widget itself and hands Spine the result. A root node narrower than the widget is centred on both platforms; the main sample's *Spine card* widget is one, a card on a picture.

How the store behaves:

- **The id is a file name.** The bytes are written as they are to `spine-widgets/assets/<assetId>` — in the App Group container on iOS, under the app's files on Android — and the same id overwrites the file. PNG and JPEG both decode; the parameter's name notwithstanding, nothing checks the format.
- **Nothing is ever deleted.** There is no call to remove an asset, so an id per day or per photo grows the container for as long as the app is installed. Use a **fixed set of ids** instead; see [rotating slots](#rotating-slots).
- **Store before you write the timeline.** A tree or a surface that names an id that is not stored yet draws nothing there (a picture), or its color or gradient (a surface), until a later rebuild.
- **Overwriting an id changes every entry that uses it.** An entry shown next week reads the file next week. Give pictures that differ per entry ids that differ per entry.
- **`W.Image` is drawn at its aspect ratio.** On iOS a picture is resizable and scaled to fit, to `height` points when one is given; on Android `height` scales the bitmap in dp, and without one it is drawn at its own pixel size. A surface picture (`BackgroundImage`, `WidgetSurface`) fills the widget and is cropped at the edges.
- **Size them for the widget, not for the screen.** Render at the widget's size in points times the display scale (3× on current iPhones): a small widget is 155–170 points square depending on the iPhone, so about 510 × 510 pixels covers them all. A decoded picture costs width × height × 4 bytes of the extension's 30 MB, whatever the file size. Android scales a surface picture to at most 1024 pixels on its long side, and a launcher refuses an update whose bitmaps are larger than about one and a half screens.

#### Rotating slots

A widget that shows a different picture per entry — a page per day, a cover per episode — needs as many pictures stored as the timeline has entries, and because assets are never deleted the ids have to repeat. Number the slots by something that moves with the entry and wrap it:

```csharp
private const int Slots = 64;                                        // more than the timeline's 60 days

static string LeafAsset(DateOnly day) => $"leaf-{day.DayNumber % Slots}.png";

foreach (var day in days)                                            // today and the next 59
{
    using var png = LeafPainter.Draw(day);                           // a Stream
    await _widgets.StoreAssetAsync(LeafAsset(day), png, cancellationToken);
}
// …then the timeline, whose entry for `day` shows W.Image(LeafAsset(day))
```

With more slots than entries, the sixty days in the timeline map to sixty different slots, and the day that a rebuild adds takes the slot of one that has already passed — so no entry the platform may still show is overwritten under it. The container holds 64 pictures for good, never more. The same arithmetic works for any key that increases: a week number, an episode index.

Rendering sixty pictures takes time. Skip a slot whose file is already current (keep the day it was drawn for in `Preferences`), and the daily rebuild draws one picture instead of sixty.

#### Pictures from the web

The extension cannot reach the app's image cache, and should not: a cache may drop a file the widget still shows. With [Plugin.Maui.Spine.Images](images.md) installed, `IImageCache.LoadPngAsync` gives the widget its own copy at the size it draws, from the cache when the app has already shown the picture:

```csharp
await using var png = await images.LoadPngAsync(team.LogoUrl, maxPixelSize: 120);
await _widgets.StoreAssetAsync($"logo-{team.Id}.png", png);
```

### Pictures drawn by the app

The tree vocabulary is small on purpose: every node has to mean the same thing to SwiftUI and to `RemoteViews`. A design that needs more — a typeface of its own, a shape, a shadow, a chart beyond a sparkline, a page that looks like paper — is drawn by the app into a PNG, stored, and shown with `W.Image` or as the surface. The app already has SkiaSharp: Spine's SVG pipeline brings it, and the icons of `W.Icon` are rasterized with it.

```csharp
static Stream DrawLeaf(DateOnly day, SKTypeface display)
{
    const float Points = 170;                                          // the widget's size in points
    const int Pixels = 510;                                            // times the display scale

    using var surface = SKSurface.Create(new SKImageInfo(Pixels, Pixels, SKColorType.Rgba8888, SKAlphaType.Premul));
    var canvas = surface.Canvas;
    canvas.Clear(SKColors.Transparent);
    canvas.Scale(Pixels / Points);                                     // draw in points from here on

    using var paper = new SKPaint { Color = SKColors.White, IsAntialias = true };
    canvas.DrawRoundRect(new SKRect(12, 8, Points - 12, Points - 8), 10, 10, paper);

    using var ink = new SKPaint { Color = new SKColor(0xFF1C1C1E), IsAntialias = true };
    using var date = new SKFont(display, 96);
    canvas.DrawText(day.Day.ToString(), Points / 2, 118, SKTextAlign.Center, date, ink);

    using var image = surface.Snapshot();
    return image.Encode(SKEncodedImageFormat.Png, 100).AsStream();
}
```

- **Draw in points, render in pixels.** Scale the canvas once, then lay out in the same units as the rest of the tree; three times the points is right for current iPhones and ample for Android.
- **Embed the typeface.** The widget cannot load a font, but the picture already contains the glyphs: load the font file from an embedded resource with `SKTypeface.FromStream` and draw with it.
- **Leave out what the platform draws better.** Anything that must tick stays a `W.Timer` or `W.Relative` beside or over the picture — a picture is a snapshot, like computed text. Text the user may want at a larger size is better as a `W.Text`, which follows the user's text size; a picture does not.
- **Keep the drawing code free of MAUI.** A painter that takes a date and returns a stream can run in a unit test or a console app, which is a much faster way to check a layout than placing a widget in the simulator.
- **Mind the rendering modes on iOS.** In the Tinted and Clear home-screen appearances iOS draws a picture solid white unless it is marked `.FullColor()`; on the Lock Screen it is drawn in one tint whatever it is marked. See below.

### Lock-screen widgets

The three accessory families put the same provider on the iOS Lock Screen. They are small, and **iOS draws them itself, in one tint** that follows the wallpaper — the *vibrant* rendering mode. That changes how they are designed:

- **Color is discarded.** Text, icons and pictures are desaturated and drawn in the system's tint; what remains is brightness and transparency. Semantic `Primary` and `Secondary` still read as full and dimmed.
- **The surface is not drawn.** The timeline's `Background`, gradient and picture belong to the home screen; on the Lock Screen the widget sits directly on the wallpaper.
- **Draw a picture for the Lock Screen as white on transparent.** White is drawn at full strength, transparency lets the wallpaper through, and grey is something between. Text meant to read as *cut out* of a shape is drawn with `SKBlendMode.Clear` over white, which leaves holes the wallpaper shows through:

```csharp
using var paper = new SKPaint { Color = SKColors.White, IsAntialias = true };
canvas.DrawRoundRect(new SKRect(6, 6, 70, 70), 8, 8, paper);          // the leaf

using var cut = new SKPaint { BlendMode = SKBlendMode.Clear, IsAntialias = true };
canvas.DrawText(day.Day.ToString(), 38, 52, SKTextAlign.Center, date, cut);   // the date, as a hole
```

- **`.FullColor()` does not help here.** It keeps a picture's colors in the *accented* home-screen appearances; the Lock Screen's vibrant mode is not one of them.
- **`AccessoryInline` is one line of text.** iOS draws it after its own date above the clock, in the system's font, and keeps only what fits a line — give it a `W.Text` (an icon before it is allowed) rather than a stack. Because the date comes first, a text that starts with a separator reads as one line: `W.Text($"· Week {week}")` shows as *Sat 19 · Week 38*.
- **`AccessoryRectangular` holds two or three lines** of `Headline`, `Body` or `Caption` text, and `W.Timer` and `W.Relative` tick there as on the home screen.
- **`AccessoryCircular` is about 70–76 points across.** A single value, a short timer, an icon or a picture; render a picture at about 228 pixels square.
- **Android has no lock-screen widgets.** The families are ignored there; see [Families](#families).

### Picker preview

Android's widget picker shows a preview of each widget. Without one it shows the app icon on an empty tile, and one app's widgets look the same there. Spine fills it two ways:

- **Android 15 and later: the widget itself.** Each time a widget is drawn, including when the app builds its timeline and none is placed yet, Spine hands the entry that applies now, drawn for the smallest declared family, to `AppWidgetManager.setWidgetPreview`. There is nothing to set up. The system allows only a few calls per widget an hour. Spine therefore sends a preview only when its tree or surface has changed. When the system refuses one, it logs that once (`I SpineWidgets: … rate-limited …`) and tries again at the next update. A picture replaced under the same asset id is not a change: the preview keeps the old picture until the tree or the surface changes too. A countdown in the preview stands still.
- **Below Android 15: a picture you supply.** `PreviewImage` on the item is copied to `res/drawable-nodpi/spine_widget_<n>_preview.png` and becomes `android:previewImage`. From Android 15 it shows only until the app has built the timeline once, which is between install and first launch. A path that does not exist fails the build.

```xml
<SpineWidget Include="sample" DisplayName="Spine sample" Families="Small,Medium"
             PreviewImage="Widgets\Previews\sample.png" />
```

A screenshot of the widget, cropped to its tile with the corners transparent, is the natural picture. The main sample's is one, taken from the generated preview. Spine does not set `android:previewLayout`. Its only layout without the app's data is the empty surface, and on Android 12–14 a `previewLayout` takes precedence over `previewImage`.

## Live Activities

A Live Activity is the same tree vocabulary in nine named regions. Unlike a widget it is updated **directly by the app**, with no budget while the app is running.

<p align="center">
  <img src="images/live-activity-lock-screen.png" width="240" alt="The Live Activity on the lock screen">
  <img src="images/live-activity-dynamic-island.png" width="240" alt="The compact Live Activity in the Dynamic Island">
</p>
<p align="center"><sub>The sample's Live Activity on the lock screen and, compact, in the Dynamic Island</sub></p>

```csharp
var layout = new LiveActivityLayout
{
    LockScreen       = W.HStack(8, W.Icon("figure.run"), W.Text(race.Name).Headline().Bold(), W.Spacer(), W.Timer(start).Title()),
    ExpandedLeading  = W.Icon("figure.run"),
    ExpandedTrailing = W.Timer(start).Headline(),
    ExpandedCenter   = W.Text(race.Name).Headline().Bold(),
    ExpandedBottom   = W.Text($"Your start {start:HH:mm} · {race.Place}").Caption().Secondary(),
    CompactLeading   = W.Icon("figure.run"),
    CompactTrailing  = W.Text($"{start:HH:mm}").Caption(),   // a clock here stretches the island; see below
    Minimal          = W.Icon("figure.run"),
};

var activity = await _liveActivities.StartAsync($"start:{race.Id}", layout, staleAt: race.LastFinish);

await activity!.UpdateAsync(layout with { ExpandedCenter = W.Text("Finished").Headline() });
await activity.EndAsync();
```

- `StartAsync` returns `null` when the platform refused — activities turned off in Settings, or the app not in the foreground. **iOS only starts an activity while the app is in the foreground**, so it belongs behind a button the user pressed, never in a page's build. On Android the same call asks for the notification permission the first time, which is another reason to keep it behind a button.
- `AreActivitiesEnabled` says whether the user allows them at all; hide the button when they do not. On Android it means "Android 16 or later" — the notification permission cannot be told apart from "not asked yet", so `StartAsync` asks.
- `Background` colors the Lock Screen presentation instead of the default translucent black; see [Backgrounds and boxes](#backgrounds-and-boxes). An update replaces the whole layout, so a server that updates the activity sets it too.
- `Active` lists the activities this app has running, **including any it started before it was last killed** — an activity outlives the process. Ask it rather than holding a handle in a view model. The `kind` is how you tell them apart — put whatever identifies the subject in it (`$"start:{competitionId}"`).
- `ActivitiesChanged` fires when `Active` changed, whoever changed it: the app, or the platform — the user swiped the activity off the Lock Screen, a push ended it, it aged past its stale date. The platform reports while the app runs, and at the next launch or foreground for anything that happened while it did not — Spine remembers which activities it knew about, so one that ended in between is noticed as missing; a handle you kept has `IsEnded` set by then. It is raised on the platform's thread, so dispatch before touching UI. A swipe on the **Dynamic Island** is not an end: it hides the island presentation, the activity stays on the Lock Screen and stays `.active`, and ActivityKit tells the app nothing — so `Active` still lists it, correctly.
- `ActivityEnded` says *which* one ended, for every end the app did not make itself — a swipe, a push, the stale date, or an end while the app was not running. `ActivitiesChanged` fires as well; the app's own `EndAsync` raises only that, since the caller already knows. To hear about the ones that ended while the app was not running, subscribe right after `builder.Build()` in `MauiProgram`: they are reported as the app launches, before any page exists.
- `staleAt` is when the content should be presented as out of date if no update arrived; the renderer dims it.
- An activity lives at most **8 hours**, then iOS ends it. Android has no such limit, but keeps one activity per kind: starting a second one with the same kind replaces the first.

### Regions

| Region | Shown | Room | Put there |
|---|---|---|---|
| `LockScreen` | The Lock Screen banner; also the notification-style banner on an iPhone without a Dynamic Island, and the Android notification | Full width, a few lines; padded by Spine | The whole story: what, where, and a `W.Timer` or `W.Relative` |
| `ExpandedLeading` / `ExpandedTrailing` | The Dynamic Island when the user long-presses it, either side of the camera; centred on the centre region's height | Narrow columns | An icon or a picture; the value that matters, a timer |
| `ExpandedCenter` | Below the camera, between the two | One line | The title |
| `ExpandedBottom` | Under all three, full width | A few lines | Details, a `W.Progress` |
| `CompactLeading` / `CompactTrailing` | Either side of the camera while the activity runs | About 44 points each | An icon; one short `W.Text` — not a clock (see [below](#why-a-dynamic-island-holding-one-clock-can-still-span-the-screen)) |
| `Minimal` | A small circle when another app's activity also runs | One glyph | An icon |
| `Small` | CarPlay's Dashboard and the Apple Watch Smart Stack, with `SpineWidgetsLiveActivitySmall` (see [below](#carplay-and-apple-watch)) | A small tile; padded by Spine | One row: the value, its trend, how old it is |

A region left `null` is empty. The Dynamic Island is always black, so fixed colors there are drawn on black whatever the appearance; the Lock Screen is drawn on `Background`, on the system material with `SystemBackground`, or on Spine's translucent black. On a dark one (Spine's black, or a dark `Background`) semantic colors resolve as in dark mode, so `WidgetColor.Primary` is white there in light mode too. A `W.Adaptive` node renders its fallback in every region.

### CarPlay and Apple Watch

iOS 26 shows a running Live Activity on CarPlay's Dashboard, and iOS 18 on the paired Apple Watch's Smart Stack. Both use the **small activity family**. By default an app does not declare it, and both surfaces show `CompactLeading` and `CompactTrailing` side by side. Those are laid out for the Dynamic Island, either side of the camera, so on a car's screen they often read poorly.

To give those surfaces a layout of their own, turn the family on in the project and set `Small`:

```xml
<SpineWidgetsLiveActivitySmall>true</SpineWidgetsLiveActivitySmall>
```

```csharp
var layout = new LiveActivityLayout
{
    LockScreen      = …,
    CompactLeading  = W.Icon("drop.fill"),
    CompactTrailing = W.Text("5.4 →").Caption().Bold(),
    Small           = W.HStack(6, W.Icon("drop.fill"), W.Text("5.4 →").Title().Bold(), W.Spacer(), W.Relative(reading.At, compact: true).Caption().Secondary()),
};
```

- The family is declared when the widget extension is built, not per activity: ActivityKit reads it from the extension's `ActivityConfiguration` (`.supplementalActivityFamilies([.small])`). That is why it takes a build property as well as the tree.
- With the property on, an activity whose layout has no `Small` (another kind in the same app, say) is drawn as the system would draw it without the family: its compact leading and trailing views in a row.
- With the property off, `Small` is ignored, and the app logs a warning the first time it starts or updates an activity that sets it.
- Before iOS 18 the extension leaves the family out, so it still runs on iOS 17.
- Keep it to one row of large text: on the dashboard it is read at a glance while driving.
- `Small` travels in the same push as the rest of the layout. A row of five nodes adds about 400 bytes, which a layout near APNs' 4 KB limit may not have room for. Whatever it repeats from the other regions can be [shared](#shared-nodes).
- Android has no such surface and ignores `Small`.

### Shared nodes

A card shown on the Lock Screen, in the expanded island and in CarPlay often draws the same thing in all three: the hour as a graph, how old the reading is. Each region is a tree of its own, so a push carries each of them as many times as regions show it. A graph of twelve values is about 270 bytes, so three copies take a fifth of the 4 KB a push may carry. Put such a node in `Shared` under a name, and use it in the regions with `W.Use`:

```csharp
var layout = new LiveActivityLayout
{
    Shared = new Dictionary<string, WidgetNode>
    {
        ["graph"] = W.Sparkline(points, from, to, TimeSpan.FromMinutes(5), color).Band(3.9, 10).Area().Dot(),
        ["age"]   = W.Relative(reading.At, ago: true).Caption().Secondary().Trailing(),
    },
    LockScreen     = W.VStack(8, W.HStack(W.Text(name).Caption().Bold(), W.Spacer(), W.Use("age")), W.Use("graph", height: 56)),
    ExpandedBottom = W.Use("graph", height: 44),
    Small          = W.HStack(12, W.VStack(2, W.Text("5.4 →").Title().Bold(), W.Use("age")), W.Use("graph", height: 36)),
};
```

- The node travels once, in `shared`. Each use is replaced by it where the layout is read: by the widget extension on iOS, and by Spine in the app on Android.
- A use can set its own height (a sparkline's or picture's height, an icon's or ring's size). That height replaces the shared node's, so one graph is drawn at three heights. Everything else is the shared node's.
- In the test that sends the glucose card above, sharing the graph and the age makes an update about 540 bytes smaller (2.9 KB instead of 3.45 KB).
- A use whose name is not in `Shared` is refused when the layout is serialized (`ArgumentException`). So is a shared node that uses another.
- The widget extension reads `shared` from Spine 0.1.34. An app built with an older Spine draws nothing where a node is used. A server should therefore send the shared form only to apps that are updated, and the full form to the rest.
- Live Activity layouts only. A widget timeline has no `Shared`, and a widget draws nothing for a use.

### A Live Activity without widgets

The extension that draws a Live Activity on iOS is the widget extension, and the build makes it only for an app that declares a `<SpineWidget>` or a `<SpineControl>`. An app whose only surface is a Live Activity says so instead:

```xml
<PropertyGroup>
  <SpineWidgetsLiveActivities>true</SpineWidgetsLiveActivities>
</PropertyGroup>
```

- The value is the default, but here it has to be in the project. Referencing the package does not build an extension the app never asked for.
- iOS gets an extension holding only the Live Activity. Nothing shows in the widget gallery. Start, update, push tokens, push-to-start, `SpineWidgetsFrequentUpdates` and the App Group work as they do with widgets. Device builds still need the extension's App ID and profile; see [Register the extension](#4-register-the-extension-in-the-developer-portal-for-device-builds).
- Android gets the notification permissions a Live Update needs, and no widget receivers. The background-refresh receiver is left out, since there is nothing for it to refresh.
- On Android the permission is also what turns Live Updates on at run time: `ILiveActivityService.IsSupported` is true on Android 16 when the manifest has `POST_PROMOTED_NOTIFICATIONS`. A property set inside an iOS-only `PropertyGroup` therefore leaves Android without a Live Activity.
- `SpineWidgetsPush` is ignored without a widget: it would only raise the extension to iOS 26. Pushes to the activity itself work either way.
- Mac Catalyst has no Live Activities, so it gets nothing.

### Lifecycle

1. **Start** — `StartAsync(kind, layout, staleAt, channel)` from a user's action while the app is in the foreground (iOS), or by a [push-to-start](#updating-by-push) from a server. The first start on Android asks for the notification permission.
2. **Update** — `activity.UpdateAsync(layout, staleAt)` from the app, as often as it likes while it runs; from the background or a server, by [push](#updating-by-push). Every update replaces the whole layout, so build it from one method rather than patching regions.
3. **Go stale** — past `staleAt` with no newer update the platform still shows the activity, drawn at half opacity on iOS, so an out-of-date value never looks current.
4. **End** — `activity.EndAsync()` or `EndAllAsync()` removes it at once. iOS ends it by itself after eight hours; the user can swipe it off the Lock Screen; a push can end it. The app hears about every end it did not make itself through `ActivityEnded`.

An activity outlives the process that started it, so the app's view of it is `Active`, not a field: after a relaunch the handle is new, but the activity is the same one.

### Buttons in a Live Activity

`W.Button` works in a Live Activity on both platforms: on iOS on the Lock Screen, in the Dynamic Island's expanded regions and in `Small` (iOS draws no button in the compact and minimal forms), on Android in the notification. The tap runs in the app's process without opening the app, on iOS through the same App Intent as a widget's button (30 seconds, launch included).

The tap goes by **kind**. If a `[Widget]` provider has the activity's kind, its `IWidgetActionHandler` gets it, as before. Otherwise Spine handles it:

- **`LiveActivityActions.End`** ends the activity, with no code of the app's: `W.Button(LiveActivityActions.End, W.Label("Avsluta"))`.
- **Any other action** goes to the app's `ILiveActivityActionHandler`, registered in its services. It gets the kind, the action and the time, and changes the activity itself (`UpdateAsync`, `EndAsync`).

```csharp
builder.Services.AddSingleton<ILiveActivityActionHandler, MatchActions>();

sealed class MatchActions(ILiveActivityService activities) : ILiveActivityActionHandler
{
    public async Task OnActionAsync(LiveActivityAction action)
    {
        if (action.ActionId == "mute") await …;
    }
}
```

On Android the drawn presentation draws the button where the tree has it. The promoted template draws no tree, so its buttons become the notification's actions, at most three, each titled by the first text in its button. The broadcast reaches `SpineBackgroundReceiver`, which an app with Live Activities and no widget now declares too (before, it was declared only with a widget's background refresh, so such an app also never heard of a notification swiped away).

### Updating by push

An activity can be updated — and, on iOS 17.2+, started — by a server through APNs. With `Plugin.Maui.Spine.PushNotifications` in the app the tokens are on. Without it, turn them on with `UseSpineWidgets(o => o.LiveActivityPushTokens = true)`; either way the app needs the push notification entitlement. Every activity then has a token, and there is a push-to-start token for the app as a whole:

```csharp
var activity = await _liveActivities.StartAsync($"start:{race.Id}", layout);
await _backend.RegisterAsync(await activity!.GetPushTokenAsync());
await _backend.RegisterStartTokenAsync(await _liveActivities.GetPushToStartTokenAsync());
```

Tokens rotate, so send them at every launch and foreground as well. The server pushes with `apns-push-type: liveactivity` and `apns-topic: <bundle-id>.push-type.liveactivity`; the content state holds the layout's JSON as an object under `layout`, which the server builds with the same types and `LiveActivityLayout.ToJson()`:

```json
{ "aps": {
    "timestamp": 1757236800,
    "event": "update",
    "content-state": { "layout": { "lockScreen": { "type": "text", "text": "6,8 ↗" } } }
} }
```

Before 0.1.27 the layout was a string under `json`, every quote escaped. The extension still reads that, so a server that has not been updated keeps working, but an app built with an older Spine cannot read the object: update the app before the server. Priority 5, the default for an update, lets iOS hold it back for a while; ask for `PushPriority.High` only when the update cannot wait.

`event: start` with `attributes-type: SpineActivityAttributes` and `attributes: { "kind": "…" }` starts an activity through the push-to-start token. Set `SpineWidgetsFrequentUpdates=true` in the project to declare `NSSupportsLiveActivitiesFrequentUpdates`, which raises the push budget. Android has no tokens: a server reaches a Live Update through the app's own push handler (FCM), which calls `UpdateAsync` or `RefreshAsync` like any other code.

To reach many activities with one push — everyone following the same competition — start them on a broadcast channel: `StartAsync(kind, layout, channel: id)`. iOS 18 follows the APNs channel and Android the channel's FCM topic; the server sends with `IPushSender.BroadcastLiveActivityAsync`. An activity on a channel has no token of its own. See [Broadcast channels](push-notifications-server.md#broadcast-channels).

### Keeping one on screen around the clock

Some subjects have no end: a glucose reading, a delivery being tracked overnight, a system being watched. The eight-hour limit means **no single activity covers a day**, and designing as though it does produces something that silently disappears while the user sleeps.

The shape that works is to stop thinking of the activity as long-lived, and treat the **push-to-start token** as the durable thing instead. Activities become disposable; the token outlives them.

| | Lives as long as | Used for |
|---|---|---|
| The activity's own push token | the activity — at most 8 hours | `event: update`, `event: end` |
| The push-to-start token | the installation | `event: start` |

The server then runs one loop, not two:

1. Push an `update` on whatever cadence the subject changes — every five minutes is well within budget for a `liveactivity` push, and `SpineWidgetsFrequentUpdates=true` raises the ceiling further.
2. When the activity is gone, push a `start` with the push-to-start token. A new activity appears without the app being opened.

The catch is step 2's trigger, because **a dead activity token does not report itself**. APNs accepts a push to an activity that has ended and answers `sent 1` like any other; nothing comes back to say the activity is not there. So a backend cannot learn the activity ended by watching for a failure. Three things that do work:

- **Start on a schedule.** The limit is known: start a fresh activity every eight hours, or at a natural boundary such as the top of the hour. The cheapest and most predictable option.
- **Start whenever a new push-to-start token arrives.** The app sends one at launch and foreground; a new one is a good moment to make sure something is on screen.
- **Let the device say so.** The app knows: `ILiveActivityService.Active` is empty, and `ActivityEnded` says which activity ended — while the app runs, or at the next launch for an end that happened while it was closed, since nothing runs then. That narrows the window rather than closing it.

Two more things worth designing in from the start:

- **`staleAt` is the honesty setting.** Set it a little past the expected update interval — five-minute updates, a ten-minute stale date. If the backend stops, the activity dims instead of showing a number that looks current. For anything a person acts on, that difference matters more than the number itself.
- **An activity is a display, not an alarm.** It can be quieted by budget, by Low Power Mode, or by simply having ended. Anything the user must not miss belongs in a real notification — and on iOS, health and safety apps can apply for critical alerts, which break through Focus and silent mode. A Live Activity is the glance; it is not the alert.

On Android there is no eight-hour limit and no tokens: a Live Update is reached through the app's own push handler, and one activity per kind is kept, so pushing a new one with the same kind replaces the old.

### Live Updates

A Live Activity on Android 16 is an ongoing notification in one of two presentations, `LiveActivityLayout.Android.Presentation`:

| `LiveUpdatePresentation` | What shows | Promoted (chip in the status bar, top of the shade and lock screen) |
|---|---|---|
| `Template` | Android's own template, filled from the regions as in the table below, with the first `W.Sparkline` as the large icon | Yes, where the system and the user allow it (Android 16.1 and later) |
| `Layout` | The `LockScreen` tree drawn as on iOS, by the widget renderer, on the notification's own surface, when the notification is expanded; collapsed it is the template's title, text and age | No: Android promotes only its own templates |
| `Automatic` (default) | `Template` where `NotificationManager.canPostPromotedNotifications()` says it will be promoted, `Layout` otherwise | Where it can be |

Android forbids custom views in a promoted notification ("custom notifications make consistent testing and UX difficult", in the Live Updates guide), so an app chooses between its own look and the chip. `Automatic` gives the chip where there is one, and the iOS look everywhere else (Android 16.0, Live Updates turned off for the app). `Layout` draws the tree everywhere; `Template` never does.

In `Layout`, the expanded notification is the system's header (app icon, name, the age) over the tree, drawn straight on the notification: a card of `Background` inside the notification's own would be a notification in a notification, so `Background` and `SystemBackground` stay iOS only. The notification already insets its content to line up with the header's app name, so the tree's own padding (`padding` and `insets` on its root) is dropped, and the `W.Relative` or `W.Timer` the header counts is not drawn a second time in the tree. The notification is light or dark with the system, so give the tree semantic colors (`WidgetColor.Primary`, `Secondary`) rather than white: on iOS they resolve as in dark mode on a dark Lock Screen (Spine's translucent black, or a dark `Background`), so the same tree is white on black there. The rounded font, `.SingleLine` shrinking and a `W.Relative` written out ("för 2 minuter sedan") are iOS's: Android draws the default font and the age as a chronometer (`02:14`), which keeps counting while the app is not running.

The same layout of one of the apps in each, on Android 17 (API 37) and 16.0:

| `Template`, promoted (Android 17) | `Automatic` on Android 16.0: `Layout`, expanded |
|---|---|
| ![Template](images/live-updates/1-template-promoted-android17.png) | ![Layout, light](images/live-updates/2-layout-expanded-android16-light.png) |
| **`Layout`, collapsed (Android 17)** | **`Layout` in dark mode (Android 16.0)** |
| ![Layout collapsed](images/live-updates/3-layout-collapsed-android17.png) | ![Layout, dark](images/live-updates/4-layout-expanded-android16-dark.png) |
| **The chip of a promoted `Template`** | |
| ![Chip](images/live-updates/5-chip-statusbar-android17.png) | |

In `Template` the regions map onto the notification template rather than being drawn as a tree:

| Region | Becomes |
|---|---|
| `LockScreen` (and `ExpandedBottom`) | Title from the first headline or title text, content text from the next text; the first `W.Timer` or `W.Relative` becomes the header chronometer — counting down to `Until`, up from `Date` — and the first `W.Progress` the `ProgressStyle` bar in its color |
| `CompactLeading` / `Minimal` / `ExpandedLeading` | The first `W.Icon` is the notification's small icon (the rasterized SVG), its color the accent — see below for where that ends up |
| `CompactTrailing` | A `W.Text` there becomes the status-bar chip's text; a `W.Timer` leaves the chip to the system's chronometer |
| `W.Sparkline` (the first, in `LockScreen` or `ExpandedBottom`) | The large icon, at 16:9 (the widest the template draws it), unless `Android.Icon` names one |
| `Link` | The notification's tap, through the same activity as the widget |

`staleAt` is not visualised on Android, and neither is a stack's box. In `Template`, `Background` is left out on purpose: Android promotes a notification only when it does not ask to be colorized (`Notification.hasPromotableCharacteristics`), so a colored Live Update would fall back to a plain notification. Below Android 16 `AreActivitiesEnabled` is `false` and `StartAsync` returns `null`; a plain ongoing notification would not be a Live Activity, so Spine does not pretend.

**`CompactTrailing` is the one region that pulls in opposite directions.** On iOS it sits in the Dynamic Island, where a `W.Timer` or `W.Relative` claims every point offered and stretches the island — so a plain `W.Text` is the right answer there. On Android the same region becomes the status-bar chip, and a `W.Timer` is what hands the chip to the system's chronometer; a `W.Text` freezes it at whatever the app last wrote. One tree cannot be ideal for both. Use `W.Adaptive`, or build the two layouts separately, when the region matters on both platforms.

**Say what the notification should say.** `LiveActivityLayout.Android` — `Title`, `Body`, `Chip`, `Icon` — is what the Live Update shows; anything left out is derived from the tree as before. A tree built for the Dynamic Island has no line that reads well as a title (the first `Title` text is a score, the next text one team's name) and no `W.Icon` to be its icon, so it is worth saying outright:

```csharp
Android = new LiveUpdateText(
    Title: $"{home.ShortName} {score} {away.ShortName}",
    Body: $"{period} · Skott {homeShots}–{awayShots}",
    Chip: score,
    Icon: home.LogoAsset),
```

`Icon` names an asset stored with `StoreAssetAsync`, drawn as the notification's large icon — the one picture the promoted template shows. Without it a `W.Sparkline` in the tree is drawn there, so a graph is still seen in `Template`.

`MetricStyle` (Android 17) shows up to three metrics in a promoted notification, but not the large icon, so it would trade the graph for a second and third number; Spine does not use it yet.

**An icon has no region of its own.** Android's promoted-ongoing template has no leading-image slot, so the notification row always shows the app icon; the tree's first `W.Icon` becomes the notification's *small icon*, and that surfaces in the status-bar chip, beside the `CompactTrailing` text. `ExpandedLeading` — a region you can draw into on iOS — therefore has no counterpart in the expanded notification. Anything that has to be legible there belongs in text.

The build adds `POST_NOTIFICATIONS` and `POST_PROMOTED_NOTIFICATIONS` to the manifest when `SpineWidgetsLiveActivities` is on; the first is requested at `StartAsync`, the second is granted by the user's per-app Live Updates setting.

## Controls

A **control** is a toggle or a button with a title, an icon and a state, shown outside the app: in **Control Center**, on the **Lock Screen** and on the **Action button** on iOS 18, and as a **Quick Settings tile** on Android 7 and later. A tap runs the app's handler in its own process, the same way a widget's [button](#buttons) does, so the app never comes to the front.

<p align="center">
  <img src="images/control-center-ios.png" width="300" alt="A toggle and a button from the Showcase in Control Center on iOS">
  <img src="images/quick-settings-android.png" width="300" alt="The same two controls as Quick Settings tiles on Android">
</p>
<p align="center"><sub>The Showcase's two controls: "Goal alerts" (a toggle) and "Goal Owls" (a button that scores in the running game)</sub></p>

| Platform | Control | Where the user adds it |
|---|---|---|
| iOS 18+ | `ControlWidgetToggle` / `ControlWidgetButton` in the same widget extension | Control Center → **+** → *Add a Control*; Lock Screen → *Customize*; Settings → *Action Button* |
| Android 7+ | A `TileService` per control | Quick Settings → pencil; or the app asks with `RequestAddAsync` on Android 13+ |
| Mac Catalyst, Windows | None — `IControlService.IsSupported` is `false` | — |

### Declare it to the build

As with widgets, the native side exists before any C# runs, so each control is an MSBuild item. `Include` is the kind and must match the attribute; `Type` decides which native control is generated, and is required.

```xml
<ItemGroup>
  <SpineControl Include="goal-alerts" Type="Toggle" DisplayName="Goal alerts" Description="Hear about every goal, or not." Icon="bell" />
  <SpineControl Include="goal" Type="Button" DisplayName="Score a goal" Icon="Plus" />
</ItemGroup>
```

`DisplayName` and `Description` are what iOS's control gallery shows, and `DisplayName` is the tile's label on Android until the app has run. `Icon` is the gallery's icon before the app has stored a state of its own, named like `ControlState.Icon`. At most nine controls; a kind cannot be both a `<SpineWidget>` and a `<SpineControl>`. An app may declare controls and no widgets; the extension is built either way.

### Write the provider

```csharp
[Control("goal-alerts")]
public sealed class GoalAlertsControl(ISettings _settings, IPushNotificationService _push) : IControlProvider
{
    public Task<ControlState> GetStateAsync(ControlContext context, CancellationToken cancellationToken) =>
        Task.FromResult(ControlState.Toggle("Goal alerts", _settings.GoalAlerts, "Bell") with { Tint = WidgetColor.Orange });

    public async Task OnActionAsync(ControlAction action)   // main thread; action.IsOn, action.At
    {
        _settings.GoalAlerts = action.IsOn == true;
        if (action.IsOn == true) await _push.AddTagsAsync(["goals"]);
        else await _push.RemoveTagsAsync(["goals"]);
    }
}

[Control("goal")]
public sealed class GoalControl(LiveScore _score) : IControlProvider
{
    public Task<ControlState> GetStateAsync(ControlContext context, CancellationToken cancellationToken) =>
        Task.FromResult(ControlState.Button("Goal Owls", "Plus", status: _score.Line));

    public Task OnActionAsync(ControlAction action) => _score.GoalForFollowedAsync();   // action.IsOn is null
}
```

The provider is constructed through DI every time it runs. `GetStateAsync` runs at launch, when the app goes to the background, in [background runs](#background-runs), after every tap, on `IControlService.RefreshAsync(kind)` — call it when the app changes what the control shows — and on Android each time the Quick Settings panel shows the tile. `OnActionAsync` runs on the main thread, and the control is rebuilt when it returns, also when the handler refused the change: the rebuilt state is what the control then shows.

| `ControlState` | iOS | Android |
|---|---|---|
| `Title` | The control's title | The tile's label |
| `IsOn` | The toggle's value; `null` makes it a button | Active / inactive; a button tile is inactive |
| `Icon` | The custom symbol of that SVG (see below) | The SVG, drawn as the tile's white mask — the same lookup as [`W.Icon`](#icons) |
| `Status` | A button's second line. A toggle shows iOS's own *On* / *Off* in the user's language | The tile's subtitle (Android 10+); without one Android says *On* / *Off* |
| `Tint` | The color of a toggle that is on | — (the system accent) |

**An icon is the same SVG on both platforms.** iOS draws only symbols in a control, so the SVG is turned into a custom symbol in the extension's asset catalog:

- **Spine's icons** (`Plugin.Maui.Spine.Svg.Icons`, `SpineIcons.Bell`, `"Plus"`) are built into the extension whenever the app declares a `<SpineControl>`; nothing to do.
- **The app's own icons** are written once with the `spine-symbols` tool and kept in the project:

  ```bash
  dotnet tool install -g Plugin.Maui.Spine.Symbols.Tool
  spine-symbols Platforms/iOS/AppSymbols.xcassets Resources/Images/puck.svg Resources/Images/whistle.svg
  ```

  ```xml
  <PropertyGroup>
    <SpineWidgetsAssetCatalog>Platforms/iOS/AppSymbols.xcassets</SpineWidgetsAssetCatalog>
  </PropertyGroup>
  ```

  The tool fills each SVG's outline into the SF Symbols template (Ultralight, Regular and Black, small), so stroked icons come out with the same weight. An SVG that draws nothing (an empty icon) is refused.

An icon with neither a custom symbol nor an SF Symbol of that name shows a question mark on iOS. `ControlState.Symbol`, an SF Symbol for iOS alone, is obsolete.

### What happens on a tap

- **iOS:** the control runs one of two App Intents Spine carries — a `SetValueIntent` for toggles, a plain intent for buttons. Both are `LiveActivityIntent`s and declared in the app's own `Metadata.appintents`, so iOS runs them in the app's process and launches it in the background when it is not running — the arrangement the widget button already uses. A toggle flips the moment it is tapped; Spine also writes the new value into the stored state first, so it holds even if iOS ran the intent in the extension, where the tap is then handled at the app's next launch. The intent waits for .NET to rebuild the control, up to 25 seconds.
- **Android:** the tile's service runs in the app's process. A toggle flips at once, the handler runs, and the tile is redrawn from the rebuilt state. Spine does not call `unlockAndRun`, so on a locked phone the handler runs without asking the user to unlock.

### Asking the user to add one

```csharp
if (await _controls.RequestAddAsync("goal-alerts")) { /* added, or already there */ }
```

On Android 13 and later this is the system's *"… wants to add the following tile to Quick Settings"* prompt; it must come from a button the user pressed while the app is in front. iOS has no such prompt and returns `false` — tell the user where Control Center's **+** is instead.

## Update budgets

Three separate mechanisms decide what the user actually sees, and only one of them is budgeted. Designing against the wrong one is the single most common way a widget ends up looking broken.

| Mechanism | Frequency | Costs budget? |
|---|---|---|
| **System-drawn time text** — `W.Timer`, `W.Relative` | Every second, drawn by the system without running the extension | No |
| **Timeline entries** — several `(date, tree)` pairs the app pre-computed | Exactly when the entry says, in practice no closer than ~5 min | No; the switch is free |
| **Reloads** — `RefreshAsync`, `Refresh(after)`, a remote source, background runs, push | The system grants roughly **40–70 per day** for a frequently seen widget, so every 15–60 min | Yes, except when the app comes to the foreground, the user interacts with the widget, or the widget was just added |

The consequence for Spine: **anything that must tick has to be a `W.Timer` or `W.Relative` node, never text the app computed.** A widget showing `$"Starts in {span:mm\\:ss}"` stands still until the next reload; the same value as a `W.Timer` ticks every second for free.

### Choosing a time node

Five forms of the same idea — text the system keeps current without the app running:

| Node | Shows | Counts |
|---|---|---|
| `W.Timer(until)` | `18:35` | down to a moment |
| `W.Relative(date)` | `18 min, 35 secs` | up from a moment, every second |
| `W.Relative(date, compact: true)` | `18:35` | up from a moment, every second |
| `W.Relative(date, rounded: true)` | `18 minutes`, `1 hour, 5 minutes` | up from a moment, every minute (iOS 18) |
| `W.Relative(date, ago: true)` | `now`, `18 minutes ago`, `1 hour ago` | up from a moment, every minute (iOS 18) |

Pick by the room the region has. **Lock screen and expanded** can carry a sentence, and "18 min, 35 secs" says what it means without the reader converting anything. **Compact and minimal** cannot: use `compact: true`, or `W.Timer` when there is an end to count down to.

**`ago: true` is for how old something is, read at a glance**, such as the age of a reading. It says `now` right after the moment, then `2 minutes ago`, `3 hours ago`, `yesterday`, `3 days ago`, each rounded to the nearest unit. In Swedish that is `nu`, `för 2 minuter sedan`. It is drawn with SwiftUI's live reference format, the only live format with a word for under a minute; an app's own word such as "just now" cannot go into it. Before iOS 18 it is drawn as `W.Relative(date)`, and on Android as the counting-up clock.

**`rounded: true` is the alternative without "ago"**: whole minutes, then hours and minutes, where the seconds are only noise but the minutes past the hour still count. Under a minute it says `0 minutes`. It is drawn with SwiftUI's live offset format, which writes the units' full names; iOS has no self-updating form with `min` or `h`. Before iOS 18 it is drawn as `W.Relative(date)`. Android draws it as the same counting-up clock as every `W.Relative` (see [Known gaps on Android](#known-gaps-on-android)).

**The system's times are in the app's language.** The widget extension has no localizations of its own, so iOS would write "secs" and "minutes" in English whatever the app shows. Spine writes the language the app shows, `ISpineStrings.Culture`, to the App Group at launch and whenever it changes, and the renderer writes the times in it. That works for any language, also one the app chooses in its own settings rather than the phone's, and widgets are redrawn when it changes. An activity takes the new language at its next update. Before the app has run, the renderer matches the app's `CFBundleLocalizations` against the user's languages, as iOS does for the app itself. The user's region still decides the formats. The result reads `1 min, 49 s` and `1 timme, 5 minuter` in Swedish, and `1 Min., 54 Sek.` and `1 Stunde und 5 Minuten` in German.

#### Why a Dynamic Island holding one clock can still span the screen

Self-updating text takes every point offered to it inside a Live Activity. It is a SwiftUI bug of long standing — plain `Text` does not share it, and it applies to `.timer` and `.relative` alike, so shortening the string changes nothing. The island grows to the width the text claimed, and the other region is left with a gap that reads as a layout mistake. [Apple Developer Forums thread](https://developer.apple.com/forums/thread/723316)

There is no fix from inside the layout. `.fixedSize` was tried in Spine's renderer and made it worse: the text drew as nothing and the width stayed. The workaround the thread settles on is a hard-coded `.frame(width:)` wide enough for the longest value, which a framework cannot pick on an app's behalf.

**So put the ticking where there is room.** A `W.Timer` or `W.Relative` belongs on the lock screen or in the expanded presentation. Give the compact and minimal regions a plain `W.Text` — a value, a stamp, a symbol — and the island sizes to it. Apple's own guidance points the same way: keep each compact region to roughly 44 pt, which is a glance, not a sentence. See [Human Interface Guidelines: Live Activities](https://developer.apple.com/design/human-interface-guidelines/live-activities) for what each presentation is meant to carry.

The Showcase's server activity (`Pages/LiveActivities`) is laid out this way.

Live Activities have a different model: the app updates the content directly, as often as it likes while it runs, and timer text is system-drawn there too. That is why a countdown in the Dynamic Island never needs a reload.

One caveat when the app fakes its clock (a demo mode, a time machine): timer nodes are drawn against the **device** clock, so a simulated date renders as a countdown that has already expired. That is the platform, not Spine.

## Real-time data

Consider a widget showing a value a cloud API refreshes every five minutes. **The app alone cannot reach that interval on iOS**, for the widget or the activity. What works in this class of app is a **server** that polls and pushes; the app itself gets a handful of background runs per hour.

| Surface | App only | With server push |
|---|---|---|
| iOS widget | The extension could fetch in its timeline provider, but the system grants ~40–70 reloads a day — every 15–60 min | iOS 26 reloads by push with [`SpineWidgetsPush`](#reloading-by-push); as far as is known it still counts against the same budget |
| iOS Live Activity | Only updates while the app runs. `BGAppRefreshTask` gives a few runs an hour, irregularly, ~30 s at a time | An APNs `liveactivity` push every 5 min works. `NSSupportsLiveActivitiesFrequentUpdates` raises the budget. For a subject with no end, see [keeping one on screen around the clock](#keeping-one-on-screen-around-the-clock) |
| Android widget | `Refresh(after)` runs the provider from an inexact alarm, in practice every 15 min or so under Doze; a foreground service can update freely | An FCM data message every 5 min; the service updates widget and Live Update at once |

The plugin gives the app every piece of that: a [remote source](#remote-source) for the widget, [push tokens](#updating-by-push) for the activity, [background runs](#background-runs) to keep tokens fresh. What it cannot give is the server, and without one the honest options are a pre-computed timeline, the background runs, and system-drawn timers — which between them cover "next start", today's schedule, and a countdown, but not a live sensor reading.

## Example: a tear-off calendar

An almanac app built on Spine shows today's page of a tear-off calendar — weekday, date, month, week number, name days, holidays — on the home screen and the Lock Screen, and turns the page at midnight with the app closed. It puts most of this page together:

| Piece | How |
|---|---|
| **The page** | Drawn with Skia by the same painter the app uses for its own page — its display typeface, the date at an exact size, rings at the top — because no `W.Text` can look like print. Rendered at the widget's proportions, stored with `StoreAssetAsync`, shown with `W.Image` in `Small`. |
| **Sixty days ahead** | One entry per local midnight, sixty of them, the first dated now. The platform turns the page; the app rebuilds the whole timeline at every launch and background. No `Refresh(after)`. See [A timeline that runs for weeks](#a-timeline-that-runs-for-weeks). |
| **64 slots** | Pictures are stored as `leaf-{day.DayNumber % 64}.png`. Sixty entries in sixty distinct slots, the container never holds more than 64 pictures, and a rebuild only overwrites slots of days already gone. See [Rotating slots](#rotating-slots). |
| **A theme per day** | Every entry carries `new WidgetSurface(sky, ThemeAsset(theme))` — a picture for the month, or for Midsummer, Lucia or Christmas — so the background changes at midnight with the page. The theme pictures are a fixed set, stored once. See [Backgrounds and boxes](#backgrounds-and-boxes). |
| **Lock Screen, circular** | A small white page with the date **cut out** of it (`SKBlendMode.Clear`), so the wallpaper shows through the digits in the Lock Screen's tint. See [Lock-screen widgets](#lock-screen-widgets). |
| **Lock Screen, rectangular and inline** | Plain `W.Text` in semantic colors. The inline text starts with `"· "` because iOS prints its own date before it. |
| **A second kind** | The same page on a quiet gradient instead of the season's picture, for users who want less color — a second `<SpineWidget>` item and a second `[Widget]` class sharing the painter and the timeline code. |

Nothing in it needs the app to run at midnight, and nothing in it needs a server.

## Best practice

**Design for the snapshot, not for the app.**

- Write everything the widget will need up front: every entry with its date, every picture stored, every surface named. The widget runs without the app; assume the app will not run again for days.
- Anything that counts is a `W.Timer` or `W.Relative`. Computed text such as `"in 12 min"` stands still until the next rebuild.
- Put known changes in the timeline, not in reloads. Entries are free; reloads are budgeted at 40–70 a day on iOS. See [Update budgets](#update-budgets).
- Start the timeline with an entry for now, and for per-family trees give every declared family a tree — or use one tree with `W.Adaptive`.

**Keep the tree small and the pictures few.**

- Prefer the vocabulary where it is enough: text follows the user's text size and the platform's typography, which a picture cannot.
- Draw a picture when the design needs it, at the widget's size in points × 3, and keep the drawing code free of MAUI so it can be tested outside the simulator.
- Never give assets an id per day or per item — they are never deleted. Use a fixed set of [rotating slots](#rotating-slots), more than the timeline has entries.
- Store pictures before writing the timeline that names them.

**Respect the user's appearance.**

- Use semantic colors (`Primary`, `Secondary`, `Accent`, `Surface`, `OnAccent`) unless the surface is fixed; on a fixed surface, give every text a fixed color.
- Expect Tinted and Clear on iOS: everything is drawn white there. Mark a picture `.FullColor()` only when its colors carry meaning, such as a logo or a photo.
- Design Lock Screen pictures as white and alpha, and let the wallpaper through the holes.

**Live Activities are a glance, not an alarm.**

- Start one only from a user's action, and hide the button when `AreActivitiesEnabled` is false.
- Put the subject in the kind (`$"delivery:{id}"`) and ask `Active` rather than keeping a handle.
- Put clocks on the Lock Screen and in the expanded island; give the compact and minimal regions a plain text or an icon.
- Always set `staleAt`, a little past the next expected update.
- Subscribe to `ActivityEnded` right after `builder.Build()` if a server needs to know an activity is gone.
- Anything the user must not miss is a notification, not an activity.

**Make failures visible.**

- A placeholder that looks like real data reads as a widget that works. Let a [remote source](#remote-source)'s fallback say it is a fallback, and show the age of data with `W.Relative`.
- Read the log: Spine names a kind without a provider, an empty timeline, a refused start, a remote fetch that failed, and a tap with nowhere to go.

## Testing

- **Launch the app once after installing.** It writes the first timeline and, on iOS, registers the extension; a widget placed before that shows a dash until the app has run.
- **Widget gallery (iOS simulator).** Long-press the home screen → *Edit* → *Add Widget*, search for the app, and swipe through the families. While the gallery is open the Dynamic Island shows a running activity's compact presentation.
- **Lock-screen widgets (iOS simulator).** After *Lock* the simulated iPhone may sit in always-on and ignore touches: press *Home* to wake it, then long-press the wallpaper → *Customize*. Circular and rectangular go in the widget box below the clock; the inline one by tapping the date line. The dark square behind a widget while the gallery is open is the selection highlight, not the widget's background. After installing a new build, lock and wake to see the new timeline.
- **Timeline turns.** Write a test build whose entries are two minutes apart, terminate the app, and watch the widget change with only the extension running.
- **Live Activity on the Lock Screen.** Start it from the app, lock, and wait a few seconds. A **slow** swipe to the left on the activity dismisses it; a quick one unlocks the phone instead. The bridge logs every dismissal and end: `xcrun simctl spawn booted log show --last 3m --predicate 'eventMessage CONTAINS "SpineWidgetBridge"'`. The extension logs under `[SpineWidgets]`.
- **Pushes in the simulator.** `xcrun simctl push` hands the payload straight to SpringBoard: it never runs a notification service extension, so anything a service extension adds — an image, a mutated body — appears only with a real APNs push, which the simulator on Apple silicon can receive.
- **Background runs** cannot be exercised in the simulator. On a device, pause in the debugger and run the `_simulateLaunchForTaskWithIdentifier:` command in [Background runs](#background-runs).
- **Controls (iOS simulator).** Swipe down from the top-right corner for Control Center, tap **+** → *Add a Control* and search for the app; drag a control's corner to show its title and status. Taps in Control Center reach the app like on a device; `[SpineWidgets] control toggle … handled by the app in … ms` in the log says the intent ran in the app's process.
- **Tiles (Android).** `adb shell cmd statusbar add-tile <package>/plugin.maui.spine.widgets.SpineControlTile0` adds the first control's tile, `click-tile` taps it and `remove-tile` removes it. A force-stopped app's tile does nothing until the app is launched again; that is Android's stopped state, not Spine.
- **Android.** Place the widget from the launcher's widget picker; logcat's `SpineWidgets` tag has the receiver's messages. An emulator reaches a server on your machine through `adb reverse`.
- **Windows.** Install the MSIX, open the board (Win+W), **+**, pick the app and the widget. The board starts the app by itself when it shows a widget and the app is not running; the process has no window, and ends a minute after the board stops showing its widgets. A tap on a button or on the widget reaches that process at once.
- **Pictures.** Render the painter from a unit test or a console app and look at the PNG before building for a device.

## Troubleshooting

| Symptom | Cause |
|---|---|
| The widget is not in the gallery | The kind has no `<SpineWidget>` item, or the app was never launched after install. |
| The widget renders but a node is missing | A tree the renderer does not understand, or an icon name with no matching SVG (and, on iOS, no SF Symbol of that name). |
| The widget shows only "—" (Android) | It was placed before the app ever built it; the receiver has asked the provider, and the next launch or background pass fills it. |
| The widget shows only "—" in one family (iOS) | The entry's per-family dictionary has no tree for that family, and there is no shared tree. Add one, or build a single tree with `W.Adaptive`. |
| A picture is missing | Its id was not stored, or was stored after the timeline was written; the id is a file name and must match exactly, extension included. |
| An earlier entry's picture changed | A later rebuild stored a different picture under the same id. Give entries that differ ids that differ; see [rotating slots](#rotating-slots). |
| A Lock Screen widget loses its colors | iOS draws accessories in one tint; see [Lock-screen widgets](#lock-screen-widgets). |
| The countdown stands still | Text the app computed instead of a `W.Timer` node. |
| A button changes the widget only after the app is opened (iOS) | The intent ran in the extension: the app bundle has no `Metadata.appintents` in its root, or the one there is stale. The build writes it from the bridge framework; `rm -rf obj/spinewidgets` and build again, and check the `.app` root. |
| A control is not in iOS's control gallery | The kind has no `<SpineControl>` item, the device runs iOS 17, or the app was never launched after install. |
| A control's icon is a question mark (iOS) | Its `Icon` is an app SVG with no custom symbol: run `spine-symbols` on it and set `SpineWidgetsAssetCatalog`. |
| A tile shows the item's name and a dot (Android) | The app has not stored a state yet, or the icon's SVG was not found (logcat `SpineWidgets`). |
| `StartAsync` returns `null` | Live Activities are off in Settings, or the app was not in the foreground. On Android: the notification permission was denied, or the device is older than Android 16. |
| The app is not in the widget board's picker (Windows) | The app is unpackaged (`WindowsPackageType` `None`), or was never installed as MSIX. The board lists only packaged apps whose manifest declares the provider; the build adds it to a packaged build only. |
| A Windows widget shows only "—" | The app has not built that kind yet. The board started the app for it and asked the provider; open the board again a moment later. |
| The board's **Add widget** button is grey for a widget (Windows) | The widget does not offer medium, where the board adds new widgets: its `WindowsFamilies` leaves `Medium` out, which the build warns about. |
| `Add-AppxPackage`: *0x800B0109* | The signing certificate is not trusted on this machine; see [Windows](#windows). |
| `Add-AppxPackage`: *0x80073CFB*, the package is already installed | A rebuild of the same commit has the same MSIX version; pass a higher `-p:SpineMsixVersion=…`. |
| Build error about the App Group | The app's `CodesignEntitlements` does not list the group; see [setup](#3-give-the-app-the-app-group-entitlement). |
| `SIGKILL (Code Signature Invalid)` at launch | A stale app bundle. Delete `bin/…/<App>.app` and `obj/…/<rid>/codesign` and build again. |
| Build error naming the extension's App ID and App Group | No installed profile matches `$(ApplicationId).$(SpineWidgetsExtensionName)`; see [setup](#4-register-the-extension-in-the-developer-portal-for-device-builds). The build stops here rather than producing an app that cannot install. |
| `0xe8008015` — *A valid provisioning profile for this executable was not found* | An older build, from before Spine embedded the extension's profile. The message names the app, but the bundle without a profile is the `.appex` inside it. |
| `0xe8008014` — *The executable contains an invalid signature* | Usually a stale artefact from an interrupted or incremental build, often naming a framework such as `libSkiaSharp.framework`. `rm -rf bin obj` and build again. |

## Background

### How it maps on Android

The same C# tree renders on Android without changes; the difference is what the platform gives to draw with, and the section is here so nobody has to discover it in the emulator.

| Spine | Android |
|---|---|
| `<SpineWidget>` item | An `AppWidgetProvider` receiver in the manifest (one of nine the package carries), `appwidget-provider` metadata, the picker's name and description, and `PreviewImage` as `android:previewImage` — all generated into `obj/` by the build |
| `WidgetFamily` | Launcher cells: `Small` 2×2, `Medium` 4×2, `Large` 4×4, `ExtraLarge` 5×4. The smallest declared is the minimum size; from Android 12 the launcher picks the tree for the size the user resized to. Accessory families have no counterpart and are ignored |
| Stacks | `LinearLayout` / `FrameLayout`, nested with `RemoteViews.AddView`. The tree's root sits in a frame that centres it on both axes, as SwiftUI does; a stack fills the width, a root text or image narrower than the widget is centred |
| `W.Text`, `W.Timer`, `W.Relative` | `TextView` and `Chronometer`; `LargeTitle` 28 sp, `Title` 22 sp, `Headline` 16 sp, `Body` 14 sp, `Caption` 12 sp |
| `W.Icon` | The rasterized SVG as an `ImageView`, tinted through `setColorFilter` (see [Icons](#icons)) |
| `WidgetColor` | Semantic colors resolve in the launcher's theme (light and dark) from Android 12; `Green` … `Blue` are the iOS system palette in both variants; hex is hex |
| `WidgetTimeline.Background` | The root's rounded background drawable tinted through `setBackgroundTintList` from Android 12; `setBackgroundColor` below, which loses the corners |
| `WidgetTimeline.Background(gradient)` / `BackgroundImage` | Bitmaps in views behind the tree, clipped by the root's outline from Android 12 |
| `WidgetSurface` on an entry | The same three, taken from the entry that applies now instead of the timeline |
| `.Padding` / `.Background` / `.CornerRadius` | `setViewPadding` (start and end swapped in a right-to-left language), `setBackgroundColor`, and from Android 12 `setViewOutlinePreferredRadius` with `setClipToOutline` |
| `.Margin` | `setViewLayoutMargin` (start, top, end, bottom; a stack's spacing adds to the leading side) from Android 12; below, a frame padded by it (`spine_widget_margin`) |
| `WidgetTimeline` entries | The entry that applies now is drawn, on its own surface when it has one; an inexact alarm redraws at the next entry's date, another runs the provider `Refresh(after)` the last one |
| `OpenUrl` | A `PendingIntent` to a small activity in the package that forwards the URL to the app's own main activity; the scheme is registered on it by the build |
| `W.Button` | A `PendingIntent` broadcast to the widget's receiver, which runs the handler in the app's process |
| `RemoteSource` | Fetched by the receiver at the refresh alarm and cached beside the app's document |
| Background runs | An alarm to a receiver of the package, booked when the app stops and after each run |
| `IWidgetLinkHandler` | Called at a cold start and while the app runs, exactly as on iOS: the link comes in through Spine's [link service](links.md) |

The receivers run in the app's own process, so there is no shared container and no separate memory budget; the timeline documents live under the app's files directory.

### How it maps on Windows

| Spine | Windows |
|---|---|
| `<SpineWidget>` item | A `Definition` in the manifest's widget extension, its sizes from `WindowsFamilies` or `Families`, always with medium unless `WindowsFamilies` leaves it out (see [Families](#families)) |
| `WidgetFamily` | The board's sizes, one column wide: small a strip, medium near square, large tall. Each draws the family of its name; a timeline without it draws the nearest one, and one shared tree draws `W.Adaptive`'s entry for that family. The content is centred in the whole widget, as on iOS: the board's header takes 41 points at the top, so Spine leaves the same room under the content, and a root `W.Image` without a height is drawn as tall as the widget less the header's room at both ends |
| The provider | `IWidgetProvider` from the Windows App SDK, served by the app's own process. If the app is not running, COM starts it with its window hidden: the window cannot take focus, which would close the board, and it shows once the user opens the app. A process the board started ends a minute after the board stops showing its widgets |
| The tree | An Adaptive Card 1.5, sent with `WidgetManager.UpdateWidget`. A `VStack` is a container, an `HStack` a column set (a `Spacer` a stretching column), text a text block |
| `WidgetTimeline` entries | The entry that applies now. While the process runs, a timer sends the next entry at its date; the board asks for the current one each time it shows the widget, so an entry that turned while the app was closed is drawn then |
| `W.Icon`, `W.Ring`, `W.Progress`, `W.Sparkline` | Pictures drawn with Skia and carried in the card as data URIs, one per theme when the colour differs between light and dark |
| `W.Image`, `BackgroundImage`, `WidgetSurface` | The stored picture as a data URI, at most 640 pixels on its long side; the surface's colour, gradient and picture are one picture behind the card |
| `WidgetColor` on text | The card's named colours: `Secondary` subtle, `Accent` and `Blue` accent, `Green` good, `Red` attention, `Orange` and `Yellow` warning. A colour of the app's own becomes light or dark text, whichever it is nearer, chosen per theme for a pair |
| `.Padding` / `.Background` / `.CornerRadius` | Columns and rows of the padding's size around the content; the colour as a picture behind the stack; `roundedCorners` |
| `W.Timer`, `W.Relative` | Minutes (`42 min`), or hours and minutes (`1:05`), redrawn every minute while the board shows the widget |
| `W.Button` | `Action.Execute`; the board calls the provider, which runs `IWidgetActionHandler` and rebuilds the widget, with the app's window still hidden |
| `OpenUrl` | A tap on the widget: the provider brings the app's window forward and passes the link to `IWidgetLinkHandler`, or opens `OpenWith`'s page. No URL scheme is involved, since Windows asks *Did you mean to switch apps?* when the board opens one |
| `RemoteSource` | Fetched by the app at each rebuild and at the refresh time while it runs, and cached as on Android |
| `.On(WidgetPlatform.Windows, …)` | Overrides for the board, at the place `HomeScreen` and the family drawn |

The app's process is also where every rebuild happens. Windows has no background refresh for a closed app, so a widget is rebuilt at launch, when the window is hidden, after a button, and on `RefreshAsync`. A timeline that covers the days ahead, as an almanac's does, keeps the widget right without any of them.

## Limits

What Spine widgets cannot do, and what to do instead.

| Not possible | Why | Instead |
|---|---|---|
| Run C# when an entry turns, or when WidgetKit reloads | There is no .NET in the extension; iOS kills it at ~30 MB | Pre-compute entries; a [remote source](#remote-source) for content that changes while the app sleeps |
| Update a widget more often than the platform allows | iOS budgets reloads at roughly 40–70 a day; Android's alarms are inexact | `W.Timer` / `W.Relative` for time; entries for known changes; a Live Activity for live values |
| Delete a stored asset | No API for it | [Rotating slots](#rotating-slots) |
| Custom fonts, shapes other than a ring, shadows, charts other than a sparkline | The vocabulary has to mean the same on SwiftUI and `RemoteViews` | [Pictures drawn by the app](#pictures-drawn-by-the-app) |
| Fixed widths or heights on stacks | Not in the vocabulary | `W.Spacer()`, nested stacks, a `height` on `W.Image`, a picture |
| More than nine widget kinds | WidgetKit holds ten per bundle and one is the Live Activity; Android carries nine receivers | One kind with several families, or `W.Adaptive` |
| A configurable widget (the user picks a city, an account) | Spine's widgets are static configurations; there are no App Intent parameters | Separate kinds, or a setting in the app the provider reads |
| A transparent widget on iOS | iOS draws its own opaque background under a clear one | Only on Android; on iOS the user's Clear appearance |
| Colors on the Lock Screen | iOS draws accessories in one tint | White and alpha |
| Lock-screen widgets on Android | Android has none | — |
| Start a Live Activity from the background on iOS | ActivityKit starts one only in the foreground | Push-to-start from a server |
| Keep a Live Activity longer than eight hours on iOS | The system ends it | Start a new one; see [Keeping one on screen around the clock](#keeping-one-on-screen-around-the-clock) |
| Color a Live Update on Android | Android does not promote a colorized notification | `LiveUpdatePresentation.Layout`, which colors the tree's own text and graph (not a background) and gives up the chip |
| Widgets on an unpackaged Windows app | The widget board knows only packaged apps (MSIX) | Package the app; see [Windows](#windows). The services are no-ops otherwise; check `IsSupported` |
| A Live Activity on the Mac | ActivityKit does not exist on macOS | A widget, or a notification |
| A control drawn from the tree vocabulary | A control is a fixed template, and iOS draws only symbols in one | `Title`, `Status`, `Icon` (an SVG, made a custom symbol), `Tint` |
| A control with a parameter (the user picks which light) | Spine's controls are static; there is no configuration intent | One kind per choice |
| Controls on the Mac or on Windows | Mac Catalyst apps have no Control Center controls; Windows has no equivalent | — |
| A ticking clock on Windows | A card is a snapshot; nothing on the board counts | `W.Timer` and `W.Relative` are drawn in minutes and redrawn every minute while the board shows them |
| Text in a colour of the app's own on Windows | A card names its colours (`accent`, `good`, `light`, `dark`…) | A fixed colour becomes the light or dark text it is nearest; a picture for an exact colour |

### Known gaps on Android

- `W.Relative` is a chronometer counting up (`03:12`), not "3 min ago" — `RemoteViews` has no system-drawn relative text, and a text the app computed would stand still. `rounded: true` and `ago: true` are drawn the same way.
- `W.Spacer` only stretches inside a stack that is wider than its content; stacks are full-width, so the usual `HStack(text, Spacer(), timer)` works, a spacer in a nested vertical stack does not.
- No custom fonts and no rounded design: `RemoteViews` cannot set a typeface.
- A ZStack's layers and a VStack child with `HorizontalOptions` each sit in a thin frame whose gravity places them (`spine_widget_align_layer`, `spine_widget_align_row`): `RemoteViews` cannot set a child's `layout_gravity`, but it can set a `LinearLayout`'s gravity. A ZStack used to put its layers at the top left; it now centres them, as iOS does.
- `W.Icon`'s `size` needs Android 12; below it an icon stays 20 dp.
- `.CornerRadius` needs Android 12; below it a stack's background is square, and so is a widget's own `Background` — `RemoteViews` can neither clip nor tint there.
- Stack spacing needs Android 12; below it children sit edge to edge.
- Nine widget kinds, as on iOS.

### Known gaps on Windows

- **Colours of text are names.** A card cannot draw text in an exact colour; draw a picture where the exact colour matters.
- **No layers.** A `ZStack` whose bottom layer is a stored picture becomes a container with that picture behind the rest; any other `ZStack` draws its layers top to bottom.
- **No margins.** `.Margin` is not drawn; padding is.
- **Clocks count in minutes.** The board does not tick, so a timer shows minutes and is redrawn every minute while it is on screen.
- **Sparklines are straight.** The line joins the points with straight segments, not the monotone curve of the other platforms.
- **No Live Activities and no controls.** Windows has neither; the services say so (`AreActivitiesEnabled`, `IControlService.IsSupported`).
- **The sizes and insets were measured** on Windows 11 build 26300 at 150 %: the board draws the card at the widget's full height, with 41 points above the content for its header and 5 below. A board that draws them otherwise leaves a margin under the surface, crops it, or moves the content off centre.

## Sample

Samples: `samples/MauiSpineSampleApp/Widgets/` (`SampleWidget.cs`, `CardWidget.cs`, `PushWidget.cs`, `RemoteWidget.cs`, `PictureWidget.cs`)

## See also

- [Human Interface Guidelines: Live Activities](https://developer.apple.com/design/human-interface-guidelines/live-activities) — what each presentation is for, and how much they can carry
- [Apple Developer Forums: `.timer` text expands too much in a Live Activity](https://developer.apple.com/forums/thread/723316) — the width behaviour described above
- [Spine.Widgets proposal](../proposals/spine-widgets.md) — the architecture, the platform survey, and the spike this grew out of
