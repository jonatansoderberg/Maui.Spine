using Android.Content;
using Microsoft.Maui.LifecycleEvents;
using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Widgets.Services;

namespace Plugin.Maui.Spine.Widgets.Extensions;

public static partial class SpineWidgetsExtensions
{
    static partial void ConfigurePlatform(MauiAppBuilder builder, SpineWidgetsOptions options)
    {
        builder.Services.AddSingleton<IWidgetPlatform, NativeWidgetPlatform>();

        builder.ConfigureLifecycleEvents(events => events.AddAndroid(android =>
        {
            // The link trampoline is an activity too; its stop and its intent are not the app's.
            android.OnCreate((activity, state) =>
            {
                if (activity is SpineWidgetLinkActivity) return;
                if (state is null) RefreshAllInBackground(Services());
            });
            // Same as iOS at foreground: the notification the user swiped away may have gone while the app was not running.
            android.OnResume(activity =>
            {
                if (activity is SpineWidgetLinkActivity) return;
                if (Services().GetService<ILiveActivityService>() is LiveActivityService activities) activities.Reconcile();
            });
            android.OnStop(activity =>
            {
                if (activity is SpineWidgetLinkActivity) return;
                if (options.RefreshOnBackground) RefreshAllInBackground(Services());
                // With Plugin.Maui.Spine.BackgroundTasks a job runs the refresh; an alarm booked by an earlier version is cancelled.
                if (BackgroundTasksOwnRefresh(Services())) SpineBackgroundReceiver.Schedule(activity, TimeSpan.Zero);
                else if (WidgetStore.Kinds(activity).Length > 0) SpineBackgroundReceiver.Schedule(activity, options.BackgroundRefreshInterval);
            });
        }));

        static IServiceProvider Services() => IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI application has not started.");
    }
}
