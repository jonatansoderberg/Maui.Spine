# Push (server)

`Plugin.Maui.Spine.Server` is the backend half of Spine.PushNotifications: the register of devices, the tag
expressions that address them, the transports that reach APNs, FCM and WNS, and the endpoints the app
registers through.

The app half is [`Plugin.Maui.Spine.PushNotifications`](push-notifications.md). The two share `Plugin.Maui.Spine.Common`, which is where
`PushInstallation`, the `spine.*` keys and the widget tree model live.

## Platforms

It is a plain `net10.0` library — no MAUI — so an ASP.NET Core service or an
Azure Functions isolated worker can reference it directly. Sending to Windows has not been verified end to end on a real machine ([Limits](#limits)).

## Setup

```bash
dotnet add package Plugin.Maui.Spine.Server
```

```csharp
services.AddSpinePushNotifications(o =>
{
    o.Apple(a =>
    {
        a.TeamId     = cfg["Push:Apple:TeamId"];
        a.KeyId      = cfg["Push:Apple:KeyId"];
        a.PrivateKey = cfg["Push:Apple:PrivateKey"];   // the contents of the .p8 file
        a.BundleId   = "com.example.myapp";
    });

    o.Android(f => f.ServiceAccountJson = cfg["Push:Fcm:ServiceAccount"]);

    o.Windows(w =>
    {
        w.TenantId     = cfg["Push:Wns:TenantId"];     // the Entra app registration
        w.ClientId     = cfg["Push:Wns:ClientId"];
        w.ClientSecret = cfg["Push:Wns:ClientSecret"];
    });

    o.UseInMemoryStore();

    o.AllowTags = (installation, tags) =>
        tags.Where(t => !t.StartsWith("user:") || t == $"user:{installation.UserId}");

    o.Authenticate = request => ValueTask.FromResult(request.Headers.Authorization == expected);
});
```

`AddSpinePushNotifications` validates as it goes: a missing team id or a server with no register throws with the
name of what is missing, rather than failing on the first send.

| Setting | What it does |
|---|---|
| `Apple(...)` | APNs credentials. `Environment` defaults to `PerInstallation`, which trusts what each device reported |
| `Android(...)` | The Firebase service account JSON |
| `Windows(...)` | The Entra app registration WNS authenticates: tenant, client id, secret. See below |
| `UseInMemoryStore()` | Keeps the register in the process. For tests and sample servers |
| `UseAzureTableStore(connectionString, prefix)` | Keeps the register in Azure Table Storage. The tables' names start with `prefix`, `SpinePush` by default |
| `UseStore(...)` | A register of your own — see [The register](#the-register) |
| `AllowTags` | Narrows the tags a client may register. Runs on every registration |
| `AllowTagsAsync` | Narrows them further with a check that waits, such as a purchase ledger (`IPurchaseLedger.IsActiveAsync` / `IsUnlockedAsync` with `CallerKeys.Installation(installation.Id)`). Runs after `AllowTags`, on what it kept |
| `Authenticate` | Gates the registration endpoints. Unset accepts everything |
| `UserId` | The signed-in user of the request. When set, its answer replaces the body's `UserId` and `user:` tags, so `PushTarget.User(id)` reaches only devices that signed in as that user: `o.UserId = request => request.GetSpineUserIdAsync();` with `Plugin.Maui.Spine.Server.Authentication` |

## Sending

```csharp
public interface IPushSender
{
    Task<PushResult> SendAsync(PushTarget target, PushNotification notification, CancellationToken cancellationToken = default);
    Task<PushResult> SendSilentAsync(PushTarget target, IReadOnlyDictionary<string, string> data, CancellationToken cancellationToken = default);
    Task<PushResult> StartLiveActivityAsync(PushTarget target, string kind, LiveActivityLayout layout, PushAlert alert, LiveActivityOptions? options = null, CancellationToken cancellationToken = default);
    Task<PushResult> StartLiveActivityAsync(PushTarget target, string kind, LiveActivityLayout layout, LiveActivityTemplateData template, PushAlert alert, LiveActivityOptions? options = null, CancellationToken cancellationToken = default);
    Task<PushResult> UpdateLiveActivityAsync(PushTarget target, string kind, LiveActivityLayout layout, LiveActivityEvent @event = LiveActivityEvent.Update, LiveActivityOptions? options = null, CancellationToken cancellationToken = default);
    Task<PushResult> UpdateLiveActivityAsync(PushTarget target, string kind, LiveActivityLayout layout, LiveActivityTemplateData template, LiveActivityEvent @event = LiveActivityEvent.Update, LiveActivityOptions? options = null, CancellationToken cancellationToken = default);
    Task<PushResult> BroadcastLiveActivityAsync(string channel, string kind, LiveActivityLayout layout, LiveActivityEvent @event = LiveActivityEvent.Update, LiveActivityOptions? options = null, ApnsEnvironment? environment = null, CancellationToken cancellationToken = default);
    Task<PushResult> RefreshWidgetsAsync(PushTarget target, string? kind = null, CancellationToken cancellationToken = default);
}
```

One call reaches every platform the target matched. Spine builds an `aps` alert for APNs and a
data-only message for FCM, so the app's handler sees the same thing on both, and a toast for WNS
(see [Windows](#windows)).

```csharp
await push.SendAsync(
    PushTarget.Tags("kind:results-published && competition:59691"),
    new PushNotification
    {
        Title = "Resultat klara",
        Body  = "Riverside Middle Distance",
        Route = "competition/59691",
        Channel = "results",
    });
```

### Targets

| Target | Reaches |
|---|---|
| `PushTarget.Tags("a && !b")` | Every installation whose tags satisfy the expression |
| `PushTarget.Installation(id)` | One registration |
| `PushTarget.User("121330")` | Everything tagged `user:121330` |
| `PushTarget.All` | Every registration |

### Tag expressions

Tags combine with `&&`, `||` and `!`, grouped with parentheses, in the syntax Azure Notification
Hubs uses — with no limit on how many tags one expression may name. Tags are opaque strings compared
with ordinal equality, so `user:ABC` and `user:abc` are different tags.

```csharp
PushTagExpression.Parse("kind:pm-published && (competition:1 || competition:2) && !muted");
```

`TryParse` returns the reason and the position instead of throwing.

### Notifications

| Property | Maps to |
|---|---|
| `Title`, `Body` | The notification's two lines. Both are required |
| `Route` | `spine.route`; the page the app opens when tapped |
| `Channel` | The Android channel, and the thread id iOS groups by |
| `CollapseId` | `apns-collapse-id`, `collapse_key`, and WNS's `X-WNS-Tag` (hashed to 16 characters) |
| `TimeToLive` | `apns-expiration` and FCM's `ttl` |
| `Priority` | APNs 10 or 5, FCM high or normal. `High` by default |
| `Interruption` | `interruption-level`: passive, active, time-sensitive. `Active` by default |
| `Badge` | The badge number in `aps`; unset leaves the badge alone |
| `Sound` | `aps.sound`; `default` for the system sound. Apple only: on Android the channel decides the sound, see [Sound](push-notifications.md#sound) |
| `Category` | `aps.category` and `spine.category`: the buttons to show, by the id the app declared with `AddCategory`, see [Buttons](push-notifications.md#buttons) |
| `Image` | `spine.image`; a picture to show, `https` only, see [Pictures](push-notifications.md#pictures) |
| `Data` | Extra values handed to the app's handler alongside the `spine.*` keys |
| `Apple` / `Android` / `Windows` | Hooks that adjust the built payload before it is sent; `Windows` gets the toast's XML, see [Windows](#windows) |

### Live Activities

```csharp
await push.UpdateLiveActivityAsync(
    PushTarget.User("121330"),
    kind: "din-start:59691",
    MyStartActivity.Layout(competition, start, now),   // the same C# the app builds with
    LiveActivityEvent.Update,
    new LiveActivityOptions { StaleAt = now.AddMinutes(10) });
```

The layout is serialized into the payload's `content-state`, and the topic gets Apple's
`.push-type.liveactivity` suffix. Priority defaults to 5: priority 10 counts against the hourly
budget, so ask for it only when the update cannot wait.

Android gets the same call as a high-priority data message carrying `spine.layout`, which the app's
service hands to `ILiveActivityService`.

**The 4 KB ceiling is real.** APNs refuses a larger payload, so `PushPayloads` measures what it
built and throws with the size rather than letting it become a 413. The layout travels as a JSON
object in `content-state.layout`, so the payload is the layout plus about 150 bytes for an update
(about 400 for a start with an alert and a channel). Letters such as å stay UTF-8, and the layout
leaves out defaults (`bold: false`, the body text style) and writes times in UTC with `Z`. For scale:
a glucose card with the value, its trend and age and the hour as a graph three times over (lock
screen, expanded island, CarPlay) is about 3.3 KB of layout and 3.45 KB of payload. With the graph and the
age sent once in `LiveActivityLayout.Shared` and used by each region with `W.Use`, the payload is about
2.9 KB ([Shared nodes](widgets.md#shared-nodes)). The app must be on Spine 0.1.34 or later to read that form.

Before 0.1.27 the layout was a string under `content-state.json`, which cost a backslash for every
quote, about a fifth more. The extension still reads that form, but an app on an older Spine cannot
read the object: update the app before the server.

### Broadcast channels

When many devices show the same thing — everyone following competition X — one push can reach them
all. The app starts its activity on a channel, and the server sends to the channel instead of to
each activity's token:

```csharp
// Once per competition, on the server:
var channel = await channels.CreateAsync(PushChannelStorage.MostRecent);   // IPushChannels

// In the app, which got the id from your backend:
await liveActivities.StartAsync("tavling:4711", layout, channel: channel);

// Every update after that, one call for everyone:
await push.BroadcastLiveActivityAsync(channel, "tavling:4711", layout);
```

- **iOS 18 follows the APNs channel**, and Apple fans the push out. It needs the **Broadcast
  capability** on the App ID (Certificates, Identifiers & Profiles → the App ID → Push
  Notifications); without it APNs refuses to create a channel.
- **Android follows an FCM topic** named after the channel (`LiveActivityChannels.Topic`).
  Spine.PushNotifications subscribes while an activity on the channel runs and unsubscribes when the last one
  ends, so the same call reaches both platforms.
- **The register is not consulted.** The result has one delivery per platform, with the channel in
  place of an installation id, and nothing is removed from the register on failure.
- **A broadcast updates or ends; it cannot start.** Start by push with
  `LiveActivityOptions.Channel` — iOS gets it as `input-push-channel` — or in the app.
- **A channel belongs to one APNs environment.** `IPushChannels` and `BroadcastLiveActivityAsync`
  take it from `ApplePushOptions.Environment`, or from the call when that is `PerInstallation`.
- **The storage policy is fixed when the channel is made**: `None` for frequent updates, which gets
  a higher budget; `MostRecent` keeps the latest message for a device that was offline, for at most
  eight hours.

**Channel or token?** A channel when everyone sees the same content: a competition's leaders, a
match score. A token when it is personal: *your* start time, *your* result. An activity on a channel
has no token of its own, so nothing personal can be sent to it.

### Widgets

`RefreshWidgetsAsync` takes one of two roads per installation:

- **An installation with a widget token** — an iOS 26 app built with `SpineWidgetsPush` — gets a
  `widgets` push addressed to that token (`apns-push-type: widgets`, topic
  `<bundle id>.push-type.widgets`, `{"aps":{"content-changed":true}}`). WidgetKit reloads the widgets
  itself; the app does not run. The push cannot name a kind: it reloads every widget the extension
  has, and `kind` is ignored.
- **Every other installation** gets a silent push on Apple and a data message on Android, and the app
  rebuilds its widgets when it wakes — best effort: iOS throttles silent pushes, drops them after a
  force quit, and never delivers them to the simulator.

A widget token APNs rejects does not remove the installation. It says nothing about the device token,
and the app registers a new widget token at its next launch.

### Windows

WNS is reached with an access token from the app's Entra ID registration — multitenant, as the
Windows App SDK requires; the steps are in [Push (client) → Windows](push-notifications.md#windows).
The server takes the tenant, the **Application (client) ID** and a client secret; the app takes the
service principal's Object ID. The transport keeps the token until five minutes before it runs out,
and fetches a new one when WNS answers 401.

- **Notifications are toasts WNS draws** (`wns/toast`), so they show while the app is not running —
  which for an unpackaged app is the only way. Title, body and image are in the XML; the Spine keys
  travel in the toast's `launch` argument, in the Windows App SDK's `key=value;` form, and reach the
  handler when the toast is opened. Buttons are not drawn from a category; add them with
  `PushNotification.Windows`, which gets the toast element — each button's `arguments` the toast's
  `launch` plus `;spine.action=<id>`, see [Buttons](push-notifications.md#buttons). Every button
  repeats the `launch`, so keep `Data` small on a toast with buttons. `spine.action` is reserved:
  `PushPayloads` throws when `Data` carries it.
- **`CollapseId` is the toast's `X-WNS-Tag`**, hashed to the 16 characters WNS allows, the same way
  the app tags the toasts it draws itself, so either replaces an earlier one with the same id.
- **Silent pushes are raw** (`wns/raw`): the data as JSON, delivered to a running app.
- **Live Activities, widget refreshes and broadcasts** skip Windows installations.
- **The channel URI is the handle, and only `https://*.notify.windows.com` is sent to.** The URI
  comes from the client's registration, and the bearer token goes where it points; any other address
  is reported `Invalid` without a request.
- **404 and 410 remove the installation** — channels expire after 30 days, and the app registers a
  new one at launch. 406 and 503 are `Throttled`. WNS refuses more than 5000 bytes, and
  `PushPayloads` throws with the size before sending.

### Results

`PushResult` lists one `PushDelivery` per installation: `Sent`, `Invalid`, `Throttled` or `Failed`
with the service's own reason. An installation reported `Invalid` — a dead token, an unregistered
device, a 410 — is removed from the register on the way out, so the same device is not retried.

## The register

```csharp
public interface IPushInstallationStore
{
    Task UpsertAsync(PushInstallation installation, CancellationToken cancellationToken = default);
    Task<PushInstallation?> GetAsync(string id, CancellationToken cancellationToken = default);
    Task DeleteAsync(string id, CancellationToken cancellationToken = default);
    IAsyncEnumerable<PushInstallation> QueryAsync(PushTagExpression expression, IReadOnlyCollection<PushPlatform>? platforms = null, CancellationToken cancellationToken = default);
    Task<int> PruneAsync(DateTimeOffset olderThan, CancellationToken cancellationToken = default);
    Task<int> InvalidateAsync(string handle, CancellationToken cancellationToken = default);
}
```

`QueryAsync` skips expired registrations but does not remove them; removal is `PruneAsync`'s job, so
a read never has a side effect. `AzureTablePushInstallationStore` is the one for Azure Table Storage,
behind `UseAzureTableStore`. `InMemoryPushInstallationStore` is the shape to copy — an
implementation over Cosmos DB or SQL is about a hundred lines.

## Registration endpoints

The app registers itself over HTTP. Both hosts serve the same contract:

```
PUT    {prefix}/installations/{id}
DELETE {prefix}/installations/{id}
```

**ASP.NET Core:**

```csharp
app.MapSpinePushNotifications("/push");
```

**Azure Functions, isolated worker:** reference `Plugin.Maui.Spine.Server.AzureFunctions` and the route is there ([Azure Functions](server-azure-functions.md)). Or, for a route of the backend's own:

```csharp
[Function("SpinePush")]
public Task<IResult> Push([HttpTrigger(AuthorizationLevel.Anonymous, "put", "delete",
    Route = "push/installations/{id}")] HttpRequest request, CancellationToken ct)
    => SpinePushNotificationsEndpoints.HandleAsync(request, ct);
```

A `PUT` whose body disagrees with the path, or that carries no handle, is a 400. `Authenticate`
saying no is a 401. `UpdatedAt` is stamped by the server, not read from the body: a device with a
wrong clock must not look freshly registered, since that is what `PruneAsync` goes by.

## Background

### Why the register is yours

Spine sends straight to Apple, Google and Microsoft rather than through a hosted service. What such a service
solves — storing tokens, fanning out, matching tags — is a table and a loop at this scale, and what
it does not solve is exactly what Spine is for: Live Activities, widgets, and Windows. Everything
sits behind `IPushTransport`, so a hub-backed transport can be added later without the app noticing.

## Limits

| | Where it went |
|---|---|
| Windows end to end on a real machine | Client and server are written (#232, #233); verifying them together is #501 |
| An Azure Notification Hubs transport | v3, if anyone wants one |
