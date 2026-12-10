# The server packages under Azure Functions

`Plugin.Maui.Spine.Server.AzureFunctions` has the endpoints of the server packages as functions.

## Platforms

`net10.0`, in an Azure Functions isolated worker with the ASP.NET Core integration. Run with Azure Functions Core Tools on a Mac; not run in Azure yet ([What was run](#what-was-run)).

## Setup

A backend that is a Functions isolated worker with the ASP.NET Core integration references it and deletes its own route functions:

```xml
<PackageReference Include="Plugin.Maui.Spine.Server.AzureFunctions" />
```

```csharp
var builder = FunctionsApplication.CreateBuilder(args);
builder.ConfigureFunctionsWebApplication();

builder.Services.AddSpinePushNotifications(options => options.UseAzureTableStore(connection));
builder.Services.AddSpineAuthentication(options => { … });

builder.Build().Run();
```

Nothing to map. The Functions SDK finds `[Function]` methods in the assemblies an app references, so the package's functions are in the app's function list at build time, beside the app's own.

## The routes

They are the routes the `MapSpine…()` methods map under ASP.NET Core with their default prefixes, under the host's route prefix (`api/` unless `host.json` says otherwise).

| Registered with | Routes | Functions |
|---|---|---|
| `AddSpinePushNotifications` ([Push server](push-notifications-server.md)) | `PUT`, `DELETE push/installations/{id}` | `SpinePushInstallation` |
| `AddSpineAuthentication` ([Authentication server](authentication-server.md)) | `GET auth/nonce`, `POST auth/token`, `POST auth/revoke`, `DELETE auth/account`, `POST auth/password/{action}`, `GET auth/{provider}/start`, `GET`/`POST auth/{provider}/callback`, `POST auth/{provider}/token`, `POST auth/link/ticket`, `POST`/`DELETE auth/link/{provider}`, `DELETE auth/link/{provider}/{subject}`, `POST auth/pending/{action}`, `POST auth/passkey/{*action}`, `GET auth/.well-known/jwks.json`, `GET .well-known/apple-app-site-association`, `GET .well-known/assetlinks.json` | `SpineAuth…` |
| `AddSpinePurchases` ([Purchases](purchases.md#the-server)) | `GET purchases/credits`, `POST purchases/credits/spend`, `POST purchases/credits/forget`, `POST purchases/revenuecat` | `SpinePurchases…` |
| `AddSpineAI` ([AI server](ai-server.md)) | `POST ai/features/{name}`, `GET ai/features/{name}/functions`, `POST ai/functions/{feature}/{name}`, `POST ai/speech/{name}`, `POST ai/transcribe/{name}`, `GET ai/usage`, `POST ai/realtime/{name}`, `POST ai/realtime/{name}/usage` | `SpineAI…` |

Every function is `AuthorizationLevel.Anonymous`: the handlers authenticate the caller themselves, as they do under ASP.NET Core.

## Limits

- **The routes are fixed.** `MapSpineAuthentication("/identity")` has no counterpart. A backend that needs other routes keeps writing its own functions over the public handlers (`SpineAuthEndpoints.RefreshAsync(request, ct)` and the others), as before.
- **Every route exists, registered or not.** A function is found at build time, before anyone knows what the backend registers. The routes of a package the backend has not registered answer 404, which is what a missing route answers.
- **The package references all four server packages**, so their assemblies and dependencies are deployed with the backend whether it uses them or not. Nothing of an unregistered package runs.
- **No realtime relay.** `ai/realtime/{name}/relay` is a WebSocket, which a function cannot hold. Realtime features that mint a session for the client to connect with work; the relay needs an ASP.NET Core host.
- **Not included:** `Plugin.Maui.Spine.Server.AI.Assets` (`GET ai/assets/…`) and the messaging packages, whose functions are the app's own triggers.
- **The association files are at the site's root only with an empty route prefix.** `.well-known/apple-app-site-association` and `.well-known/assetlinks.json` must be served from the root of the domain; with the default prefix they are under `api/` and useless there. Set `"extensions": { "http": { "routePrefix": "" } }` in `host.json`, or serve the two files another way.
- **A backend's own function on the same route** stops the host at start ("the route conflicts"). Delete the backend's function when the package comes in.
- **`auth/link/ticket` and `auth/link/{provider}` are one function.** The Functions host gives a path to a route with a parameter before a literal one of the same length, so a function of its own for `link/ticket` was never reached. A backend's own functions have the same trap.

### What was run

A Functions app on .NET 11 (`Azure.Functions.Sdk` 1.1.0, `Microsoft.Azure.Functions.Worker` 2.52.0, the ASP.NET Core HTTP extension 2.1.1) referencing the package's assemblies, started with Azure Functions Core Tools on a Mac: all 28 functions were listed, the push route registered and removed a device in an in-memory register, and one request to each family of the other routes reached its function and answered 404 with nothing registered. Not run: in Azure, with the authentication, purchases or AI packages registered, and as a NuGet package (the app referenced the built assemblies).
