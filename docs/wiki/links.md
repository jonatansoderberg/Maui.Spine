# Links

A link that opens the app, a notification's route and a widget's link all say the same thing: *show this*.
Spine receives them on every platform, holds one that arrives while the app is starting until the first
page is in place, and looks them up in one table of routes.

## Platforms

| | iOS, Mac Catalyst | Android | Windows |
|---|---|---|---|
| Custom scheme | Yes | Yes | Yes, with the manifest entry |
| App links | Universal links | App links with `autoVerify` | No |
| A link that starts the app | Held until the first page is in place | The same | The same |
| A link while the app is open | Runs at once, after any link still being handled | The same | The same, the window comes forward |

## Setup

```xml
<!-- The app's project: the scheme and the hosts whose links open the app -->
<PropertyGroup>
  <SpineLinkScheme>myapp</SpineLinkScheme>
</PropertyGroup>
<ItemGroup>
  <SpineLinkHost Include="example.com" />
</ItemGroup>
```

```csharp
// MauiProgram
builder.UseSpine(options =>
{
    options.Links.OpenWith<GamePage, int>("/game/{id:int}");
    options.Links.Map("/invite/{code}", (link, services) =>
        services.GetRequiredService<IInvites>().AcceptAsync(link.Get<string>("code")));
});
```

`myapp://game/42`, `https://example.com/game/42`, a notification with the route `game/42` and
`ISpineLinks.OpenAsync("/game/42")` now all open `GamePage` with `42`. There is no `OpenUrl`,
`SceneOpenUrl`, `ContinueUserActivity`, intent filter or `OnNewIntent` in the app.

## Routes

A pattern is a path of literal segments and parameters in braces. A parameter may name its type:

| Pattern | Matches | Does not match |
|---|---|---|
| `/game/{id}` | `/game/42`, `/game/final` | `/game`, `/game/42/stats` |
| `/game/{id:int}` | `/game/42` | `/game/final` |
| `/day/{day:date}` | `/day/2026-12-10` | `/day/10-12-2026` |
| `/settings` | `/settings`, `/Settings` | |

The types are `int`, `long`, `double`, `decimal`, `bool`, `guid`, `date` (`yyyy-MM-dd`) and `string`, all read
the same way whatever the device's language. Routes are tried in the order they were mapped, so a typed
route before an untyped one (`/game/{id:int}`, then `/game/{name}`) sends each link to the right one.
Literal segments match without regard to case. A pattern that cannot be read throws when it is mapped, at
startup.

What a link's path is:

| Link | Path |
|---|---|
| `https://example.com/game/42?tab=stats` | `/game/42` |
| `myapp://game/42` | `/game/42` (a custom scheme has no host of its own: what stands there is the first segment) |
| `myapp:/game/42`, `myapp:///game/42` | `/game/42` |
| `game/42`, `/game/42` (a notification's route, or the app's own call) | `/game/42` |

### A page

```csharp
options.Links.OpenWith<SettingsPage>("/settings");
options.Links.OpenWith<GamePage, int>("/game/{id:int}");
options.Links.OpenWith<RoomPage, RoomId>("/room/{id}", link => new RoomId(link.Get<string>("id")));
```

`OpenWith<TPage, TParameter>` with one parameter in the pattern converts it to the page's parameter by
itself; give the function when the page's parameter is a type of the app's own or needs more than one
value. The page is opened with `INavigationService.NavigateToAsync`, so its [guards](guards.md) run as
for any other way in.

### A handler

```csharp
options.Links.Map("/game/{id:int}", async (link, services) =>
{
    var tab = link.GetOrDefault("tab", GameTab.Summary);        // an optional query value
    await services.GetRequiredService<INavigationService>()
        .NavigateToAsync<GamePage, GameRequest>(new(link.Get<int>("id"), tab));
});
```

| `SpineLink` | |
|---|---|
| `Get<T>(name)` | A parameter, or a query value when the route has no parameter of that name. Throws when it is missing or not a `T` |
| `GetOrDefault<T>(name, fallback)` | The same for a value that may be missing: an optional query value |
| `Parameters`, `Query` | The values as text, by name |
| `Path` | `/game/42` |
| `Uri` | The whole link when it came as a URL; `null` for a path |
| `Source` | `Url` (the system opened the app with it), `Notification` or `App` |

A handler runs on the main thread, after the app's first page is in place, one link at a time in the
order they came. It runs **before any guard**: a handler that redeems a code or loads something for a
signed-in user checks that itself, or navigates to a guarded page that does the work.

### From the app's own code

```csharp
public sealed class ScanViewModel(ISpineLinks links)
{
    Task OnScannedAsync(string text) => links.OpenAsync(text);   // true when a route took it
}
```

## What sends links through the table

| Source | What arrives |
|---|---|
| A custom-scheme link (`myapp://…`) | Its path, with what stands in the host's place as the first segment |
| An app link (`https://example.com/…`), a universal link on iOS and Mac | Its path |
| An opened notification, local or pushed | `PushMessage.Route` (`spine.route` in the payload), a path or a whole link. `IPushNotificationHandler.OnOpenedAsync` is still called first; an app that maps routes does not navigate on the route there. A button's tap is the handler's alone |
| A widget's link | The provider's `IWidgetLinkHandler` or `UseSpineWidgets(o => o.OpenWith<TPage>())` take it, as before. With neither it comes to the routes as `/widget/<kind>` with the link's query values |

A package can take links of its own before the routes by registering an `ISpineLinkHandler`
(Spine's widgets do, and the Microsoft sign-in broker's answer on iOS).

## A link nothing matches

Nothing happens, and the console says so once:

```text
[Spine] A link to the app matched no route in options.Links, and Spine did nothing with it. Links are not logged; this is said once.
```

**Spine never writes a link, its path or its values to the console or a log.** A link can be a gift
code or a pairing token, and logs travel. When a route's handler throws, the console names the
exception's type only. Keep to the same rule in a handler.

## What the build writes

| Platform | From `SpineLinkScheme` | From each `SpineLinkHost` |
|---|---|---|
| iOS, Mac Catalyst | The scheme in `CFBundleURLTypes` of the Info.plist | `applinks:<host>` in the `com.apple.developer.associated-domains` entitlement. An app with an entitlements file of its own is told to add it there |
| Android | An activity with an intent filter for the scheme (`VIEW`, `DEFAULT`, `BROWSABLE`) | An intent filter for `https` and the host, with `autoVerify` |
| Windows | Nothing: see below | Nothing |

`SpineLinkHosts` (a property, hosts separated by semicolons) gives the same items as `SpineLinkHost`.

On Android the activity is not the app's own: it hands the link to the launcher activity and ends, so
the app's `MainActivity` needs no intent filter and no `LaunchMode` change for links.

### Windows

A packaged app declares its scheme in `Platforms/Windows/Package.appxmanifest`, inside `<Application>`:

```xml
<Extensions>
  <uap:Extension Category="windows.protocol">
    <uap:Protocol Name="myapp" />
  </uap:Extension>
</Extensions>
```

Spine reads the link from the activation that started the app, and from the one a second start hands
to the running app (the default, `options.Windows.AllowMultipleInstances = false`).

## What the app hosts for app links

A host's `https` links open the app only when the host says the app may. That is two files on the web
server, which Spine cannot write:

| Platform | File | Says |
|---|---|---|
| iOS, Mac | `https://<host>/.well-known/apple-app-site-association` (JSON, no extension, served as `application/json`, no redirect) | `applinks.details`: the app's `<TeamId>.<bundle id>` and the paths it takes |
| Android | `https://<host>/.well-known/assetlinks.json` | The package name and the SHA-256 fingerprint of each signing certificate: the upload key's and, for a store build, the store's own |

```json
{ "applinks": { "details": [ { "appIDs": ["ABCDE12345.com.example.myapp"], "components": [ { "/": "/game/*" }, { "/": "/invite/*" } ] } ] } }
```

```json
[ { "relation": ["delegate_permission/common.handle_all_urls"],
    "target": { "namespace": "android_app", "package_name": "com.example.myapp", "sha256_cert_fingerprints": ["AB:CD:…"] } } ]
```

The Associated Domains capability must also be on for the app's identifier at Apple. Until both files
answer, the links open the browser; the custom scheme works without any of it.

## Trying it

```bash
xcrun simctl openurl booted "myapp://game/42"
```

```bash
adb shell am start -a android.intent.action.VIEW -d "myapp://game/42"
```

Run each with the app open and with it closed. The simulator asks whether to open the app first.

## See also

- [Push notifications](push-notifications.md)
- [Widgets](widgets.md#opening-the-app-from-the-widget)
- [Navigation parameters](navigation-parameters.md)
- [Guards](guards.md)
- [Searchable items](searchable-items.md)
