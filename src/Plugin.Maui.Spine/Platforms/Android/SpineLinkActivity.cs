using Android.App;
using Android.Content;
using Android.OS;

namespace Plugin.Maui.Spine.Services;

/// <summary>
/// The activity Android opens for the app's links. The build writes a class of the app's own that derives
/// from it and carries the intent filters for the app's scheme and hosts (<c>SpineLinkScheme</c>,
/// <c>SpineLinkHost</c>); it hands the link to the app's launcher activity, where MAUI's lifecycle surfaces
/// it as <c>OnCreate</c> or <c>OnNewIntent</c>, and ends. An app does not derive from it itself.
/// </summary>
// The derived class has its own task (empty affinity): inside the app's task it would sit above the main
// activity, and a single-top launch would then create a second main activity instead of delivering the intent.
public abstract class SpineLinkActivity : Activity
{
    /// <inheritdoc/>
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        if (Intent?.Data is { } url && PackageManager?.GetLaunchIntentForPackage(PackageName!)?.Component is { } main)
            StartActivity(new Intent(Android.Content.Intent.ActionView, url)
                .SetComponent(main)
                .AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop | ActivityFlags.ClearTop));

        Finish();
    }
}
