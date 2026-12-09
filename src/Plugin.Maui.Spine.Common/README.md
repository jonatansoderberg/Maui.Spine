# Plugin.Maui.Spine.Common

The contracts a Spine app and its server share. A plain `net10.0` library with no MAUI dependency, so it can be referenced from a backend, a domain project or a test project.

```bash
dotnet add package Plugin.Maui.Spine.Common
```

- **The widget tree** — `W`, `WidgetNode`, `WidgetTimeline`, `LiveActivityLayout`, and the `IWidgetProvider`, `IWidgetService` and `ILiveActivityService` interfaces that `Plugin.Maui.Spine.Widgets` implements. A provider can be written and unit-tested without MAUI.
- **Push** — `PushInstallation`, `PushKeys`, `PushTagExpression` and the Live Activity channel names that `Plugin.Maui.Spine.PushNotifications` registers with and `Plugin.Maui.Spine.Server` stores.
- **Serialization** — the JSON contract both sides read and write.
- **Strings** — `ISpineStrings`, the provider-based text store `Plugin.Maui.Spine` wires up, with XML and `.resx` providers. Here so widget and notification text can use it without MAUI.
- **Purchases** — the catalogue read from the app's enums (`PurchaseCatalog`, `[PurchaseId]`, `[StoreProduct]`, `[Grants]`), `PurchaseState`, and the credit ledger's contracts (`CreditLedger`, `SpendRequest`, `SpendAnswer`) that `Plugin.Maui.Spine.Purchases` and `Plugin.Maui.Spine.Server.Purchases` share.
- **Sign-in** — the requests and answers between `Plugin.Maui.Spine.Authentication` and `Plugin.Maui.Spine.Server.Authentication` (`SpineTokens`, `SpineUser`, `SpineAuthProblem`), and `ISignedInSession` and `ISpineSignedInUser` for packages that only need to know who is signed in.
- **AI** — the failures a feature answers with (`AIFeatureOffException`, `AIRateLimitedException`, `AIRequestTooLargeException`) and `IEmptyResultException`.
- **Background tasks** — `[BackgroundTask]`, `IBackgroundTask` and `IBackgroundTasks`, which `Plugin.Maui.Spine.BackgroundTasks` runs.
- **BlurHash** — `BlurHash.Encode` and `Decode` (namespace `Plugin.Maui.Spine.Images`), so a server can compute the hash on upload without an image library from Spine.
- **Layout files** — the source generator that turns `*.layout.xml` into `W.*` calls at build time, shipped as an analyzer in this package.
- **Build targets** — in an iOS or Mac Catalyst app, one entitlements file from the `SpineEntitlement` items the other packages contribute, and partial `Info.plist` files for background modes and URL schemes, so no two packages overwrite each other's keys.

You rarely reference this package directly; `Plugin.Maui.Spine` and most other Spine packages bring it in.

## Documentation

- [Widgets and Live Activities](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/widgets.md)
- [Push (server)](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/push-notifications-server.md)
- [Widget layout files](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/widget-layout-files.md)
- [All packages](https://github.com/jonatansoderberg/Maui.Spine#packages)
