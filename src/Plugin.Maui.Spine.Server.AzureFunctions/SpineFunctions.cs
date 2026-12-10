using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Plugin.Maui.Spine.Purchases;
using Plugin.Maui.Spine.Server.AI;
using Plugin.Maui.Spine.Server.Authentication;
using Plugin.Maui.Spine.Server.Purchases;

namespace Plugin.Maui.Spine.Server.AzureFunctions;

/// <summary>What the function classes share: a route of a server package the backend has not registered answers 404.</summary>
internal static class Registered
{
    public static Task<IResult> When<TService>(HttpRequest request, Func<Task<IResult>> handler) where TService : class =>
        request.HttpContext.RequestServices.GetService<TService>() is null ? Task.FromResult(Results.NotFound()) : handler();

    public static Task<IResult> When<TService>(HttpRequest request, Func<IResult> handler) where TService : class =>
        When<TService>(request, () => Task.FromResult(handler()));
}

/// <summary>
/// <c>Plugin.Maui.Spine.Server</c>'s push endpoint as a function: <c>PUT</c> and <c>DELETE push/installations/{id}</c>,
/// what <c>MapSpinePushNotifications()</c> maps under ASP.NET Core. Answers 404 until the backend calls
/// <c>AddSpinePushNotifications</c>.
/// </summary>
public sealed class SpinePushFunctions
{
    /// <summary>Registers or removes a device.</summary>
    [Function("SpinePushInstallation")]
    public Task<IResult> Installation(
        [HttpTrigger(AuthorizationLevel.Anonymous, "put", "delete", Route = "push/installations/{id}")] HttpRequest request, CancellationToken ct) =>
        Registered.When<SpinePushNotificationsServerOptions>(request, () => SpinePushNotificationsEndpoints.HandleAsync(request, ct));
}

/// <summary>
/// <c>Plugin.Maui.Spine.Server.Authentication</c>'s endpoints as functions under <c>auth/</c>, what
/// <c>MapSpineAuthentication()</c> and <c>MapSpinePasskeyAssociations()</c> map under ASP.NET Core. They answer 404
/// until the backend calls <c>AddSpineAuthentication</c>.
/// </summary>
public sealed class SpineAuthFunctions
{
    /// <summary><c>GET auth/nonce</c>.</summary>
    [Function("SpineAuthNonce")]
    public Task<IResult> Nonce([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "auth/nonce")] HttpRequest request, CancellationToken ct) =>
        Registered.When<SpineAuthOptions>(request, () => SpineAuthEndpoints.NonceAsync(request, ct));

    /// <summary><c>POST auth/token</c>.</summary>
    [Function("SpineAuthRefresh")]
    public Task<IResult> Refresh([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "auth/token")] HttpRequest request, CancellationToken ct) =>
        Registered.When<SpineAuthOptions>(request, () => SpineAuthEndpoints.RefreshAsync(request, ct));

    /// <summary><c>POST auth/revoke</c>.</summary>
    [Function("SpineAuthRevoke")]
    public Task<IResult> Revoke([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "auth/revoke")] HttpRequest request, CancellationToken ct) =>
        Registered.When<SpineAuthOptions>(request, () => SpineAuthEndpoints.RevokeAsync(request, ct));

    /// <summary><c>DELETE auth/account</c>.</summary>
    [Function("SpineAuthDeleteAccount")]
    public Task<IResult> DeleteAccount([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "auth/account")] HttpRequest request, CancellationToken ct) =>
        Registered.When<SpineAuthOptions>(request, () => SpineAuthEndpoints.DeleteAccountAsync(request, ct));

    /// <summary><c>POST auth/password/{action}</c>.</summary>
    [Function("SpineAuthPassword")]
    public Task<IResult> Password([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "auth/password/{action}")] HttpRequest request, string action, CancellationToken ct) =>
        Registered.When<SpineAuthOptions>(request, () => SpineAuthEndpoints.PasswordAsync(request, action, ct));

    /// <summary><c>GET auth/{provider}/start</c>.</summary>
    [Function("SpineAuthStart")]
    public Task<IResult> Start([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "auth/{provider}/start")] HttpRequest request, string provider, CancellationToken ct) =>
        Registered.When<SpineAuthOptions>(request, () => SpineAuthEndpoints.StartAsync(request, provider, ct));

    /// <summary><c>GET</c> and <c>POST auth/{provider}/callback</c>.</summary>
    [Function("SpineAuthCallback")]
    public Task<IResult> Callback([HttpTrigger(AuthorizationLevel.Anonymous, "get", "post", Route = "auth/{provider}/callback")] HttpRequest request, string provider, CancellationToken ct) =>
        Registered.When<SpineAuthOptions>(request, () => SpineAuthEndpoints.CallbackAsync(request, provider, ct));

    /// <summary><c>POST auth/{provider}/token</c>.</summary>
    [Function("SpineAuthIdToken")]
    public Task<IResult> IdToken([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "auth/{provider}/token")] HttpRequest request, string provider, CancellationToken ct) =>
        Registered.When<SpineAuthOptions>(request, () => SpineAuthEndpoints.IdTokenAsync(request, provider, ct));

    /// <summary><c>POST auth/link/ticket</c>, and <c>POST</c> and <c>DELETE auth/link/{provider}</c>.</summary>
    /// <remarks>
    /// One function for both: the Functions host gives <c>auth/link/ticket</c> to the route with the parameter
    /// when the two are functions of their own.
    /// </remarks>
    [Function("SpineAuthLink")]
    public Task<IResult> Link([HttpTrigger(AuthorizationLevel.Anonymous, "post", "delete", Route = "auth/link/{provider}")] HttpRequest request, string provider, CancellationToken ct) =>
        Registered.When<SpineAuthOptions>(request, () =>
            HttpMethods.IsDelete(request.Method) ? SpineAuthEndpoints.UnlinkAsync(request, provider, ct)
            : provider == "ticket" ? SpineAuthEndpoints.LinkTicketAsync(request, ct)
            : SpineAuthEndpoints.LinkAsync(request, provider, ct));

    /// <summary><c>DELETE auth/link/{provider}/{subject}</c>.</summary>
    [Function("SpineAuthUnlinkSubject")]
    public Task<IResult> UnlinkSubject([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "auth/link/{provider}/{subject}")] HttpRequest request, string provider, string subject, CancellationToken ct) =>
        Registered.When<SpineAuthOptions>(request, () => SpineAuthEndpoints.UnlinkAsync(request, provider, subject, ct));

    /// <summary><c>POST auth/pending/{action}</c>.</summary>
    [Function("SpineAuthPending")]
    public Task<IResult> Pending([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "auth/pending/{action}")] HttpRequest request, string action, CancellationToken ct) =>
        Registered.When<SpineAuthOptions>(request, () => SpineAuthEndpoints.PendingAsync(request, action, ct));

    /// <summary><c>POST auth/passkey/{*action}</c>.</summary>
    [Function("SpineAuthPasskey")]
    public Task<IResult> Passkey([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "auth/passkey/{*action}")] HttpRequest request, string action, CancellationToken ct) =>
        Registered.When<SpineAuthOptions>(request, () => SpineAuthEndpoints.PasskeyAsync(request, action, ct));

    /// <summary><c>GET auth/.well-known/jwks.json</c>.</summary>
    [Function("SpineAuthJwks")]
    public Task<IResult> Jwks([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "auth/.well-known/jwks.json")] HttpRequest request) =>
        Registered.When<SpineAuthOptions>(request, () => SpineAuthEndpoints.Jwks(request));

    /// <summary><c>GET .well-known/apple-app-site-association</c>; at the site's root only when the host's route prefix is empty.</summary>
    [Function("SpineAuthAppleAppSiteAssociation")]
    public Task<IResult> AppleAppSiteAssociation([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = ".well-known/apple-app-site-association")] HttpRequest request) =>
        Registered.When<SpineAuthOptions>(request, () => SpineAuthEndpoints.AppleAppSiteAssociation(request));

    /// <summary><c>GET .well-known/assetlinks.json</c>; at the site's root only when the host's route prefix is empty.</summary>
    [Function("SpineAuthAssetLinks")]
    public Task<IResult> AssetLinks([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = ".well-known/assetlinks.json")] HttpRequest request) =>
        Registered.When<SpineAuthOptions>(request, () => SpineAuthEndpoints.AssetLinks(request));
}

/// <summary>
/// <c>Plugin.Maui.Spine.Server.Purchases</c>' endpoints as functions under <c>purchases/</c>, what
/// <c>MapSpinePurchases()</c> maps under ASP.NET Core. They answer 404 until the backend calls <c>AddSpinePurchases</c>.
/// </summary>
public sealed class SpinePurchasesFunctions
{
    /// <summary><c>GET purchases/credits</c>.</summary>
    [Function("SpinePurchasesCredits")]
    public Task<IResult> Credits([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "purchases/credits")] HttpRequest request, CancellationToken ct) =>
        Registered.When<IPurchaseLedger>(request, () => SpinePurchasesEndpoints.CreditsAsync(request, ct));

    /// <summary><c>POST purchases/credits/spend</c>.</summary>
    [Function("SpinePurchasesSpend")]
    public Task<IResult> Spend([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "purchases/credits/spend")] HttpRequest request, CancellationToken ct) =>
        Registered.When<IPurchaseLedger>(request, () => SpinePurchasesEndpoints.SpendAsync(request, ct));

    /// <summary><c>POST purchases/credits/forget</c>.</summary>
    [Function("SpinePurchasesForget")]
    public Task<IResult> Forget([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "purchases/credits/forget")] HttpRequest request, CancellationToken ct) =>
        Registered.When<IPurchaseLedger>(request, () => SpinePurchasesEndpoints.ForgetAsync(request, ct));

    /// <summary><c>POST purchases/revenuecat</c>, the webhook.</summary>
    [Function("SpinePurchasesRevenueCat")]
    public Task<IResult> RevenueCat([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "purchases/revenuecat")] HttpRequest request, CancellationToken ct) =>
        Registered.When<IPurchaseLedger>(request, () => SpinePurchasesEndpoints.RevenueCatAsync(request, ct));
}

/// <summary>
/// <c>Plugin.Maui.Spine.Server.AI</c>'s endpoints as functions under <c>ai/</c>, what <c>MapSpineAI()</c> and
/// <c>MapSpineRealtimeSessions()</c> map under ASP.NET Core, without the realtime relay: a WebSocket has no place
/// in a function. They answer 404 until the backend calls <c>AddSpineAI</c>.
/// </summary>
public sealed class SpineAIFunctions
{
    /// <summary><c>POST ai/features/{name}</c>.</summary>
    [Function("SpineAIFeature")]
    public Task<IResult> Feature([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "ai/features/{name}")] HttpRequest request, string name, CancellationToken ct) =>
        Registered.When<SpineAIServerOptions>(request, () => SpineAIEndpoints.FeatureAsync(request, name, ct));

    /// <summary><c>GET ai/features/{name}/functions</c>.</summary>
    [Function("SpineAIFunctions")]
    public Task<IResult> Functions([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "ai/features/{name}/functions")] HttpRequest request, string name, CancellationToken ct) =>
        Registered.When<SpineAIServerOptions>(request, () => SpineAIEndpoints.FunctionsAsync(request, name, ct));

    /// <summary><c>POST ai/functions/{feature}/{name}</c>.</summary>
    [Function("SpineAIFunction")]
    public Task<IResult> Function([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "ai/functions/{feature}/{name}")] HttpRequest request, string feature, string name, CancellationToken ct) =>
        Registered.When<SpineAIServerOptions>(request, () => SpineAIEndpoints.FunctionAsync(request, feature, name, ct));

    /// <summary><c>POST ai/speech/{name}</c>.</summary>
    [Function("SpineAISpeech")]
    public Task<IResult> Speech([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "ai/speech/{name}")] HttpRequest request, string name, CancellationToken ct) =>
        Registered.When<SpineAIServerOptions>(request, () => SpineAIEndpoints.SpeechAsync(request, name, ct));

    /// <summary><c>POST ai/transcribe/{name}</c>.</summary>
    [Function("SpineAITranscribe")]
    public Task<IResult> Transcribe([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "ai/transcribe/{name}")] HttpRequest request, string name, CancellationToken ct) =>
        Registered.When<SpineAIServerOptions>(request, () => SpineAIEndpoints.TranscribeAsync(request, name, ct));

    /// <summary><c>GET ai/usage</c>.</summary>
    [Function("SpineAIUsage")]
    public Task<IResult> Usage([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "ai/usage")] HttpRequest request, CancellationToken ct) =>
        Registered.When<SpineAIServerOptions>(request, () => SpineAIEndpoints.UsageAsync(request, ct));

    /// <summary><c>POST ai/realtime/{name}</c>.</summary>
    [Function("SpineAIRealtimeSession")]
    public Task<IResult> RealtimeSession([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "ai/realtime/{name}")] HttpRequest request, string name, CancellationToken ct) =>
        Registered.When<SpineAIServerOptions>(request, () => SpineAIEndpoints.RealtimeSessionAsync(request, name, ct));

    /// <summary><c>POST ai/realtime/{name}/usage</c>.</summary>
    [Function("SpineAIRealtimeUsage")]
    public Task<IResult> RealtimeUsage([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "ai/realtime/{name}/usage")] HttpRequest request, string name, CancellationToken ct) =>
        Registered.When<SpineAIServerOptions>(request, () => SpineAIEndpoints.RealtimeUsageAsync(request, name, ct));
}
