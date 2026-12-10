# Issue #1037 — Links: one reception and one route table for app links, push routes and widget links (D7)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1037
**Branch:** issue/1037-links
**Status:** Completed

## Plan

Step D7 of `docs/plans/out-of-the-box.md`, decided as "reception and a route table".

1. A pure core in the main package (`Core/Links`): what a link's path is, patterns with typed parameters, the
   link a handler gets, and a router that holds links until the app's first page is in place. Unit tests.
2. `options.Links` on `SpineOptions`: `Map(pattern, handler)` and `OpenWith<TPage[, TParameter]>(pattern)`.
3. One link service that receives every URL the app is opened with: the scene and app-delegate entry points
   and browsing activities on iOS and Mac, `OnCreate` / `OnNewIntent` on Android, protocol activation on Windows.
4. `ISpineLinks` (follow a link from code) and `ISpineLinkHandler` (a package's own links) in `.Common`; the
   widgets' and the Microsoft sign-in's own `OpenUrl` hooks move onto the latter; an opened notification's
   route goes through the former.
5. `SpineLinkScheme` and `SpineLinkHost`: the Info.plist scheme, the associated-domains entitlement and a
   generated Android activity with the intent filters.
6. A sample route in the Showcase, the wiki page, `upgrading.md`, the plan, the skills.

## Changes

- `src/Plugin.Maui.Spine/Core/Links/`: `SpineLink` (path, parameters, query, `Get<T>`, `GetOrDefault<T>`),
  `LinkPattern`, `ParsedLink`, `LinkRouter`, `SpineLinkOptions` (`Map`, `OpenWith`).
- `src/Plugin.Maui.Spine/Services/LinkService.cs`: the reception on iOS, Mac Catalyst and Android, and
  `ISpineLinks`. `Platforms/Windows/MauiAppBuilderExtensions.Windows.cs`: protocol activation, at start and
  redirected. `Platforms/Android/SpineLinkActivity.cs`: the base of the generated activity.
- `src/Plugin.Maui.Spine.Common`: `ISpineLinks`, `ISpineLinkHandler`, `SpineLinkSource`; the build's
  `SpineLinkScheme` / `SpineLinkHost` (`SpineLinkHosts`) and the `_SpineGenerateLinkActivity` target.
- `Plugin.Maui.Spine.Widgets`: its `OpenUrl` / `SceneOpenUrl` hooks and its `OnCreate` / `OnNewIntent` link
  handling are gone; a `ISpineLinkHandler` takes `<ApplicationId>://widget/<kind>`. A widget without an
  `IWidgetLinkHandler` and without `OpenWith<TPage>` now leaves its link to the routes (`/widget/<kind>`). The
  Windows board's open goes through `ISpineLinks`.
- `Plugin.Maui.Spine.Authentication.Microsoft`: the broker's answer on iOS arrives through `ISpineLinkHandler`.
- `Plugin.Maui.Spine.PushNotifications`: an opened notification's `Route` is followed through the routes after
  `OnOpenedAsync`.
- Showcase: `SpineLinkScheme` `spineshowcase`, the routes `/room/{id}` and `/sample/{title}`.
- Tests: `LinkRouterTests` (37 cases: paths, patterns, conversion, order, the cold-start wait, the unknown
  line, a throwing route, a package's links, a notification route without routes).
- Docs: `docs/wiki/links.md`, `push-notifications.md`, `widgets.md`, `getting-started.md`, `upgrading.md`,
  `README.md`, the plan, the `spine-setup`, `spine-page` and `spine-notifications` skills.

## Decisions

- **The path of a custom-scheme link includes what stands in the host's place** (`myapp://game/42` is
  `/game/42`), so one pattern serves the custom scheme, the app link and a notification's route.
- **Typed parameters are a constraint, not only a conversion**: `/game/{id:int}` does not match
  `/game/final`, so a typed and an untyped route can share a prefix. Conversions are culture-invariant.
- **A link is never logged**, not its path or values either, and a throwing route is reported by exception
  type only (a message can quote the link). The unknown line is said once per run.
- **Links run one at a time, in order, on the main thread, after `SpineReadiness.WhenRootSet`.** A cold-start
  link therefore needs no buffer of its own beyond the queue.
- **A notification's route in an app that maps no routes is left to the app in silence**, so existing
  handlers that read `Route` keep working unchanged. An app that maps routes removes its own navigation on
  the route (documented; both would open the page twice).
- **A button's tap on a notification is not routed**: the route says what the notification opens, a button
  means something else.
- **Android uses a pass-through activity generated in the app**, not intent filters on `MainActivity`: the
  build cannot add attributes to the app's own activity, and .NET for Android writes the manifest entry from
  the generated class's attributes. Its base class is public in the main package so the generated code is
  three lines.
- **Windows has no build step**: the protocol goes in `Package.appxmanifest`, which the app owns. The Windows
  code is not compiled on this machine.
- **The widgets' Android pass-through activity and scheme stay**: installed widgets hold pending intents
  that name them.
- **A link is not followed again when Android reopens the app from the recent apps** after the process was
  gone: the activity then gets its first intent again, marked `LaunchedFromHistory`, and a code in it must not
  be used twice. A recreated activity in a live process is covered by a mark on the intent.
- **`UISceneConnectionOptions.UrlContexts` and `UserActivities` are null when the app is started by something
  else**, whatever the binding's annotation says; the first run crashed there.

## Verification

- Core tests 254, Controls tests 187.
- iPhone 17 Pro simulator: `spineshowcase://room/kitchen` with the app open, `spineshowcase://room/office?from=cold`
  with it closed, the score widget's link (`<ApplicationId>://widget/score`) with it closed, and a link no
  route takes.
- Android emulator: the same four with `am start -a android.intent.action.VIEW -d …`; the unknown line once
  in logcat for two unknown links, without their content.
- The generated Android activity and the entitlement with two hosts, by running the two targets.
- Not checked: universal links and Android app links against a real host (the files on the server are the
  app's), Windows (not built here), the Microsoft broker's answer (needs the broker app), a notification
  opened on a device, the Mac app (built, not run).
