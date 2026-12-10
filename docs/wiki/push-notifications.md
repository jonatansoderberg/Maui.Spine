# Push (client)

`Plugin.Maui.Spine.PushNotifications` is the app half of Spine.PushNotifications: permission, tokens, tags, and the handler
that sees every message. The backend half is [`Plugin.Maui.Spine.Server`](push-notifications-server.md); the two
share the contracts in `Plugin.Maui.Spine.Common`.

<p align="center">
  <img src="images/push-sample-home.png" width="220" alt="The push sample's former home page: status, installation id, token, tags">
  <img src="images/local-notification-banner.png" width="300" alt="A local notification banner on the home screen">
</p>
<p align="center"><sub>The former push sample, now the Showcase's Push notifications page, and a local notification it scheduled arriving 15 seconds later</sub></p>

## Platforms

It covers iOS, Android, Mac Catalyst and Windows. On Mac Catalyst remote push needs a provisioning profile, and without one the app gets local notifications only. Windows needs an Entra app registration and the installed Windows App Runtime, and an unpackaged app gets push only while it runs — see [What each platform needs](#what-each-platform-needs).

> **Windows is written but not yet run.** The Windows client was built and compiled from a Mac, without a Windows machine, an Entra registration or WNS credentials. What remains to verify is tracked in #501.

`IPushNotificationService.IsSupported` and `ILocalNotificationService.IsSupported` answer in code ([Permission, tags, registration](#permission-tags-registration), [Local notifications](#local-notifications)).

## Setup

```bash
dotnet add package Plugin.Maui.Spine.PushNotifications
```

```csharp
builder
    .UseSpine(…)
    .UseSpinePushNotifications(o =>
    {
        o.Backend = new Uri("https://api.example.com/push/");
        o.Permission = PushPermission.WhenAsked;
        o.AddChannel("competitions", "Competitions");
        o.UseHandler<MyPushHandler>();
    });
```

`UseSpine()` registers the package on its own; the explicit call is there for the options, and works before or
after `UseSpine()` — every call configures the same options instance. An app without Spine calls
`UseSpinePushNotifications` itself. When the app also references `Plugin.Maui.Spine.Widgets`, Live Activity push
tokens are turned on, whichever of the two registers first.

| Option | Default | |
|---|---|---|
| `Backend` | none | The backend's push prefix, the one given to `MapSpinePushNotifications` on the server. The app registers at `{Backend}/installations/{id}` |
| `AuthorizationHeader` | none | The `Authorization` header of the registration call, read on every call so a rotating token works. The server checks it in [`Authenticate`](push-notifications-server.md#setup). Unset, the signed-in session's header is sent when the app uses [Spine's sign-in](authentication.md) |
| `Permission` | `WhenAsked` | When the user is asked, see [Permission, tags, registration](#permission-tags-registration) |
| `Confirm` | 15 minutes | How long the app may go without confirming its registration when nothing changed |
| `Expiry` | 90 days | How long a registration is good for before the server may prune it |
| `AddChannel(id, name, importance, sound)` | | An Android channel. The first one is used when a message names none. `importance` is `Low` (silent, no banner), `Default` (a banner without a sound) or `High` (a banner with a sound) |
| `AddCategory(id, actions…)` | | A set of buttons a notification can name, see [Buttons, pictures and sound](#buttons-pictures-and-sound) |
| `UseHandler<T>()` | | The app's `IPushNotificationHandler`, see [The handler](#the-handler) |
| `Windows.RemoteId` | none | What WNS needs, see [Windows](#windows) |

### The delegate methods on Apple platforms

MAUI's lifecycle API has no hooks for the remote-notification delegate methods, so Spine adds them
to the `AppDelegate` class at runtime. It has to happen before `UIApplication.Main`, because UIKit
reads which callbacks the delegate implements when the delegate is assigned, which is inside
`UIApplication.Main`.

An app built on `Plugin.Maui.Spine` writes nothing for it. The module initializer Spine generates in the
app runs before `Main` and adds them, when the build has remote push (on the Mac: when a provisioning
profile is named, see [Apple](#apple)).

| Property | Default | |
|---|---|---|
| `SpinePushNotificationsAppDelegate` | `AppDelegate` | The Objective-C name of the app's delegate class, when it is registered under another (`[Register("…")]`) |
| `SpinePushNotificationsInstall` | `true` | `false` leaves the call to the app |

If no class has that name when the app starts, the app runs on without remote push and says so on the
console: `[Spine] Push: no Objective-C class named '…' when the app started`.

An app without `Plugin.Maui.Spine`, or one that set `SpinePushNotificationsInstall` to `false`, makes the
call itself. A second call does nothing, so an app that still has the line loses nothing:

```csharp
// Platforms/iOS/Program.cs
static void Main(string[] args)
{
    SpinePushNotifications.Install();                                  // ← before UIApplication.Main
    UIApplication.Main(args, null, typeof(AppDelegate));
}
```

If the app already implements one of those methods, Spine leaves it alone, logs a warning naming the
selector, and lists it in `SpinePushNotifications.NotInstalled`. Call the matching forwarder from your own
implementation:

```csharp
[Export("application:didReceiveRemoteNotification:fetchCompletionHandler:")]
public void DidReceive(UIApplication app, NSDictionary userInfo, Action<UIBackgroundFetchResult> completionHandler)
{
    SpinePushNotifications.Forward.DidReceive(userInfo, completionHandler);
}
```

### What each platform needs

#### Apple

1. **App ID.** Certificates, Identifiers & Profiles → the app's identifier → tick **Push
   Notifications** → Save. Regenerate the provisioning profile afterwards; without it the signature
   has no `aps-environment` and registration fails with "no valid aps-environment".
2. **APNs key.** Keys → **+** → tick **Apple Push Notifications service** → download the `.p8`. It
   can only be downloaded once. Note the Key ID and the Team ID; one key covers every app in the
   team, both environments and all push types.
3. **Entitlements.** Spine's build contributes `aps-environment`. An app that owns its own
   entitlements file keeps it, and the build then tells you which key to add. It also adds the
   `remote-notification` background mode, which lets a silent push wake the app, to `Info.plist`
   beside the modes the app declares itself and the `fetch` that Spine.Widgets adds.
4. **The environment follows the signing.** A token from a build signed with a development profile
   only works against the APNs sandbox, and one from an Ad Hoc, TestFlight or App Store build only
   against production. Which it is depends on the provisioning profile, not on Debug or Release, so
   Spine reads it there:
   - **The build** looks up the profile the SDK picked and writes its `aps-environment` into the
     entitlements, for the app and for the [widget extension](widgets.md) when it takes push. A Release
     build signed with a development profile therefore builds, where it used to stop with MT7137. The
     build log says which it chose (`Spine: the APNs environment is …`, at normal verbosity). With no
     profile to read (the simulator, or a build from Windows that signs on a paired Mac) the value is
     `development` for Debug and `production` otherwise.
   - **The app** reads the profile embedded in its bundle and reports that environment with its
     registration, so the server picks the right host. An iOS app without an embedded profile came from
     TestFlight or the App Store and reports production; the simulator reports the sandbox.

   `SpinePushNotificationsEnvironment` (`development` or `production`) in the project file overrides both,
   for a signing setup Spine cannot see. Most apps leave it unset.
5. **Mac Catalyst:** set `EnableCodeSigning=true` even in Debug, or no permission prompt appears. Remote push also needs a provisioning profile that grants it, named with `CodesignProvision`: the push entitlement is restricted on the Mac, and an app signed with it but without such a profile does not launch. So Spine writes `aps-environment` for Catalyst only when a profile is named. Without one the app gets local notifications, and skips the APNs registration it could not complete.

#### Android

Two things Spine's own floor does not cover:

- **minSdk 23.** Firebase Messaging's dependencies declare it, while Spine allows 21. The build tells
  you exactly what to add if you forget.
- **AndroidX versions.** Firebase and MAUI disagree about `LiveData.Core` and `Fragment`, so the
  package references the versions that satisfy both. Expect `NU1608` warnings about a violated upper
  bound; that is the normal state of a MAUI app with Firebase in it.

1. **Firebase project**, then an Android app in it whose package name is the app's `ApplicationId`.
2. **`google-services.json`** into `Platforms/Android/`, and in the csproj:
   ```xml
   <GoogleServicesJson Include="Platforms\Android\google-services.json"
                       Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'android'" />
   ```
   The build fails with a clear message when it is missing, rather than at runtime with one that
   says nothing about the file.
3. **Service account** for the server: Project settings → Service accounts → Generate new private
   key. That is the FCM HTTP v1 identity; the legacy server key is gone.
4. **Notification icon.** Add a monochrome drawable named `spine_push_icon`; without one Android
   falls back to the launcher icon, which it may draw as a white square.
5. **Channels** are created at startup from `AddChannel`. A message names one in `spine.channel`.

#### Windows

Push on Windows goes through the Windows App SDK's `PushNotificationManager`: the app asks WNS for a
channel, and the channel URI is the handle the backend sends to. The server's half is in
[Push (server) → Windows](push-notifications-server.md#windows).

**Entra ID.** WNS authenticates the sender through an Entra app registration, and the Windows App SDK
ties the channel to it.

1. [portal.azure.com](https://portal.azure.com) → Microsoft Entra ID → App registrations → New
   registration. **Accounts in any organizational directory (multitenant)** — the Windows App SDK
   requires it. Note the **Application (client) ID** and the **Directory (tenant) ID**.
2. Certificates & secrets → New client secret; copy the value at once. Tenant, client id and secret
   go to the server — `Push:Wns:*` in the sample server.
3. On the registration's Essentials, follow **Managed application in local directory** and note
   that page's **Object ID**. That is the service principal's id and the app's remote id. It is not
   the Object ID on the registration's own Essentials page, and not the client id.

```csharp
builder.UseSpinePushNotifications(o =>
{
    o.Backend = new Uri("https://api.example.com/push/");
    o.Windows.RemoteId = Guid.Parse("…");   // the service principal's Object ID
});
```

Without `RemoteId` push is `Unsupported` on Windows, and with a backend configured the log says so.
A wrong `RemoteId` is not caught in the app: WNS hands out a channel for any id, and the app registers
it. The server's sends to it then fail with `403`, which Spine's reason spells out ("the channel is not
this Entra app's…"); compare `RemoteId` with the service principal's Object ID of the registration whose
client id the server uses.

**Not self-contained.** `PushNotificationManager` runs on the Windows App Runtime's shared packages,
which a self-contained app does not use, so `PushNotificationManager.IsSupported()` is false there —
and .NET MAUI makes every unpackaged app self-contained unless told otherwise. The build warns about
it; the fix is one property, after which the machine needs the
[Windows App Runtime](https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads) installed:

```xml
<WindowsAppSDKSelfContained Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'windows'">false</WindowsAppSDKSelfContained>
```

**The runtime from its installer.** Push and tapped notifications in an unpackaged app run in the
runtime's Singleton package, which only the runtime's own installer adds (`WindowsAppRuntimeInstall`,
or `winget install Microsoft.WindowsAppRuntime.1.8`). The framework package a Store app brings along is
enough for the app to start, and `Register()` then fails with `0x80040154` (class not registered); the
log says so and names the installer. When winget says the runtime is already installed (it sees the
framework package), add `--force`.

**The name and icon in notifications.** Windows names an unpackaged app's notifications after its
`.exe` file (`MyApp.exe`, not the app's title). Spine registers them with `AppInfo.Current.Name` (the
`AssemblyTitle`) and the `.ico` MAUI puts next to the `.exe`, so set `AssemblyTitle` (and `Product`, for
Task Manager) on the Windows target:

```xml
<PropertyGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'windows'">
    <AssemblyTitle>$(ApplicationTitle)</AssemblyTitle>
    <Product>$(ApplicationTitle)</Product>
</PropertyGroup>
```

**Not elevated.** An app run as administrator gets no push; `Status` is `Unsupported` and the log says
why.

**What the app does.** At launch Spine subscribes to raw pushes, registers with the Windows App SDK,
reads the activation (a cold start from a toast or from a raw push), and asks WNS for a channel —
every launch, as Microsoft recommends, since the URI can change. On a foreground it asks again when
the channel runs out within a day; channels last 30 days. A changed URI is registered with the
backend like a rotated token. WNS retries a channel request for up to 15 minutes; every retry and a
failure are logged with the HRESULT. Without a network it does not retry but fails at once, and Spine
asks again as soon as the network is back. A channel the machine already has comes back offline too. Only one request runs at a time, and launch, foregrounds and
`RequestPermissionAsync` all wait on that one rather than queueing behind it.

Windows never asks the user, so `RequestPermissionAsync` answers with the Settings switch
(`Authorized` or `Denied`). It starts a channel request if there is none and waits up to ten seconds
for it, so the usual case registers in the same call; a request that takes longer carries on and
registers when the channel arrives. A step of the start-up that fails — registering with the Windows
App SDK, reading the activation — is logged with its HRESULT and does not stop the rest, so push
still gets its channel.

##### Unpackaged or packaged

| | Unpackaged (`WindowsPackageType=None`) | Packaged (MSIX, or packaged with external location) |
|---|---|---|
| Channel | Yes, without any mapping | Yes, once Microsoft has mapped the package (below) |
| Toasts from the server | Drawn by WNS | Drawn by WNS |
| Silent (raw) pushes | Only while the app runs | Also start the app, through the activator in the manifest |
| Tapped toast | Reaches the handler, also on a cold start | The same, through the activator in the manifest |
| Local notifications | No — `IsSupported` is false | Scheduled toasts |

**The background path.** Background delivery needs a package, a mapping and two manifest entries:

1. Package the app (`WindowsPackageType=MSIX`, the MAUI default).
2. Mail `Win_App_SDK_Push@microsoft.com`, subject *Windows App SDK Push Notifications Mapping
   Request*, with the app's **package family name**, the Entra **Application (client) ID** and the
   service principal's **Object ID**. Microsoft maps them weekly; until then a packaged app gets no
   channel, and the log has the HRESULT.
3. Declare the push activator — whose class id is the **Application (client) ID** — and a toast
   activator with a GUID of your own, in `Platforms/Windows/Package.appxmanifest`:

```xml
<Package …
  xmlns:com="http://schemas.microsoft.com/appx/manifest/com/windows10"
  xmlns:desktop="http://schemas.microsoft.com/appx/manifest/desktop/windows10"
  IgnorableNamespaces="uap rescap com desktop">
  …
  <Application …>
    <Extensions>
      <com:Extension Category="windows.comServer">
        <com:ComServer>
          <com:ExeServer Executable="$targetnametoken$.exe" DisplayName="Push" Arguments="----WindowsAppRuntimePushServer:">
            <com:Class Id="APPLICATION-CLIENT-ID" DisplayName="Windows App SDK Push" />
          </com:ExeServer>
        </com:ComServer>
      </com:Extension>
      <desktop:Extension Category="windows.toastNotificationActivation">
        <desktop:ToastNotificationActivation ToastActivatorCLSID="YOUR-OWN-GUID" />
      </desktop:Extension>
      <com:Extension Category="windows.comServer">
        <com:ComServer>
          <com:ExeServer Executable="$targetnametoken$.exe" DisplayName="Toasts" Arguments="----AppNotificationActivated:">
            <com:Class Id="YOUR-OWN-GUID" />
          </com:ExeServer>
        </com:ComServer>
      </com:Extension>
    </Extensions>
  </Application>
```

Without the toast activator `AppNotificationManager.Register()` fails in a packaged app; Spine logs
the HRESULT and tapped toasts do not reach the handler. A raw push that starts a packaged app starts
the whole MAUI app — a MAUI app has no windowless start — and reaches `OnReceivedAsync` with
`IsColdStart` set.

**Spine's single instance.** A toast tapped while the app runs reaches the running process. One that
starts a second process is redirected to the first by `SpineOptions.Windows.AllowMultipleInstances =
false` (the default), and Spine delivers it there.

## The handler

```csharp
public sealed class MyPushHandler(INavigationService navigation) : IPushNotificationHandler
{
    public Task<PushPresentation> OnReceivedAsync(PushMessage message, PushContext context) =>
        Task.FromResult(context.IsForeground
            ? PushPresentation.None          // show it in the app instead
            : PushPresentation.Banner | PushPresentation.Sound | PushPresentation.List);

    public async Task OnOpenedAsync(PushMessage message, string? action)
    {
        // ShowAsync: a second tap on the same kind of notification does not stack a second page
        if (message.Route is "settings") await navigation.ShowAsync<SettingsPage>();
    }
}
```

The handler is resolved through DI for every message, so constructor injection works as in a view
model. Without a handler the system shows what it would have shown anyway:
`Banner | Sound | List`.

`OnOpenedAsync` runs on the main thread, and on a cold start after the Spine host exists, so
navigating from it is safe.

**The route.** When the user opens the notification itself (not one of its buttons), Spine follows
`Route` through the app's link routes after `OnOpenedAsync`, the table the links that open the app use
([Links](links.md)):

```csharp
builder.UseSpine(options => options.Links.OpenWith<CompetitionPage, int>("/competition/{id:int}"));
```

A notification with `spine.route` `competition/59691` then opens that page, and the handler has no
navigation of its own. A route may be a path or a whole link. An app that maps no routes reads `Route`
in `OnOpenedAsync` as before; an app that maps routes does not also navigate on it there, or the page
opens twice.

On Windows, WNS draws the server's alerts itself, so `OnReceivedAsync` does not see them and its
answer cannot hide one; it sees silent (raw) messages, while the app runs. Opening a toast reaches
`OnOpenedAsync` as on the other platforms.

| `PushKind` | What Spine does before the handler sees it |
|---|---|
| `Alert` | Nothing. On Android the notification is drawn after the handler answers |
| `Silent` | Runs the background task named in `spine.task`, if any, when [BackgroundTasks](background-tasks.md#on-request-and-from-a-push) is installed |
| `Widget` | The `spine.task` task as for `Silent`, then `IWidgetService.RefreshAsync(kind)`, when Widgets is installed |
| `LiveActivity` | Starts, updates or ends the activity through `ILiveActivityService` |

## Permission, tags, registration

```csharp
var push = services.GetRequiredService<IPushNotificationService>();

await push.RequestPermissionAsync();
await push.SetTagsAsync(["kind:results-published", "competition:59691"]);
```

`PushPermission` decides when the user is asked: `WhenAsked` (the default), `Provisional` — iOS's
quiet authorization, notifications arrive in the Notification Center and the user is asked to keep
them after seeing one — or `AtLaunch`.

`push.IsSupported` says whether the platform has push at all: `true` on iOS, Mac Catalyst and
Android. On Windows it is `true` only when `Windows.RemoteId` is set and the Windows App SDK supports
push for the process — see [Windows](#windows); otherwise `Status` is `Unsupported` and the log names
the reason. It is fixed while the app runs; whether the user allows notifications is `Status`, which
can change. Windows never asks: `Status` is `Authorized` unless the user turned the app's
notifications off in Settings, which is `Denied`. Hide a notification setting where
`IsSupported` is false, and check `ILocalNotificationService.IsSupported` the same way for local ones.

Spine adds `platform:`, `os:` and `app:` tags of its own, so a sender can address a platform or a
version without the app doing anything.

Registration goes out at launch and on every foreground, but only when something actually changed —
token, tags, versions, Live Activity tokens — plus once every `Confirm` (15 minutes by default) so
the server can see the device is alive. The installation id lives in secure storage and survives
token changes and reinstalls of the same app.

`RefreshAsync`, `SetTagsAsync`, `AddTagsAsync` and `RemoveTagsAsync` answer with a `PushRegistrationResult`, so an app can tell
the cases apart instead of guessing at a `false`:

| | |
|---|---|
| `Sent` | The backend has it. |
| `Unchanged` | Nothing had changed and the confirm window had not run out. |
| `NoBackend` | No `Backend` is configured. |
| `NoToken` | The platform has not issued a token — read `IPushNotificationService.Token` to see. |
| `Failed` | The backend refused it, or could not be reached. |

Tags are kept locally whatever the answer, so a `NoToken` leaves the app subscribed to things the
server does not know about. Show the answer rather than swallowing it.

`RefreshAsync(force: true)` sends even when nothing changed. That is for the one case the
fingerprint cannot see: a register that lost the row — a recreated container, a restored backup, a
restarted dev server. Nothing on the wire tells a device it is no longer registered, so an app that
offers the user a "register again" needs this; without it the button does nothing until the confirm
window runs out.

`UnregisterAsync` removes the registration from the backend, for a sign-out: the app stops receiving
push. `OpenSettingsAsync` opens the system settings page where the user can turn notifications back
on, for a `Status` of `Denied`.

---

### The user's own switch

A settings page with a notifications switch binds it to `IsOn`:

```csharp
public bool PushOn
{
    get => push.IsOn;
    set => _ = SetPushAsync(value);
}

private async Task SetPushAsync(bool on)
{
    if (!await push.SetIsOnAsync(on) && on)
        await push.OpenSettingsAsync();   // the system says no; only its settings can change that
}

// in the constructor
push.Changed += () => OnPropertyChanged(nameof(PushOn));
```

| | |
|---|---|
| `IsOn` | The system allows notifications and the user has not turned push off here |
| `SetIsOnAsync(true)` | Asks for the permission when it has not been asked for, and registers the device. Returns `IsOn`: `false` means the system denies it |
| `SetIsOnAsync(false)` | Unregisters the device and remembers the choice. A new token, a sign-in and the next launch leave it unregistered (`RefreshAsync` answers `TurnedOff`); a delete that did not reach the backend is tried again at the next launch or return to the foreground |
| `Changed` | On the UI thread, when `IsOn` or `Status` changes: after the two calls above and `RequestPermissionAsync`, and when the app comes back from the system's settings with another permission |

The choice is the device's, kept in `Preferences`. Turning push off unregisters from the backend; it does not silence a notification that is already on its way, and local notifications are not part of it.

## Local notifications

The other half of notifying: the ones the device shows on its own, with no server involved.

<p align="center">
  <img src="images/local-notification-expanded.png" width="320" alt="The notification expanded: a picture attachment and the category's three buttons">
</p>
<p align="center"><sub>A local notification with a picture and a category: two buttons and a reply field, all from C#</sub></p>

```csharp
var local = services.GetRequiredService<ILocalNotificationService>();

await local.SyncAsync(
[
    new LocalNotification
    {
        Id = $"start:{competition.Id}",
        At = start.AddMinutes(-90),
        Title = "Time to leave",
        Body = $"Start {start:HH:mm} i {competition.Name}.",
        Route = $"competition/{competition.Id}",
        Channel = "reminders",
    },
]);
```

`SyncAsync` takes the **whole plan** and makes the device equal it: anything not in the list is
cancelled. Re-planning is therefore idempotent — build the plan again whenever the data behind it
changes, and something that moved or stopped being true stops notifying instead of firing from a
stale schedule. `PendingAsync` reads back what is still to come, `CancelAllAsync` clears it, and
`IsSupported` is false where the platform has nothing to offer, so an app can say so rather than
pretend.

Give each notification an id derived from what it is about rather than a generated one. It is what
makes the plan replace rather than stack, and on Android it is also the notification's identity on
screen.

**Everything else is shared with push.** There is one notification permission per app on both
platforms, so `IPushNotificationService.RequestPermissionAsync` is the only place the user is asked. The channels
are the ones `AddChannel` created. And an opened local notification reaches the same
`IPushNotificationHandler.OnOpenedAsync`, carrying the same `spine.route`, which goes through the same
[link routes](links.md), so navigation does not need to know which half sent it. In an app without routes:

```csharp
public Task OnOpenedAsync(PushMessage message, string? action)
{
    if (message.IsLocal) log.Note("scheduled by us");
    return Navigate(message.Route);
}
```

`PushMessage.IsLocal` is there for logging and for the rare case an app wants to treat them
differently. A handler that does not care never has to look.

### Choosing which half sends what

An app that both schedules locally and receives push has to decide what each covers, or the user
gets the same thing twice. The framework cannot make that call — only the app knows which of its own
notifications the backend also sends — but `IPushNotificationService.IsRegistered` is the signal to make it with:

```csharp
List<LocalNotification> plan = Planner.Plan(state);

// Registered means the backend reaches this device, so leave out what it delivers. Not registered
// makes local the fallback for everything.
if (push.IsRegistered) plan = [.. plan.Where(n => !PushedChannels.Contains(n.Channel))];

await local.SyncAsync(plan);
```

The rule of thumb: anything only the device can work out — a time relative to the user's own plans,
something computed from data already on the phone — belongs locally. Anything only the server
notices belongs in push.

### When the backend does not have the device

A registration that does not go through is the quietest failure in the whole pipeline. Nothing
arrives — no notification, no Live Activity started by push, no widget reload — while the sender is
told its push went out: APNs and FCM answer for a token, not for a device. The token the backend
holds is simply the one from before.

It happens more easily than it sounds. A clean install resets the iOS local-network permission, so a
development build cannot reach a backend on the same network until the user says yes; a phone on
mobile data cannot reach one on the desk at all.

`LastRegistration` says what happened the last time the app tried, where `IsRegistered` only reads
what the last accepted registration left behind:

```csharp
var status = push.LastRegistration;
Problem = status.HasFailed
    ? $"Servern känner inte till den här telefonen. Senast lyckade: {status.SucceededAt:g}."
    : null;

push.RegistrationChanged += _ => Show();   // raised on the UI thread
```

Spine also logs a warning naming the backend when a registration is refused. An app that shows the
user anything about notifications is worth the three lines: the alternative is a phone that looks
set up and stays silent.

### An app that only notifies locally

Local notifications need no backend, no Firebase and no push entitlement. Leave `Backend` unset and
Spine skips the whole remote half: no APNs registration, no token, nothing in the log about a
`google-services.json` that is not there.

```xml
<SpinePushNotificationsRemote>false</SpinePushNotificationsRemote>
```

That property drops what only remote push needs from the build: the `google-services.json`
requirement on Android and `aps-environment` on Apple. The Firebase dependency itself still comes
with the package, so Android's `SupportedOSPlatformVersion` floor of 23 stays. `SpinePushNotificationsEnabled=false`
still means neither half.

### What the platforms do

| | |
|---|---|
| iOS | Fires whether or not the app is running. The foreground presentation goes through `OnReceivedAsync`, exactly as a push does. Apple keeps 64 pending notifications per app; a larger plan is cut to the nearest 64, and Spine logs when it is. |
| Android | An inexact alarm per notification: it may arrive a few minutes late in doze, which is the price of not needing `SCHEDULE_EXACT_ALARM`. The plan is written down, so an alarm from an earlier run can still be cancelled, and it is booked again after a reboot. `OnReceivedAsync` is asked only in the foreground, so the two platforms behave alike. |
| Mac Catalyst | Like iOS: the same code. Local notifications work with or without a provisioning profile. |
| Windows | Scheduled toasts, for a **packaged** (MSIX) app: scheduling needs package identity, and the Windows App SDK can show a toast but not schedule one. An unpackaged app (`WindowsPackageType=None`) has `IsSupported` false, and the first call logs why. `Sound` is ignored; toasts get the system sound. |

An instant that has already passed is dropped rather than fired late, on every platform.

## Buttons, pictures and sound

What a notification can carry beyond its two lines. All three split between the platforms in ways
worth knowing before promising them, so each part says where.

### Buttons

Declare the button sets once, like channels, and let a notification name one:

```csharp
builder.UseSpinePushNotifications(push =>
{
    push.AddCategory("entry",
        new PushAction("enter", "Enter me") { OpensApp = false },
        new PushAction("show", "Show the event"));

    push.AddCategory("chat", new PushAction("reply", "Svara") { Reply = "Skriv ett svar" });
});
```

```csharp
await local.SyncAsync([new LocalNotification { …, Category = "entry" }]);          // on the device
await sender.SendAsync(target, new PushNotification { …, Category = "entry" });   // from the server
```

Where a tap lands depends on the button, not on how the notification arrived:

| Button | Reaches | |
|---|---|---|
| `OpensApp` (the default) | `OnOpenedAsync(message, action)` | On the main thread with the app in front, so navigating is safe. |
| `OpensApp = false` | `OnActionAsync(message, action, null)` | In the app's process without bringing it forward — the app may not have been running. For work, not navigation. |
| `Reply = "…"` | `OnActionAsync(message, action, text)` | What the user typed. A reply never opens the app. |

`OnActionAsync` has a default that does nothing, so a handler without such buttons implements
nothing. The platform keeps the process alive until it returns — about thirty seconds on iOS, ten on
Android — and the notification is gone afterwards.

Why the declaration: iOS wants every button set registered **at launch** and shows no buttons for a
category it has not been told about, without a word. Android builds buttons per notification. Declaring
them in the options serves both; Spine registers them with iOS beside the notification delegate and
reads them on Android when it draws the notification — and logs when a notification names a category
that was never declared.

The rest differs in small ways: iOS shows up to four buttons when the notification is expanded,
Android three, Windows five. `Destructive` draws red on Apple and like any other button on Android and
Windows.

On Windows a local toast gets its category's buttons from the app, but a pushed toast is drawn by WNS
from the server's XML, which knows nothing of the categories. Add the buttons on the server with
`PushNotification.Windows`, each carrying the toast's `launch` plus `;spine.action=<id>` — a tapped
button hands the app its own arguments and nothing of the toast's. Each button is therefore one more
copy of the toast's data, and every copy counts toward WNS's 5000 bytes: a typical toast's `launch`
is about 250 bytes, and five buttons take it from about 500 bytes to about 2100. `spine.action` is
reserved: the server refuses a notification whose `Data` has it, and the app leaves it out of its own
toasts, since a tap on the toast would otherwise read as a tap on that button.

```csharp
new PushNotification
{
    …,
    Category = "entry",   // so the app finds the declared button and routes it
    Windows = toast => toast.Add(new XElement("actions",
        new XElement("action",
            new XAttribute("content", "Enter me"),
            new XAttribute("arguments", toast.Attribute("launch")!.Value + ";spine.action=enter"),
            new XAttribute("activationType", "background")))),
}
```

A reply on a pushed toast is an `input` before the actions, with the id `spine.reply.<button id>`, and
the button's `hint-inputId` naming it; the app reads the text from that id. The sample server's
`SampleButtons` writes all three kinds (`samples/MauiSpineSampleApp.Server/Program.cs`).

### Pictures

```csharp
new LocalNotification { …, Image = Path.Combine(FileSystem.CacheDirectory, "map.png") }  // a file
new LocalNotification { …, Image = await PackageFiles.CachedPathAsync("map.png") } // a bundled MauiAsset, copied out once
new PushNotification { …, Image = new Uri("https://example.com/map.png") }             // https only
```

| | Local | Push |
|---|---|---|
| iOS | Shown. Spine hands iOS a **copy**: iOS moves an attachment's file into its own store, so the app's file would otherwise disappear. | Needs the Notification Service Extension — see below. |
| Android | Shown, as `BigPictureStyle` with a thumbnail when collapsed. | Shown. Spine draws the notification itself and fetches the picture first, within FCM's time for the message. |
| Windows | Shown as the toast's hero image, from a `file:///` URI. A relative path is taken from the app's directory (`AppContext.BaseDirectory`), not the working directory. | Shown: the server puts it in the toast XML and Windows fetches it. |

The rule everywhere is that **the notification always arrives**. A picture that cannot be fetched or
decoded, or that takes too long, leaves the text as it was, and the reason goes to the log — logcat
under `Spine.PushNotifications` on Android, `SpinePushNotificationService` in the device log on iOS. The server refuses
an `http` image outright, since App Transport Security would drop it silently on the device.

#### The Notification Service Extension

A pushed picture on iOS has to be fetched by an extension that iOS runs before showing the
notification. Spine builds it — swiftc, no Xcode project, the same way as the widget extension — when
the app asks for it:

```xml
<SpinePushNotificationsImages>true</SpinePushNotificationsImages>
```

It is off by default because it is a bundle of its own: device builds need an App ID
`<ApplicationId>.SpinePushNotificationService` and a development profile for it, exactly like the widget
extension, and the build stops with the details when there is none. Name a specific profile with
`SpinePushNotificationsImagesCodesignProvision`. Simulator builds need nothing. The server sets
`mutable-content: 1` only when a notification has a picture, so the extension never runs otherwise.

### Sound

Here the halves are furthest apart, and Spine does not pretend otherwise.

- **Apple — per notification.** `LocalNotification.Sound` names a file in the app bundle (`.caf`,
  `.wav` or `.aiff`, under thirty seconds); unset is the system sound. From the server,
  `PushNotification.Sound` becomes `aps.sound`.
- **Android — per channel, for good.** `AddChannel("chime", "Med ljud", sound: "ding")` plays
  `Platforms/Android/Resources/raw/ding.*` for everything posted to it. Android keeps the sound a
  channel was *created* with: changing it later does nothing on a device that already has the
  channel, so a new sound means a new channel id. `PushNotification.Sound` does not apply here; pick
  the channel instead. A sound that is not in `raw` is logged at startup, since Android would quietly
  fall back to the default and keep that.
- **Windows — the system sound.** Neither `LocalNotification.Sound` nor `PushNotification.Sound`
  applies; a server that wants another adds an `audio` element with `PushNotification.Windows`.

## Testing without a backend

`xcrun simctl push` delivers a payload to the simulator with no real token involved, which is the
way to check the handler, the message shape and the presentation:

```bash
cat > alert.json <<'JSON'
{
  "aps": { "alert": { "title": "Results published", "body": "Riverside" }, "sound": "default" },
  "spine.kind": "alert",
  "spine.route": "competition/59691"
}
JSON

xcrun simctl push booted com.example.myapp alert.json
```

What the simulator will not do is deliver silent (`content-available`) pushes — a normally declared
`didReceiveRemoteNotification:` implementation is not called either, so that is the simulator and
not your code. That needs a physical device with a profile and the push entitlement.

Nor does `simctl push` run a Notification Service Extension. It hands the notification straight to
SpringBoard, so the step where iOS would start the extension never happens: a payload with
`mutable-content: 1` and `spine.image` arrives, but without its picture. That is the tool, not the
extension. A push that really goes through APNs does run it, in the simulator too: on Apple silicon
the simulator has a real sandbox token, so a backend with an APNs key can reach it, and the device log
shows `SpinePushNotificationService` handing back the notification with its attachment.

To see buttons and pictures at all, expand a **banner on an unlocked screen** — pull it down. On the
lock screen, and in Notification Center pulled down over it, a tap only hints at a swipe and the
notification stays collapsed, without its picture or its buttons.

It does issue a device token on Apple silicon, and registration against a local backend works from
it, so everything up to the actual APNs delivery can be exercised without a phone.

On Android, Firebase Console → Messaging → "Send test message" against a token reaches the service,
and the data keys go under "Additional options". An emulator with a Google Play image works.

On Windows, `IPushNotificationService.Token` is the channel URI. With an access token for the Entra
registration (client credentials, scope `https://wns.windows.com/.default`), a toast or a raw push can
be sent to it by hand:

```bash
curl -X POST "$CHANNEL_URI" -H "Authorization: Bearer $TOKEN" \
  -H "X-WNS-Type: wns/raw" -H "Content-Type: application/octet-stream" \
  --data '{"spine.kind":"silent","spine.task":"refresh"}'
```

## Limits

| | Where it went |
|---|---|
| Windows on a real machine | Written and compiled in #233; verifying it on Windows is #501 |
| Local notifications in an unpackaged Windows app | Needs package identity today |
| Devices without Google Play (HMS) | v3 |

## Sample

The Showcase (`samples/MauiSpineSampleApp`) is the shortest path to seeing this work. Its **Push notifications** page
shows status and tokens, tags, a send from the app itself, buttons and replies, a log of everything the handler
received and a widget a push rebuilds; **Local notifications** plans notifications with no server; **Live
Activities** has an activity the server updates and one on a broadcast channel; **Background tasks** has a task a
push starts. `samples/MauiSpineSampleApp.Server` is a Minimal API on `Plugin.Maui.Spine.Server` with an in-memory
register, the same server the Showcase signs in to.

```bash
cd samples/MauiSpineSampleApp.Server && dotnet run     # then run the Showcase
adb reverse tcp:5100 tcp:5100                              # Android only, once per device
```

The app reaches the server on `localhost:5100` from both platforms: the iOS simulator shares the
Mac's network, and Android gets there through `adb reverse` — emulator or a phone on a cable alike.
Do not reach for `10.0.2.2`. It is the qemu gateway on the emulator's `eth0`, but app traffic goes
over `wlan0`, where the same address is the emulated router and never reaches the host; the send
fails with a bare `Connection failure` that says nothing about why.

The server starts without any credentials: it can register devices and answer `/installations`
straight away, and says so when a send reaches nobody because no platform is configured. Add an APNs
key or a Firebase service account with `dotnet user-secrets` when you want messages to actually go
out. `send.http` has the same calls for anyone who prefers the editor.
