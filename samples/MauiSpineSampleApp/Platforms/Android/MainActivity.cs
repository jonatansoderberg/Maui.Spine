using Android.App;
using Android.Content;
using Android.Content.PM;

namespace MauiSpineSampleApp;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
[IntentFilter([ Platform.Intent.ActionAppAction ], Categories = [ Intent.CategoryDefault ])]
public class MainActivity : MauiAppCompatActivity
{
    // MAUI's Material 3 theme brings the baseline purple and ignores colors.xml; the overlay puts
    // the default accent on native parts MAUI does not colour itself (the radio button circle).
    protected override void OnApplyThemeResource(Android.Content.Res.Resources.Theme? theme, int resid, bool first)
    {
        base.OnApplyThemeResource(theme, resid, first);
        theme?.ApplyStyle(MauiSpineSampleApp.Resource.Style.AccentOverlay, force: true);
    }

#if DEBUG
    // The scripted checks of MainPageViewModel read environment variables, which adb cannot give an app. A Debug
    // build takes them as extras of the launch:
    // adb shell am start -n se.cosmomedia.spineshowcase/<activity> --es page "Loading states" --es do "wait:2;back"
    protected override void OnCreate(Android.OS.Bundle? savedInstanceState)
    {
        foreach (var (extra, variable) in new[] { ("page", "SPINE_SHOWCASE_PAGE"), ("do", "SPINE_SHOWCASE_DO"), ("theme", "SPINE_SHOWCASE_THEME") })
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
