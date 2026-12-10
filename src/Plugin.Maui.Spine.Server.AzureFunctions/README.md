# Plugin.Maui.Spine.Server.AzureFunctions

The endpoints of Spine's server packages as Azure Functions, for an isolated worker with the ASP.NET Core integration (`ConfigureFunctionsWebApplication`). Reference the package and the routes exist; the backend writes no functions for them.

```csharp
var builder = FunctionsApplication.CreateBuilder(args);
builder.ConfigureFunctionsWebApplication();
builder.Services.AddSpinePushNotifications(options => options.UseAzureTableStore(connection));
builder.Build().Run();
```

| Package registered with | Routes (under the host's route prefix, `api/` by default) |
|---|---|
| `AddSpinePushNotifications` | `PUT`, `DELETE push/installations/{id}` |
| `AddSpineAuthentication` | `auth/…`, as `MapSpineAuthentication()` maps them, and the two `.well-known/` association files |
| `AddSpinePurchases` | `purchases/credits`, `purchases/credits/spend`, `purchases/credits/forget`, `purchases/revenuecat` |
| `AddSpineAI` | `ai/features/{name}`, `ai/speech/{name}`, `ai/transcribe/{name}`, `ai/functions/{feature}/{name}`, `ai/usage`, `ai/realtime/{name}` |

The routes of a package the backend has not registered answer 404. The limits (fixed routes, no realtime relay, all four server packages referenced) are in the wiki: [Azure Functions](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/server-azure-functions.md).
