using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Common.Serialization;
using Plugin.Maui.Spine.PushNotifications.Services;

namespace Plugin.Maui.Spine.PushNotifications.Extensions;

/// <summary>Registers Spine.PushNotifications with the MAUI application builder.</summary>
public static partial class SpinePushNotificationsExtensions
{
    /// <summary>
    /// Adds <see cref="IPushNotificationService"/>, wires the platform's push callbacks, and registers the app's
    /// <see cref="IPushNotificationHandler"/>. <c>UseSpine()</c> calls it for an app that references this
    /// package; call it yourself to configure the options, before or after <c>UseSpine()</c>. The first
    /// call registers the services; every call applies its <paramref name="configure"/> to the same options.
    /// </summary>
    /// <param name="builder">The application builder.</param>
    /// <param name="configure">The backend, the permission policy, the channels and the handler.</param>
    /// <returns>The same builder, for chaining.</returns>
    /// <remarks>
    /// On iOS and Mac Catalyst the remote-notification delegate methods have to be added before
    /// <c>UIApplication.Main</c>, which is too early for this method: UIKit reads which callbacks the delegate
    /// implements when the delegate is assigned. An app built on <c>Plugin.Maui.Spine</c> gets them from the
    /// module initializer Spine generates; an app without it calls <c>SpinePushNotifications.Install()</c> in its
    /// <c>Program.Main</c>, see the wiki.
    /// </remarks>
    public static MauiAppBuilder UseSpinePushNotifications(this MauiAppBuilder builder, Action<SpinePushNotificationsOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var services = builder.Services;

        if (services.FirstOrDefault(static d => d.ServiceType == typeof(SpinePushNotificationsOptions) && !d.IsKeyedService)?.ImplementationInstance
            is not SpinePushNotificationsOptions options)
        {
            options = new SpinePushNotificationsOptions();
            Register(builder, options);
        }

        configure?.Invoke(options);

        if (options.HandlerType is { } handler)
            services.Replace(ServiceDescriptor.Transient(typeof(IPushNotificationHandler), handler));

        return builder;
    }

    private static void Register(MauiAppBuilder builder, SpinePushNotificationsOptions options)
    {
        var services = builder.Services;
        services.AddSingleton(options);
        services.AddSingleton(new PushNotificationsRegistered());
        services.AddSingleton<PushRegistrationClient>();
        services.AddSingleton<IPushNotificationService>(sp => new PushNotificationService(
            sp.GetRequiredService<IPushPlatform>(),
            sp.GetRequiredService<PushRegistrationClient>(),
            options,
            sp,
            sp.GetRequiredService<ILogger<PushNotificationService>>(),
            sp.GetService<TimeProvider>()));

        // When the app also uses Plugin.Maui.Spine.Widgets, Live Activity push tokens are what make
        // UpdateLiveActivityAsync work from a server, so they are on by default once both are present.
        // With widgets registered second, UseSpineWidgets sees PushNotificationsRegistered instead.
        foreach (var registered in services)
        {
            if (registered.ServiceType != typeof(SpineWidgetsOptions) || registered.IsKeyedService) continue;
            if (registered.ImplementationInstance is SpineWidgetsOptions widgets) widgets.LiveActivityPushTokens = true;
        }

        ConfigurePlatform(builder, options);

        // A platform added to the TFM list before its platform layer exists has no implementation.
        // TryAdd after ConfigurePlatform means the real one wins
        // wherever there is one, and the rule is in the code rather than in the order of two calls.
        services.TryAddSingleton<IPushPlatform, UnsupportedPushPlatform>();
        services.TryAddSingleton<ILocalNotificationService, UnsupportedLocalNotifications>();
    }

    static partial void ConfigurePlatform(MauiAppBuilder builder, SpinePushNotificationsOptions options);

    /// <summary>
    /// One received message: the app's handler decides what to show. Without a handler the system
    /// shows what it would have shown anyway.
    /// </summary>
    internal static async Task<PushPresentation> DeliverAsync(
        IServiceProvider services, PushMessage message, PushContext context)
    {
        var logger = services.GetRequiredService<ILogger<IPushNotificationService>>();

        if (services.GetService<IPushNotificationHandler>() is not { } handler)
            return DefaultPresentation;

        try
        {
            return await handler.OnReceivedAsync(message, context);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError(e, "Spine.PushNotifications: the handler threw on a received message.");
            return DefaultPresentation;
        }
    }

    /// <summary>
    /// What the system shows in the foreground when the app has no handler: the same thing it shows
    /// in the background, which is the least surprising default.
    /// </summary>
    internal const PushPresentation DefaultPresentation =
        PushPresentation.Banner | PushPresentation.Sound | PushPresentation.List;

    /// <summary>The user opened a notification. Runs on the main thread.</summary>
    internal static async Task OpenedAsync(IServiceProvider services, PushMessage message, string? action)
    {
        var logger = services.GetRequiredService<ILogger<IPushNotificationService>>();

        if (services.GetService<IPushNotificationHandler>() is { } handler)
        {
            try
            {
                await handler.OnOpenedAsync(message, action);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogError(e, "Spine.PushNotifications: the handler threw on an opened notification.");
            }
        }

        // The notification's route goes through the app's link routes (UseSpine(o => o.Links…)), the same
        // table the links that open the app use. An app that maps no routes reads the route in its handler.
        if (action is null && message.Route is { Length: > 0 } route && services.GetService<ISpineLinks>() is { } links)
            await links.OpenAsync(route, SpineLinkSource.Notification);
    }

    /// <summary>
    /// A button that does not open the app, or a reply. Runs without UI; the caller holds on to the
    /// platform's background time until this returns, so the process is not frozen mid-way.
    /// </summary>
    internal static async Task ActionAsync(IServiceProvider services, PushMessage message, string action, string? text)
    {
        var logger = services.GetRequiredService<ILogger<IPushNotificationService>>();

        if (services.GetService<IPushNotificationHandler>() is not { } handler)
        {
            logger.LogWarning("Spine.PushNotifications: button '{Action}' was tapped, but the app registered no IPushNotificationHandler to run it.", action);
            return;
        }

        try
        {
            await handler.OnActionAsync(message, action, text);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError(e, "Spine.PushNotifications: the handler threw on button '{Action}'.", action);
        }
    }

    /// <summary>The declared button <paramref name="action"/> in <paramref name="category"/>, when there is one.</summary>
    internal static PushAction? FindAction(SpinePushNotificationsOptions options, string? category, string action) =>
        options.Categories.FirstOrDefault(c => c.Id == category)?.Actions.FirstOrDefault(a => a.Id == action);

    /// <summary>
    /// Messages Spine handles itself: a widget rebuild, and a Live Activity on the platforms that
    /// render one in the app's own process. Both services live in <c>Plugin.Maui.Spine.Common</c>, so
    /// this package works whether or not the app also uses <c>Plugin.Maui.Spine.Widgets</c> — without
    /// it they are simply not registered and nothing happens.
    /// </summary>
    /// <returns><see langword="true"/> when Spine dealt with the message and nothing should be shown.</returns>
    internal static async Task<bool> HandleInternallyAsync(
        IServiceProvider services, PushMessage message, CancellationToken cancellationToken)
    {
        var logger = services.GetRequiredService<ILogger<IPushNotificationService>>();

        try
        {
            // A task first, so a widget message rebuilds the widgets from what it fetched.
            if ((message.Kind is PushKind.Silent or PushKind.Widget) && message.Data.GetValueOrDefault(PushKeys.Task) is { Length: > 0 } task)
                await RunTaskAsync(services, task, logger, cancellationToken);

            switch (message.Kind)
            {
                case PushKind.Widget when services.GetService<IWidgetService>() is { } widgets:
                    if (message.Data.GetValueOrDefault(PushKeys.Widget) is { Length: > 0 } kind)
                        await widgets.RefreshAsync(kind, cancellationToken);
                    else
                        await widgets.RefreshAllAsync(cancellationToken);
                    return true;

                case PushKind.LiveActivity when services.GetService<ILiveActivityService>() is { } activities:
                    return await LiveActivityAsync(activities, message, cancellationToken);

                default:
                    return false;
            }
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError(e, "Spine.PushNotifications: handling a {Kind} message failed.", message.Kind);
            return false;
        }
    }

    private static async Task RunTaskAsync(IServiceProvider services, string task, ILogger logger, CancellationToken cancellationToken)
    {
        if (services.GetService<IBackgroundTasks>() is not { } tasks)
        {
            logger.LogWarning("Spine.PushNotifications: the push asks for background task \"{Task}\", but Plugin.Maui.Spine.BackgroundTasks is not registered.", task);
            return;
        }

        if (!tasks.Names.Contains(task))
        {
            logger.LogWarning("Spine.PushNotifications: the push asks for background task \"{Task}\", which the app does not declare.", task);
            return;
        }

        await tasks.RequestAsync(task, BackgroundTaskTrigger.Push, cancellationToken);
    }

    private static async Task<bool> LiveActivityAsync(
        ILiveActivityService activities, PushMessage message, CancellationToken cancellationToken)
    {
        if (message.Data.GetValueOrDefault(PushKeys.Activity) is not { Length: > 0 } kind) return false;

        var running = activities.Active.FirstOrDefault(a => a.Kind == kind && !a.IsEnded);

        switch (message.Data.GetValueOrDefault("spine.event"))
        {
            case "end":
                if (running is not null) await running.EndAsync();
                return true;

            case "start" when running is null:
                if (Layout(message) is { } starting)
                    await activities.StartAsync(kind, starting, StaleAt(message), Channel(message));
                return true;

            default:
                // An update for an activity that is not running is the same situation as a start, and
                // the sender cannot know which it is: the device may have been restarted since.
                if (Layout(message) is not { } layout) return false;

                if (running is null) await activities.StartAsync(kind, layout, StaleAt(message), Channel(message));
                else await running.UpdateAsync(layout, StaleAt(message));

                return true;
        }

        static LiveActivityLayout? Layout(PushMessage message)
        {
            if (message.Data.GetValueOrDefault(PushKeys.Layout) is { Length: > 0 } json)
                return WidgetJson.DeserializeLayout(json);
            // Only the values, for a template the app installed (SpineWidgetsOptions.Templates): filled in here.
            if (message.Data.GetValueOrDefault(PushKeys.Template) is not { Length: > 0 } id
                || Services().GetService<SpineWidgetsOptions>()?.Templates.FirstOrDefault(t => t.Id == id) is not { } template
                || System.Text.Json.Nodes.JsonNode.Parse(message.Data.GetValueOrDefault(PushKeys.TemplateData) ?? "{}") is not System.Text.Json.Nodes.JsonObject data)
                return null;
            return template.RenderLayout(new LiveActivityTemplateData(id, data));
        }

        static string? Channel(PushMessage message) =>
            message.Data.GetValueOrDefault(PushKeys.ActivityChannel) is { Length: > 0 } channel ? channel : null;

        static DateTimeOffset? StaleAt(PushMessage message) =>
            message.Data.GetValueOrDefault("spine.stale") is { Length: > 0 } value &&
            long.TryParse(value, out var unix)
                ? DateTimeOffset.FromUnixTimeSeconds(unix)
                : null;
    }

    internal static IServiceProvider Services() => IPlatformApplication.Current?.Services
        ?? throw new InvalidOperationException("The MAUI application has not started.");
}
