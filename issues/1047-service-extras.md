# Issue #1047 — Service extras: the push switch, the offer as text, Azure Functions routes (D13)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1047
**Branch:** issue/1047-service-extras
**Status:** Completed

## Plan

Step D13 of `docs/plans/out-of-the-box.md`, three of the four parts as decided; the signed-in / signed-out root is not built.

1. **Push.** A stored on/off over the system's permission in `IPushNotificationService`: `IsOn`, `SetIsOnAsync`, `Changed`. The decision lives in a small class without platform types (`PushSwitch`) so it is unit-tested.
2. **Purchases.** The paywall's words for the period, the price per period and the free trial as public members of `StoreProductInfo` and `StorePeriod`.
3. **Azure Functions.** A spike first: does an isolated worker find `[Function]` methods in a referenced library? Then, if it does, one adapter package.

## Changes

- `Plugin.Maui.Spine.PushNotifications`: `Services/PushSwitch.cs`; `IPushNotificationService.IsOn`, `SetIsOnAsync(bool)`, `Changed` (with default implementations, so an app's own fake of the interface still compiles); `PushRegistrationResult.TurnedOff`; `RefreshAsync` registers nothing while the user has push off and retries a delete that did not go through; `UnregisterAsync` keeps the fingerprint when that delete failed; the permission is read again in the iOS and Android resume hooks.
- `Plugin.Maui.Spine.Purchases`: `StorePeriod.Text`, `StoreProductInfo.PriceText` and `FreeTrialText`; the paywall uses them.
- `Plugin.Maui.Spine.Server.AzureFunctions` (new package, in `Spine.slnx` and `Spine.Packages.slnf`): 28 functions over the public handlers of Server, Server.Authentication, Server.Purchases and Server.AI on the default routes, each answering 404 until its package is registered.
- Tests: `PushSwitchTests` (13), `StoreOfferTextTests` (7); the two source files and the strings are compiled into the test projects.
- Docs: `push-notifications.md` (the user's own switch), `purchases.md` (the offer as text), `server-azure-functions.md` (new), pointers in the three server pages, `packages.md`, the README, `upgrading.md`, the plan.

## Decisions

- **Off is the user's choice, on is both halves.** `IsOn` is false while the system denies notifications, whatever the user chose here, so a switch bound to it never shows on for a device that gets nothing.
- **The choice is written before the device is unregistered**, or a token change during the delete would register it again.
- **`Changed` has no arguments** and covers both the switch and `Status`: a page reads what it shows.
- **Text members on the records, not a formatter class.** The paywall already had the words; a promo row needs the same ones for the product it holds.
- **The spike.** A scratch isolated worker (.NET 11, `Azure.Functions.Sdk` 1.1.0) with a function in a referenced class library: the function's name and route were in the app's generated metadata, the local host listed it, and a request ran it with a service from the app's container. The adapter's assemblies referenced as binaries were found the same way.
- **One package for the four server packages**, as decided, with the cost written down: all four are referenced. Routes of an unregistered package answer 404 from a check of the package's registered options.
- **`auth/link/ticket` shares a function with `auth/link/{provider}`**: in the local host the path went to the route with the parameter, so the literal route's own function was never reached.
- **Left out:** the realtime relay (a WebSocket), Server.AI.Assets and the messaging packages.

## Verified

- Push tests 21 and Purchases tests 32 pass; both packages build for iOS, the push package for Android as well.
- The adapter in a local Functions host (Azure Functions Core Tools on a Mac): 28 functions listed; `PUT push/installations/{id}` reached the handler (400 for a body it refuses) and `DELETE` answered 204 with an in-memory register; one request per family of the other routes reached its function and answered 404 with nothing registered.

Not checked: the switch on a device (no page shows it; the logic is unit-tested and the platform hooks only compiled), the adapter in Azure, with sign-in, purchases or AI registered, and as a NuGet package.
