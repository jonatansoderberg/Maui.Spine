using Android.App;
using Microsoft.Maui.LifecycleEvents;
using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Extensions;

public static partial class SpineExtensions
{
    static partial void ConfigurePlatform(MauiAppBuilder builder, SpineOptions options)
    {
        if (options.Android.MaterialColours)
            builder.ConfigureLifecycleEvents(events => events.AddAndroid(android =>
                android.OnCreate((activity, _) => MaterialColours.Apply(activity))));
    }
}

/// <summary>
/// Lays <c>Spine.ThemeOverlay.Material</c> (<c>Platforms/Android/Resources/values/spine_material.xml</c>) over the
/// activity's theme. MAUI raises <c>OnCreate</c> from the framework's <c>onCreate</c>, after its splash theme has given
/// way to the main theme and before the window's content is inflated, so every view, sheet, menu and dialog the
/// activity makes reads the overlay's colours.
/// </summary>
internal static class MaterialColours
{
    private static bool _checked;

    internal static void Apply(Activity activity)
    {
        var id = activity.Resources?.GetIdentifier("Spine.ThemeOverlay.Material", "style", activity.PackageName) ?? 0;

        if (id == 0 || activity.Theme is not { } theme)
            return;

        theme.ApplyStyle(id, true);

        if (!_checked)
        {
            _checked = true;
            CheckAccent(activity);
        }
    }

    /// <summary>
    /// Says so when the Android accent and the app's accent differ: the Android one comes from <c>colorAccent</c> in
    /// <c>colors.xml</c>, the app's from its colour resources, and only the second is seen on iOS.
    /// </summary>
    private static void CheckAccent(Activity activity)
    {
        var theme = Microsoft.Maui.Controls.Application.Current?.RequestedTheme ?? AppTheme.Light;

        if (SpineTheme.GetAccent(theme) is not { } accent)
            return;

        var android = BottomSheetPageExtensions.ResolveMaterialColor(activity, "colorPrimary", Android.Graphics.Color.Transparent);

        if (android.A == 0)
            return;

        accent.ToRgba(out var r, out var g, out var b, out _);

        if (Math.Abs(android.R - r) + Math.Abs(android.G - g) + Math.Abs(android.B - b) > 6)
            Console.WriteLine($"[Spine] The Android accent (colorAccent, #{android.R:X2}{android.G:X2}{android.B:X2}) is not the app's accent (#{r:X2}{g:X2}{b:X2}): "
                + "set colorAccent in Platforms/Android/Resources/values/colors.xml (and values-night for the dark one), so switches, menus and pickers use it.");
    }
}
