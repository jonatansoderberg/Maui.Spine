using Android.App;
using Android.Content;
using Android.Content.PM;

namespace MauiSpineSampleApp;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
[IntentFilter([ Platform.Intent.ActionAppAction ], Categories = [ Intent.CategoryDefault ])]
public class MainActivity : MauiAppCompatActivity
{
#if DEBUG
    // The scripted checks of MainPageViewModel read environment variables, which adb cannot give an app. A Debug
    // build takes them as extras of the launch:
    // adb shell am start -n se.cosmomedia.spineshowcase/<activity> --es page "Loading states" --es do "wait:2;back"
    protected override void OnCreate(Android.OS.Bundle? savedInstanceState)
    {
        foreach (var (extra, variable) in new[] { ("page", "SPINE_SHOWCASE_PAGE"), ("do", "SPINE_SHOWCASE_DO"), ("theme", "SPINE_SHOWCASE_THEME"), ("leaks", "SPINE_SHOWCASE_LEAKS") })
        {
            if (Intent?.GetStringExtra(extra) is { Length: > 0 } value)
                Environment.SetEnvironmentVariable(variable, value);
        }

        base.OnCreate(savedInstanceState);
    }
#endif

    protected override void OnResume()
    {
        base.OnResume();
        Platform.OnResume(this);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        Platform.OnNewIntent(intent);
    }
}
