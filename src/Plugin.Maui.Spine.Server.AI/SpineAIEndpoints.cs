using System.Globalization;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Plugin.Maui.Spine.Server.AI;

/// <summary>The body of <c>POST /ai/features/{name}</c>.</summary>
/// <param name="Messages">The conversation so far, in Microsoft.Extensions.AI's JSON.</param>
/// <param name="ConversationId">The provider's conversation, for providers that keep one.</param>
/// <param name="Functions">
/// The device functions the app has and will run when the model calls them. The server offers only those the feature
/// lists and declared with <c>AddDevice</c>, and takes a result back only for a call it made.
/// </param>
public sealed record AIFeatureRequest(IList<ChatMessage>? Messages, string? ConversationId = null, IList<AIFunctionOffer>? Functions = null);

/// <summary>The body of <c>POST /ai/speech/{name}</c>.</summary>
/// <param name="Text">What to read aloud.</param>
public sealed record AISpeechBody(string? Text);

/// <summary>
/// The AI endpoints, in a form both hosts can use: ASP.NET routing calls them through
/// <see cref="SpineAIEndpointRouteBuilderExtensions.MapSpineAI"/>, and an Azure Functions isolated worker calls
/// them from its own <c>[Function]</c>s.
/// </summary>
/// <remarks>
/// <para><c>POST /ai/features/{name}</c> runs an exposed feature. The body is an <see cref="AIFeatureRequest"/>. With
/// <c>Accept: text/event-stream</c> the answer is a stream of <see cref="ChatResponseUpdate"/>s, one per event, then an
/// event named <c>done</c>; otherwise it is one <see cref="ChatResponse"/>. All JSON is Microsoft.Extensions.AI's own.</para>
/// <para><c>POST /ai/realtime/{name}</c> sets up a realtime voice session for an exposed realtime feature, and
/// <c>/ai/realtime/{name}/relay</c> is the WebSocket a GPT-Live session talks through (ASP.NET Core only).</para>
/// <para><c>POST /ai/speech/{name}</c> reads text aloud with an exposed speech feature; with <c>Accept: audio/pcm</c> as it is made.</para>
/// <para><c>POST /ai/transcribe/{name}</c> writes down what a WAV body says, with an exposed transcription feature.</para>
/// <para><c>POST /ai/functions/{feature}/{name}</c> runs a server function a realtime session's model called.</para>
/// <para><c>GET /ai/usage?from=&amp;to=&amp;feature=</c> reports what was spent.</para>
/// </remarks>
public static class SpineAIEndpoints
{
    private const int MaxReportDays = 366;

    /// <summary>The media type of streamed speech: raw PCM16, little-endian, mono.</summary>
    internal const string PcmType = "audio/pcm";

    /// <summary>The header streamed speech carries its sample rate in.</summary>
    internal const string SampleRateHeader = "Spine-Sample-Rate";

    internal static JsonSerializerOptions Json { get; } = CreateJson();

    /// <summary>Runs an exposed feature for the caller of <paramref name="request"/>.</summary>
    /// <param name="request">The incoming request.</param>
    /// <param name="feature">The feature's name, from the route.</param>
    /// <param name="cancellationToken">Cancels the call; a client that goes away ends the stream.</param>
    /// <returns>The result to return from the host's own handler.</returns>
    /// <remarks>
    /// <para>Only features with <c>Expose: true</c> answer. Any other name gets the same 404 as a feature that is
    /// off, so the route does not reveal which features exist.</para>
    /// <para>The server owns the prompt. Only the text of user and assistant messages is kept, so the client's system and
    /// tool messages are dropped. <c>SystemPrompt</c> goes first. <c>MaxTurns</c> and <c>MaxInputTokens</c> are enforced
    /// with 413, and the client's options are ignored except the conversation id.</para>
    /// <para>The one exception is a result for a device function: a tool message whose call id the server handed to this
    /// caller is taken, with the server's own record of the call, once. The app says which device functions it has in
    /// <see cref="AIFeatureRequest.Functions"/>.</para>
    /// </remarks>
    public static async Task<IResult> FeatureAsync(HttpRequest request, string feature, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(feature);

        var services = request.HttpContext.RequestServices;
        var features = services.GetRequiredService<AIFeatures>();
        var registry = services.GetRequiredService<AIFeatureRegistry>();

        if (!registry.Current.Features.TryGetValue(feature, out var found) || !found.Options.Expose || found.Options.Kind != AIFeatureKind.Chat)
            return new AIFeatureOffException(feature, AIOffReason.NotConfigured).ToResult();

        var caller = await features.IdentifyAsync(request);
        if (features.Chat(found.Name, caller) is not { } client)
            return new AIFeatureOffException(found.Name, features.OffReason(found.Name)).ToResult();

        AIFeatureRequest? body;
        try
        {
            body = await JsonSerializer.DeserializeAsync<AIFeatureRequest>(request.Body, Json, cancellationToken);
        }
        catch (JsonException e)
        {
            return Results.BadRequest($"The body is not a feature request: {e.Message}");
        }

        if (body?.Messages is not { Count: > 0 } sent)
            return Results.BadRequest("The body has no messages.");

        var pending = services.GetRequiredService<AIPendingCalls>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Plugin.Maui.Spine.Server.AI");
        var messages = await ExposedMessagesAsync(found, caller, sent, pending, logger, cancellationToken);

        if (found.Options.MaxTurns is { } maxTurns && messages.Count(m => m.Role == ChatRole.User) > maxTurns)
            return new AIRequestTooLargeException(found.Name, "turns", maxTurns).ToResult();

        if (found.Options.MaxInputTokens is { } maxTokens && AIUsageMeter.Estimate(messages) > maxTokens)
            return new AIRequestTooLargeException(found.Name, "tokens", maxTokens).ToResult();

        var options = new ChatOptions { ConversationId = body.ConversationId };
        if (body.Functions is { Count: > 0 } offers)
            (options.AdditionalProperties ??= [])[FeatureFunctionsChatClient.OffersKey] = offers.Where(o => o?.Name is { Length: > 0 }).ToList();

        if (!WantsStream(request))
        {
            try
            {
                var response = await client.GetResponseAsync(messages, options, cancellationToken);
                return Results.Json(response, Json);
            }
            catch (AIFeatureException e)
            {
                return e.ToResult();
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return Failed(logger, found.Name, e);
            }
        }

        // The first update is awaited before the stream starts, so a refusal or a provider that fails at once still
        // gets a status code instead of a 200 with an error event.
        var updates = client.GetStreamingResponseAsync(messages, options, cancellationToken).GetAsyncEnumerator(cancellationToken);
        bool any;

        try
        {
            any = await updates.MoveNextAsync();
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            await updates.DisposeAsync();
            return e is AIFeatureException refused ? refused.ToResult() : Failed(logger, found.Name, e);
        }

        return TypedResults.ServerSentEvents(StreamAsync(updates, any, logger, found.Name, cancellationToken));
    }

    /// <summary>Sets up a realtime voice session the app connects to itself, for the caller of <paramref name="request"/>.</summary>
    /// <param name="request">
    /// The incoming request. It has no body: everything about the session is the feature's configuration. The query may
    /// ask for a voice (<c>?voice=</c>) and a shorter limit (<c>?maxMinutes=</c>).
    /// </param>
    /// <param name="feature">The feature's name, from the route.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>
    /// The result to return from the host's own handler: <c>{ feature, protocol, model, url, token, expiresAt, maxMinutes, tools }</c>.
    /// The app opens a WebSocket to <c>url</c> with <c>Authorization: Bearer {token}</c> before <c>expiresAt</c>. <c>tools</c> are
    /// the feature's functions, <c>{ name, description, parameters, runsOn, prefer }</c>; the app forwards a call to one that
    /// runs on the server to <see cref="FunctionAsync"/>. For a Live feature, <c>protocol</c> is <c>openai-live</c> and
    /// <c>url</c> is the relay's, relative to the prefix: the app opens it with its own sign-in, and the server runs the
    /// server functions itself.
    /// </returns>
    /// <remarks>
    /// <para>Only features with <c>Kind: Realtime</c> and <c>Expose: true</c> answer, and only signed-in callers unless the
    /// feature sets <c>Callers: Any</c>. The provider's key stays on the server; the token opens connections only until it expires.</para>
    /// <para>Each session reserves its limit (the feature's <c>MaxMinutes</c>, or the shorter <c>maxMinutes</c> the app
    /// asked for) from the budgets when it is set up. A Live session is settled with what it used when it ends.</para>
    /// </remarks>
    public static async Task<IResult> RealtimeSessionAsync(HttpRequest request, string feature, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(feature);

        var services = request.HttpContext.RequestServices;
        var features = services.GetRequiredService<AIFeatures>();
        var registry = services.GetRequiredService<AIFeatureRegistry>();

        if (!registry.Current.Features.TryGetValue(feature, out var found) || !found.Options.Expose || found.Options.Kind != AIFeatureKind.Realtime)
            return new AIFeatureOffException(feature, AIOffReason.NotConfigured).ToResult();

        var caller = await features.IdentifyAsync(request);
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Plugin.Maui.Spine.Server.AI");
        AIRealtimeSession? session;

        try
        {
            // An app may ask for a voice (an avatar's); the feature's Voices decide whether it gets it.
            var voice = request.Query.TryGetValue("voice", out var asked) ? asked.ToString() : null;
            double? limit = request.Query.TryGetValue("maxMinutes", out var minutes)
                && double.TryParse(minutes.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var shorter) ? shorter : null;
            session = await features.RealtimeAsync(found.Name, caller, cancellationToken, voice, limit);
        }
        catch (AIFeatureException e)
        {
            return e.ToResult();
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return Failed(logger, found.Name, e);
        }

        if (session is null)
            return new AIFeatureOffException(found.Name, features.OffReason(found.Name)).ToResult();

        logger.LogInformation("AI feature '{Feature}': realtime session {Session} for {Caller}, token until {ExpiresAt:O}.",
            found.Name, session.ProviderSessionId ?? "(no id)", caller.Key, session.ExpiresAt);

        request.HttpContext.Response.Headers.CacheControl = "no-store";
        return Results.Json(new
        {
            feature = found.Name,
            protocol = session.Protocol,
            model = found.Model,
            url = session.Url,
            token = session.Token,
            expiresAt = session.ExpiresAt,
            maxMinutes = session.MaxMinutes,
            voice = session.Voice,
            usageTicket = session.UsageTicket,
            tools = ToolsOf(features, found),
            maxToolRounds = MaxToolRoundsOf(found),
            maxResultCharacters = MaxResultOf(found),
        }, Json);
    }

    /// <summary>
    /// <c>GET {prefix}/features/{name}/functions</c>: the feature's catalogue, the one list of what its sessions may call,
    /// with each function's schema, the sides that can run it, the side it prefers, and the feature's limits. An app's
    /// model on the device takes its tools from here, and a voice session from its token, which carries the same.
    /// </summary>
    public static async Task<IResult> FunctionsAsync(HttpRequest request, string feature, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var services = request.HttpContext.RequestServices;
        var features = services.GetRequiredService<AIFeatures>();
        var registry = services.GetRequiredService<AIFeatureRegistry>();

        if (!registry.Current.Features.TryGetValue(feature, out var found) || !found.Options.Expose)
            return new AIFeatureOffException(feature, AIOffReason.NotConfigured).ToResult();

        await Task.CompletedTask;
        return Results.Json(new
        {
            feature = found.Name,
            tools = ToolsOf(features, found),
            maxToolRounds = MaxToolRoundsOf(found),
            maxResultCharacters = MaxResultOf(found),
        }, Json);
    }

    private static IEnumerable<object> ToolsOf(AIFeatures features, AIFeature found) => features.FunctionsOf(found).Select(tool => new
    {
        name = tool.Name,
        description = tool.Description,
        parameters = tool.Parameters,
        runsOn = (string[])[.. tool.OnServer ? ["server"] : Array.Empty<string>(), .. tool.OnDevice ? ["device"] : Array.Empty<string>()],
        prefer = tool.Prefer == SpineAIFunctionSide.Server ? "server" : "device",
    });

    private static int MaxToolRoundsOf(AIFeature found) => Math.Max(1, found.Options.MaxToolRounds ?? FeatureFunctionsChatClient.DefaultMaxToolRounds);

    private static int MaxResultOf(AIFeature found) => found.Options.MaxToolResultCharacters ?? SpineAIFunction.DefaultMaxResultCharacters;

    /// <summary>
    /// <c>POST {prefix}/realtime/{feature}/usage</c>: what a session the app ran with the provider directly used, as the
    /// provider reported it in <c>response.done</c>, with the <c>usageTicket</c> from <see cref="RealtimeSessionAsync"/>.
    /// The server never sees such a session, so until this arrives the budget holds the reservation; with it the
    /// reservation is settled with the real tokens at the model's prices (audio tokens apart, as <c>audio_input_tokens</c>
    /// and <c>audio_output_tokens</c> under the price's <c>Additional</c>). The ticket is single-use and the caller's own.
    /// </summary>
    /// <param name="request">The incoming request; its body is <c>{ ticket, usage: { inputTokens, cachedInputTokens, outputTokens, audioInputTokens, audioOutputTokens }, seconds }</c>.</param>
    /// <param name="feature">The feature's name, from the route.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>200 <c>{ settled: true }</c>; 400 for a body the server cannot read; 401 for a ticket that is missing, expired or used; 403 for another caller's ticket.</returns>
    public static async Task<IResult> RealtimeUsageAsync(HttpRequest request, string feature, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(feature);

        var services = request.HttpContext.RequestServices;
        var features = services.GetRequiredService<AIFeatures>();
        var registry = services.GetRequiredService<AIFeatureRegistry>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Plugin.Maui.Spine.Server.AI");

        if (!registry.Current.Features.TryGetValue(feature, out var found) || !found.Options.Expose || found.Options.Kind != AIFeatureKind.Realtime)
            return new AIFeatureOffException(feature, AIOffReason.NotConfigured).ToResult();

        AIRealtimeUsageBody? body;
        try
        {
            body = await request.ReadFromJsonAsync<AIRealtimeUsageBody>(Json, cancellationToken);
        }
        catch (JsonException)
        {
            body = null;
        }
        if (body?.Usage is not { } reported || !reported.IsSane || body.Seconds is < 0 or > 86_400)
            return Results.BadRequest("The body is { ticket, usage: { inputTokens, cachedInputTokens, outputTokens, audioInputTokens, audioOutputTokens }, seconds }.");

        var tickets = services.GetRequiredService<AIRealtimeTickets>();
        var ticket = tickets.Read(body.Ticket);
        if (ticket is null || ticket.Feature != found.Name)
            return Results.Text("The usage ticket is missing, expired, or for another feature.", statusCode: 401);

        var caller = await features.IdentifyAsync(request);
        if (caller.Key != ticket.Caller)
        {
            logger.LogWarning("AI feature '{Feature}': a usage report for {Ticket} came from {Caller}.", found.Name, ticket.Caller, caller.Key);
            return Results.Text("The usage ticket was issued to another caller.", statusCode: 403);
        }
        if (!tickets.TryUse(ticket))
            return Results.Text("The usage ticket was used already.", statusCode: 401);

        var usage = new UsageDetails
        {
            InputTokenCount = Math.Max(0, reported.InputTokens - reported.AudioInputTokens),
            CachedInputTokenCount = reported.CachedInputTokens,
            OutputTokenCount = Math.Max(0, reported.OutputTokens - reported.AudioOutputTokens),
            AdditionalCounts = new() { ["audio_input_tokens"] = reported.AudioInputTokens, ["audio_output_tokens"] = reported.AudioOutputTokens },
        };
        await services.GetRequiredService<AIUsageMeter>().SettleAsync(found, caller, found.Model, usage, 0, (decimal)ticket.Minutes, TimeSpan.FromSeconds(body.Seconds));
        logger.LogInformation(
            "AI feature '{Feature}': {Caller} reported a direct realtime session of {Seconds:0.#} s: {Input} in ({Cached} cached, {AudioIn} audio), {Output} out ({AudioOut} audio); the reservation of {Minutes} min is settled.",
            found.Name, caller.Key, body.Seconds, reported.InputTokens, reported.CachedInputTokens, reported.AudioInputTokens, reported.OutputTokens, reported.AudioOutputTokens, ticket.Minutes);
        return Results.Json(new { settled = true }, Json);
    }

    /// <summary>
    /// The WebSocket a GPT-Live session talks through: the app connects with the ticket <see cref="RealtimeSessionAsync"/>
    /// gave it and its own sign-in, and the server opens the provider's socket with its key. ASP.NET Core only, with
    /// <c>app.UseWebSockets()</c>; <c>MapSpineRealtimeSessions</c> maps it.
    /// </summary>
    /// <param name="context">The upgrade request.</param>
    /// <param name="feature">The feature's name, from the route.</param>
    /// <param name="cancellationToken">Ends the session.</param>
    /// <returns>When the session has ended and been settled.</returns>
    /// <remarks>
    /// The ticket is good for one connection within <c>TokenSeconds</c>, for the caller it was issued to. The session
    /// holds one of the caller's <c>ConcurrentPerCaller</c> places while it runs.
    /// </remarks>
    public static async Task RealtimeRelayAsync(HttpContext context, string feature, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(feature);

        var services = context.RequestServices;
        var features = services.GetRequiredService<AIFeatures>();
        var registry = services.GetRequiredService<AIFeatureRegistry>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Plugin.Maui.Spine.Server.AI");

        if (!context.WebSockets.IsWebSocketRequest)
        {
            // The usual cause is a host without the WebSocket middleware: say so rather than a bare 400.
            await Results.BadRequest("The relay is a WebSocket. Connect with a WebSocket, and call app.UseWebSockets() before mapping it.").ExecuteAsync(context);
            return;
        }

        if (!registry.Current.Features.TryGetValue(feature, out var found) || !found.Options.Expose || found.Options.Kind != AIFeatureKind.Realtime
            || found.Options.Realtime is not { } realtime || !(realtime.Protocol == AIRealtimeProtocol.Live || (realtime.Protocol == AIRealtimeProtocol.Realtime && realtime.Relay)))
        {
            await new AIFeatureOffException(feature, AIOffReason.NotConfigured).ToResult().ExecuteAsync(context);
            return;
        }

        var tickets = services.GetRequiredService<AIRealtimeTickets>();
        var ticket = tickets.Read(context.Request.Query["ticket"].ToString());
        if (ticket is null || ticket.Feature != found.Name)
        {
            await Results.Text("The ticket is missing, expired, used, or for another feature. Ask POST realtime/{feature} for a new one.", statusCode: 401)
                .ExecuteAsync(context);
            return;
        }

        var caller = await features.IdentifyAsync(context.Request);
        if (caller.Key != ticket.Caller)
        {
            logger.LogWarning("AI feature '{Feature}': a Live ticket for {Ticket} came from {Caller}.", found.Name, ticket.Caller, caller.Key);
            await Results.Text("The ticket was issued to another caller; connect with the sign-in that asked for it.", statusCode: 403).ExecuteAsync(context);
            return;
        }

        if (!tickets.TryUse(ticket))
        {
            await Results.Text("The ticket was used already. Ask POST realtime/{feature} for a new one.", statusCode: 401).ExecuteAsync(context);
            return;
        }

        var live = realtime.Protocol == AIRealtimeProtocol.Live;
        if (!features.TryGetOn(found.Name, out _) || (live ? found.Realtime is not IAILiveProvider : found.Realtime is not IAIRealtimeRelayProvider))
        {
            await new AIFeatureOffException(found.Name, features.OffReason(found.Name)).ToResult().ExecuteAsync(context);
            return;
        }

        var gate = services.GetRequiredService<AIBudgetGate>();
        IDisposable lease;
        try
        {
            lease = gate.Acquire(found, caller, "relay");
        }
        catch (AIFeatureException e)
        {
            await e.ToResult().ExecuteAsync(context);
            return;
        }

        using var held = lease;
        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var options = services.GetRequiredService<SpineAIServerOptions>();
        var meter = services.GetRequiredService<AIUsageMeter>();
        if (live)
            await new AIRealtimeRelay(context, socket, found, caller, ticket, (IAILiveProvider)found.Realtime!, features, options, gate, meter, logger).RunAsync(cancellationToken);
        else
            await new AIRealtimeApiRelay(context, socket, found, caller, ticket, (IAIRealtimeRelayProvider)found.Realtime!, features, options, gate, meter, logger).RunAsync(cancellationToken);
    }

    /// <summary>
    /// Runs a server function a realtime session's model called, for the caller of <paramref name="request"/>. The app
    /// forwards the call here, with its own sign-in, and hands the result to the model.
    /// </summary>
    /// <param name="request">The incoming request; its body is an <see cref="AIFunctionCallBody"/>.</param>
    /// <param name="feature">The realtime feature's name, from the route.</param>
    /// <param name="function">The function's name, from the route.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>
    /// The result to return from the host's own handler: <c>{ result }</c>, what the model reads. A function that needs
    /// sign-in, fails, or gets arguments its schema does not have answers 200 with <c>{ "error": …, "message": … }</c> as
    /// the result, so the model can tell the user.
    /// </returns>
    /// <remarks>
    /// Only exposed realtime features that list the function answer, and only for the callers the feature allows; any
    /// other name gets the same 404 as a feature that is off. The calls have rate and concurrency limiters of their own
    /// with the feature's limits, the feature's budgets must not be spent, and every call is logged.
    /// </remarks>
    public static async Task<IResult> FunctionAsync(HttpRequest request, string feature, string function, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(feature);
        ArgumentNullException.ThrowIfNull(function);

        var services = request.HttpContext.RequestServices;
        var features = services.GetRequiredService<AIFeatures>();
        var registry = services.GetRequiredService<AIFeatureRegistry>();
        var options = services.GetRequiredService<SpineAIServerOptions>();

        // Any exposed feature: a realtime session forwards its calls here, and so does an app's model on the device.
        if (!registry.Current.Features.TryGetValue(feature, out var found) || !found.Options.Expose
            || found.Options.Functions?.Contains(function, StringComparer.Ordinal) != true || options.Functions.ServerFunction(function) is not { } declared)
            return new AIFeatureOffException(feature, AIOffReason.NotConfigured).ToResult();

        if (!features.TryGetOn(found.Name, out _))
            return new AIFeatureOffException(found.Name, features.OffReason(found.Name)).ToResult();

        AIFunctionCallBody? body;
        try
        {
            body = request.ContentLength is 0 ? null : await JsonSerializer.DeserializeAsync<AIFunctionCallBody>(request.Body, Json, cancellationToken);
        }
        catch (JsonException e)
        {
            return Results.BadRequest($"The body is not a function call: {e.Message}");
        }

        if (body?.Arguments is { ValueKind: not (JsonValueKind.Object or JsonValueKind.Null or JsonValueKind.Undefined) })
            return Results.BadRequest("The arguments are not a JSON object.");

        var caller = await features.IdentifyAsync(request);
        var gate = services.GetRequiredService<AIBudgetGate>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Plugin.Maui.Spine.Server.AI");

        IDisposable lease;
        try
        {
            lease = gate.Acquire(found, caller, "functions");
        }
        catch (AIFeatureException e)
        {
            return e.ToResult();
        }

        using var held = lease;
        try
        {
            await gate.CheckAsync(found, caller, cancellationToken);
        }
        catch (AIFeatureException e)
        {
            return e.ToResult();
        }

        var client = AIClientContext.From(request);
        var context = new SpineAIFunctionContext(caller, SpineAIFunctionSide.Server)
        {
            Feature = found.Name,
            ConversationId = client.Conversation,
            CallId = body?.CallId,
            TimeZone = client.TimeZone,
            Locale = client.Locale,
            User = caller.Kind == AICallerKind.SignedIn ? request.HttpContext.User : new ClaimsPrincipal(new ClaimsIdentity()),
            Services = services,
            CancellationToken = cancellationToken,
            MaxResultCharacters = found.Options.MaxToolResultCharacters ?? SpineAIFunction.DefaultMaxResultCharacters,
        };

        var arguments = body?.Arguments is { ValueKind: JsonValueKind.Object } given
            ? given.EnumerateObject().ToDictionary(p => p.Name, p => (object?)p.Value.Clone(), StringComparer.Ordinal)
            : new Dictionary<string, object?>(StringComparer.Ordinal);

        logger.LogInformation("AI feature '{Feature}': {Caller} forwarded a call to '{Function}' ({CallId}).", found.Name, caller.Key, function, body?.CallId ?? "no id");

        request.HttpContext.Response.Headers.CacheControl = "no-store";
        return Results.Json(new { result = await declared.InvokeAsync(arguments, context) }, Json);
    }

    /// <summary>Reads text aloud with an exposed speech feature, for the caller of <paramref name="request"/>.</summary>
    /// <param name="request">The incoming request; its body is an <see cref="AISpeechBody"/>.</param>
    /// <param name="feature">The feature's name, from the route.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>
    /// The result to return from the host's own handler: <c>{ feature, sampleRate, audio, visemes, durationMs }</c>, where
    /// <c>audio</c> is PCM16 little-endian mono in base64 and each viseme is <c>{ id, offsetMs }</c> in Azure Speech's
    /// alphabet of 22 (empty when the provider has none).
    /// </returns>
    /// <remarks>
    /// Only features with <c>Kind: Speech</c> and <c>Expose: true</c> answer. The voice, language and style are the
    /// feature's; a text longer than its <c>MaxCharacters</c> gets 413.
    /// </remarks>
    public static async Task<IResult> SpeechAsync(HttpRequest request, string feature, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(feature);

        var services = request.HttpContext.RequestServices;
        var features = services.GetRequiredService<AIFeatures>();
        var registry = services.GetRequiredService<AIFeatureRegistry>();

        if (!registry.Current.Features.TryGetValue(feature, out var found) || !found.Options.Expose || found.Options.Kind != AIFeatureKind.Speech)
            return new AIFeatureOffException(feature, AIOffReason.NotConfigured).ToResult();

        AISpeechBody? body;
        try
        {
            body = await JsonSerializer.DeserializeAsync<AISpeechBody>(request.Body, Json, cancellationToken);
        }
        catch (JsonException e)
        {
            return Results.BadRequest($"The body is not a speech request: {e.Message}");
        }

        if (body?.Text is not { Length: > 0 } text || string.IsNullOrWhiteSpace(text))
            return Results.BadRequest("The body has no text.");

        var caller = await features.IdentifyAsync(request);
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Plugin.Maui.Spine.Server.AI");

        if (request.Headers.Accept.ToString().Contains(PcmType, StringComparison.OrdinalIgnoreCase))
            return await StreamSpeechAsync(request, features, found.Name, text, caller, logger, cancellationToken);

        AISpeech? speech;

        try
        {
            speech = await features.SpeechAsync(found.Name, text, caller, cancellationToken);
        }
        catch (AIFeatureException e)
        {
            return e.ToResult();
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return Failed(logger, found.Name, e);
        }

        if (speech is null)
            return new AIFeatureOffException(found.Name, features.OffReason(found.Name)).ToResult();

        return Results.Json(new
        {
            feature = found.Name,
            sampleRate = speech.SampleRate,
            audio = Convert.ToBase64String(speech.Pcm.Span),
            visemes = speech.Visemes.Select(v => new { id = v.Id, offsetMs = Math.Round(v.Offset.TotalMilliseconds, 1) }),
            durationMs = Math.Round(speech.Duration.TotalMilliseconds),
        }, Json);
    }

    /// <summary>The speech route's answer as it is made: PCM16, little-endian, mono, with its rate in <see cref="SampleRateHeader"/>.</summary>
    private static async Task<IResult> StreamSpeechAsync(
        HttpRequest request, AIFeatures features, string feature, string text, AICaller caller, ILogger logger, CancellationToken cancellationToken)
    {
        AISpeechStream? stream;
        try
        {
            stream = await features.StreamSpeechAsync(feature, text, caller, cancellationToken);
        }
        catch (AIFeatureException e)
        {
            return e.ToResult();
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return Failed(logger, feature, e);
        }

        if (stream is null)
            return new AIFeatureOffException(feature, features.OffReason(feature)).ToResult();

        request.HttpContext.Response.Headers[SampleRateHeader] = stream.SampleRate.ToString(CultureInfo.InvariantCulture);
        request.HttpContext.Response.Headers.CacheControl = "no-store";
        return Results.Stream(async body =>
        {
            try
            {
                await foreach (var piece in stream.Pieces.WithCancellation(cancellationToken))
                {
                    await body.WriteAsync(piece, cancellationToken);
                    await body.FlushAsync(cancellationToken);
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // The status is sent; the app sees the audio end early, and the reason goes to the log.
                logger.LogError(e, "AI feature '{Feature}': the speech stream failed after it started.", feature);
            }
        }, PcmType);
    }

    /// <summary>Writes down what the audio in the body of <paramref name="request"/> says, with an exposed transcription feature.</summary>
    /// <param name="request">The incoming request; its body is a WAV file, PCM16 mono.</param>
    /// <param name="feature">The feature's name, from the route.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The result to return from the host's own handler: <c>{ feature, text }</c>.</returns>
    /// <remarks>
    /// Only features with <c>Kind: Transcription</c> and <c>Expose: true</c> answer. The language and prompt are the
    /// feature's; audio longer than its <c>MaxSeconds</c> gets 413.
    /// </remarks>
    public static async Task<IResult> TranscribeAsync(HttpRequest request, string feature, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(feature);

        var services = request.HttpContext.RequestServices;
        var features = services.GetRequiredService<AIFeatures>();
        var registry = services.GetRequiredService<AIFeatureRegistry>();

        if (!registry.Current.Features.TryGetValue(feature, out var found) || !found.Options.Expose || found.Options.Kind != AIFeatureKind.Transcription)
            return new AIFeatureOffException(feature, AIOffReason.NotConfigured).ToResult();

        // The feature's longest audio at 48 kHz stereo, so a body can never be far larger than what it may hold.
        var maxSeconds = (found.Options.Transcription ?? new AITranscriptionOptions()).MaxSeconds;
        var limit = 44L + maxSeconds * 48_000L * 2 * 2;
        if (request.ContentLength > limit)
            return new AIRequestTooLargeException(found.Name, "seconds", maxSeconds).ToResult();

        using var buffer = new MemoryStream();
        var chunk = new byte[16_384];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > limit)
                return new AIRequestTooLargeException(found.Name, "seconds", maxSeconds).ToResult();
            buffer.Write(chunk, 0, read);
        }

        var wav = buffer.GetBuffer().AsMemory(0, (int)buffer.Length);
        if (AITranscriptionProviders.DurationOf(wav.Span) <= TimeSpan.Zero)
            return Results.BadRequest("The body is not a WAV file with audio.");

        var caller = await features.IdentifyAsync(request);
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Plugin.Maui.Spine.Server.AI");
        AITranscription? heard;

        try
        {
            heard = await features.TranscribeAsync(found.Name, wav, caller, cancellationToken);
        }
        catch (AIFeatureException e)
        {
            return e.ToResult();
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return Failed(logger, found.Name, e);
        }

        if (heard is null)
            return new AIFeatureOffException(found.Name, features.OffReason(found.Name)).ToResult();

        request.HttpContext.Response.Headers.CacheControl = "no-store";
        return Results.Json(new { feature = found.Name, text = heard.Text }, Json);
    }

    /// <summary>Reports usage between <c>from</c> and <c>to</c>, by feature, model and day, with the top callers.</summary>
    /// <param name="request">
    /// The incoming request. Its query may hold <c>from</c> and <c>to</c> (dates or instants; by default the 30 days up to
    /// the end of today) and <c>feature</c>.
    /// </param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>401 unless <see cref="SpineAIServerOptions.AuthorizeReport"/> allows the request, otherwise the report.</returns>
    public static async Task<IResult> UsageAsync(HttpRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var services = request.HttpContext.RequestServices;
        var options = services.GetRequiredService<SpineAIServerOptions>();

        if (options.AuthorizeReport is not { } authorize || !await authorize(request))
            return Results.Unauthorized();

        var time = services.GetService<TimeProvider>() ?? TimeProvider.System;
        var registry = services.GetRequiredService<AIFeatureRegistry>().Current;
        var to = Instant(request.Query["to"]) ?? AIPeriod.Day(time.GetUtcNow(), registry.Zone).End;
        var from = Instant(request.Query["from"]) ?? to.AddDays(-30);
        if (from >= to) return Results.BadRequest("from must be before to.");
        if ((to - from).TotalDays > MaxReportDays) return Results.BadRequest($"A report covers at most {MaxReportDays} days.");

        var feature = request.Query["feature"].ToString() is { Length: > 0 } named ? named : null;
        var store = services.GetRequiredService<IAIUsageStore>();

        var records = new List<AIUsageRecord>();
        await foreach (var record in store.QueryAsync(from, to, feature, cancellationToken))
            records.Add(record);

        return Results.Json(AIUsageReport.Of(records, from, to, registry.Configuration.Currency, registry.Zone), Json);
    }

    internal static async Task<List<ChatMessage>> ExposedMessagesAsync(
        AIFeature feature, AICaller caller, IEnumerable<ChatMessage> sent, AIPendingCalls pending, ILogger logger, CancellationToken cancellationToken)
    {
        var messages = new List<ChatMessage>();
        if (feature.Options.SystemPrompt is { Length: > 0 } system) messages.Add(new ChatMessage(ChatRole.System, system));

        var max = feature.Options.MaxToolResultCharacters ?? SpineAIFunction.DefaultMaxResultCharacters;

        foreach (var message in sent)
        {
            if (message.Role == ChatRole.Tool)
            {
                foreach (var result in message.Contents.OfType<FunctionResultContent>())
                {
                    // The call is the server's own record: the client's copy of it, and any result for a call the server
                    // did not hand to this caller, never reaches the model.
                    if (result.CallId is { Length: > 0 } id && await pending.TakeAsync(feature.Name, caller, id, cancellationToken) is var (call, ran))
                    {
                        // A call the server ran itself keeps the server's result; only a device call takes the app's.
                        messages.Add(new ChatMessage(ChatRole.Assistant, [call]));
                        messages.Add(new ChatMessage(ChatRole.Tool, [new FunctionResultContent(id, ran is { } own ? own : Capped(result.Result, call.Name, max))]));
                        logger.LogInformation("AI feature '{Feature}': the app's result for '{Function}' ({CallId}) from {Caller}.", feature.Name, call.Name, id, caller.Key);
                    }
                    else
                    {
                        logger.LogDebug("AI feature '{Feature}': dropped a function result ({CallId}) from {Caller} for a call the server did not make.", feature.Name, result.CallId, caller.Key);
                    }
                }

                continue;
            }

            if (message.Role != ChatRole.User && message.Role != ChatRole.Assistant) continue;

            var text = message.Contents.OfType<TextContent>().Select(t => (AIContent)new TextContent(t.Text)).ToList();
            if (text.Count > 0) messages.Add(new ChatMessage(message.Role, text));
        }

        return messages;
    }

    private static object? Capped(object? result, string function, int max)
    {
        var length = result switch
        {
            null => 0,
            string text => text.Length,
            JsonElement element => element.GetRawText().Length,
            _ => JsonSerializer.Serialize(result, Json.GetTypeInfo(result.GetType())).Length,
        };

        return length > max ? SpineAIFunctionResult.Error($"The result of '{function}' was too large to read.", "tooLarge") : result;
    }

    private static bool WantsStream(HttpRequest request) =>
        request.Headers.Accept.ToString().Contains("text/event-stream", StringComparison.OrdinalIgnoreCase);

    private static async IAsyncEnumerable<SseItem<string>> StreamAsync(
        IAsyncEnumerator<ChatResponseUpdate> updates, bool any, ILogger logger, string feature, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var _ = updates;

        while (any)
        {
            yield return new SseItem<string>(JsonSerializer.Serialize(updates.Current, Json));

            string? failure = null;
            try
            {
                any = await updates.MoveNextAsync();
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                failure = e is AIFeatureException ? e.Message : "The model call failed.";
                logger.LogError(e, "AI feature '{Feature}': the stream failed after it started.", feature);
            }

            if (failure is not null)
            {
                yield return new SseItem<string>(JsonSerializer.Serialize(new { error = failure }, Json), "error");
                yield break;
            }
        }

        yield return new SseItem<string>("{}", "done");
    }

    private static IResult Failed(ILogger logger, string feature, Exception e)
    {
        // The provider's own message can name keys, quotas or internals, so it goes to the log and not to the app.
        logger.LogError(e, "AI feature '{Feature}': the model call failed.", feature);
        return Results.Problem("The model call failed.", statusCode: StatusCodes.Status502BadGateway);
    }

    private static DateTimeOffset? Instant(string? text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at) ? at : null;

    private static JsonSerializerOptions CreateJson()
    {
        var json = new JsonSerializerOptions(AIJsonUtilities.DefaultOptions) { WriteIndented = false };
        json.MakeReadOnly();
        return json;
    }
}

/// <summary>Maps the AI endpoints onto an ASP.NET Core application.</summary>
public static class SpineAIEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Maps <c>POST {prefix}/features/{name}</c> for exposed features, <c>POST {prefix}/speech/{name}</c> for exposed speech
    /// features, <c>POST {prefix}/transcribe/{name}</c> for exposed transcription features,
    /// <c>POST {prefix}/functions/{feature}/{name}</c> for a realtime session's server functions and
    /// <c>GET {prefix}/usage</c> for the report.
    /// </summary>
    /// <param name="endpoints">The application's route builder.</param>
    /// <param name="prefix">The path the endpoints live under.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapSpineAI(this IEndpointRouteBuilder endpoints, string prefix = "/ai")
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);

        var root = prefix.TrimEnd('/');
        endpoints.MapPost($"{root}/features/{{name}}", (HttpRequest request, string name, CancellationToken ct) => SpineAIEndpoints.FeatureAsync(request, name, ct));
        endpoints.MapPost($"{root}/speech/{{name}}", (HttpRequest request, string name, CancellationToken ct) => SpineAIEndpoints.SpeechAsync(request, name, ct));
        endpoints.MapPost($"{root}/transcribe/{{name}}", (HttpRequest request, string name, CancellationToken ct) => SpineAIEndpoints.TranscribeAsync(request, name, ct));
        endpoints.MapGet($"{root}/features/{{name}}/functions", (HttpRequest request, string name, CancellationToken ct) => SpineAIEndpoints.FunctionsAsync(request, name, ct));
        endpoints.MapPost($"{root}/functions/{{feature}}/{{name}}", (HttpRequest request, string feature, string name, CancellationToken ct) => SpineAIEndpoints.FunctionAsync(request, feature, name, ct));
        endpoints.MapGet($"{root}/usage", (HttpRequest request, CancellationToken ct) => SpineAIEndpoints.UsageAsync(request, ct));

        return endpoints;
    }

    /// <summary>
    /// Maps <c>POST {prefix}/realtime/{name}</c>, which hands the app a short-lived token for a realtime voice session
    /// (<see cref="SpineAIEndpoints.RealtimeSessionAsync"/>), and the WebSocket <c>{prefix}/realtime/{name}/relay</c> a
    /// GPT-Live session talks through (<see cref="SpineAIEndpoints.RealtimeRelayAsync"/>), which needs
    /// <c>app.UseWebSockets()</c> before it.
    /// </summary>
    /// <param name="endpoints">The application's route builder.</param>
    /// <param name="prefix">The path the endpoint lives under.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapSpineRealtimeSessions(this IEndpointRouteBuilder endpoints, string prefix = "/ai")
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);

        var root = prefix.TrimEnd('/');
        endpoints.MapPost($"{root}/realtime/{{name}}", (HttpRequest request, string name, CancellationToken ct) => SpineAIEndpoints.RealtimeSessionAsync(request, name, ct));
        endpoints.Map($"{root}/realtime/{{name}}/relay", (HttpContext context, string name) => SpineAIEndpoints.RealtimeRelayAsync(context, name, context.RequestAborted));
        endpoints.MapPost($"{root}/realtime/{{name}}/usage", (HttpRequest request, string name, CancellationToken ct) => SpineAIEndpoints.RealtimeUsageAsync(request, name, ct));

        return endpoints;
    }
}
