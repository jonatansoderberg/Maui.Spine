using Microsoft.Maui.LifecycleEvents;
using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Services;

/// <summary>
/// The one place links come in: the platform's entry points hand every URL the app is opened with to
/// <see cref="Receive"/>, and the app's code and the other packages come through <see cref="ISpineLinks"/>.
/// A link waits for the app's first page, then goes to a package that owns it or to the app's routes.
/// </summary>
internal sealed class LinkService : ISpineLinks
{
    private readonly LinkRouter _router;

    public LinkService(SpineOptions options, SpineReadiness readiness, IServiceProvider services) =>
        _router = new LinkRouter(
            options.Links.Routes,
            readiness.WhenRootSet,
            services,
            () => services.GetServices<ISpineLinkHandler>().Select<ISpineLinkHandler, Func<Uri, bool>>(static handler => handler.TryHandle),
            static dispatch => MainThread.IsMainThread ? dispatch() : MainThread.InvokeOnMainThreadAsync(dispatch),
            Console.WriteLine);

    public Task<bool> OpenAsync(string link, SpineLinkSource source = SpineLinkSource.App) => _router.RouteAsync(link, source);

    /// <summary>A URL the system opened the app with. Never logged: a link can carry a secret.</summary>
    internal static void Receive(string? url)
    {
        if (!string.IsNullOrEmpty(url) && IPlatformApplication.Current?.Services?.GetService<LinkService>() is { } links)
            _ = links._router.RouteAsync(url, SpineLinkSource.Url);
    }

    internal static void ConfigurePlatform(MauiAppBuilder builder) => builder.ConfigureLifecycleEvents(static events =>
    {
#if IOS || MACCATALYST
        events.AddiOS(static ios =>
        {
            // A custom-scheme link: to the app delegate without scenes, to the scene with them.
            ios.OpenUrl(static (_, url, _) => ReceiveUrl(url));
            ios.SceneOpenUrl(static (_, contexts) =>
            {
                var any = false;
                if (contexts is not null)
                {
                    foreach (var context in contexts)
                        any |= ReceiveUrl(context.Url);
                }

                return any;
            });

            // A universal link comes as a browsing activity.
            ios.ContinueUserActivity(static (_, activity, _) => ReceiveActivity(activity));
            ios.SceneContinueUserActivity(static (_, activity) => ReceiveActivity(activity));

            // With scenes, the link that started the app is handed to the scene as it connects and to nothing else.
            ios.SceneWillConnect(static (_, _, options) =>
            {
                // Both sets are null, whatever the binding says, when the app was started by something else.
                if (options.UrlContexts is { } contexts)
                {
                    foreach (var context in contexts)
                        ReceiveUrl(context.Url);
                }

                if (options.UserActivities is { } activities)
                {
                    foreach (var activity in activities)
                        ReceiveActivity(activity);
                }
            });
        });

        static bool ReceiveUrl(Foundation.NSUrl? url)
        {
            // A file handed to the app is not a link.
            if (url is null || url.IsFileUrl || url.AbsoluteString is not { Length: > 0 } text)
                return false;

            Receive(text);
            return true;
        }

        static bool ReceiveActivity(Foundation.NSUserActivity activity)
        {
            if (activity.ActivityType != Foundation.NSUserActivityType.BrowsingWeb || activity.WebPageUrl?.AbsoluteString is not { Length: > 0 } text)
                return false;

            Receive(text);
            return true;
        }
#elif ANDROID
        events.AddAndroid(static android =>
        {
            // MAUI reports every activity's creation: the activities that only pass a link on to the app's
            // own (SpineLinkActivity, the widgets' and the search's) are not where it arrives.
            android.OnCreate(static (activity, _) =>
            {
                if (activity is MauiAppCompatActivity)
                    ReceiveIntent(activity.Intent);
            });
            android.OnNewIntent(static (_, intent) => ReceiveIntent(intent));
        });

        // The activity's intent is delivered again each time the activity is recreated (a rotation, a theme
        // change), so a link that was taken is marked on it.
        static void ReceiveIntent(Android.Content.Intent? intent)
        {
            const string taken = "plugin.maui.spine.links.TAKEN";

            // Reopened from the recent apps after the process was gone, the activity gets the intent it was first
            // started with, without the mark: that link has been followed, and a code in it is not to be used twice.
            if (intent is not { Action: Android.Content.Intent.ActionView, DataString: { Length: > 0 } url }
                || intent.GetBooleanExtra(taken, false)
                || intent.Flags.HasFlag(Android.Content.ActivityFlags.LaunchedFromHistory))
                return;

            intent.PutExtra(taken, true);
            Receive(url);
        }
#endif
    });
}
