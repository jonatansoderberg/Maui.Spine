using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Svg;

namespace Plugin.Maui.Spine.Settings;

/// <summary>Registers the settings package.</summary>
public static class SpineSettingsExtensions
{
    /// <summary>
    /// Registers the About sheet for navigation, and the package's icons and text. <c>UseSpine()</c> calls it for an
    /// app that references the package, so an app calls it only to set options, before or after <c>UseSpine()</c>.
    /// The rows (<see cref="ThemeRow"/>, <see cref="LanguageRow"/>) and the <see cref="AboutSection"/> go on the
    /// app's settings page.
    /// </summary>
    /// <example>
    /// <code>
    /// builder.UseSpine().UseSpineSettings(options => options.AppName = "My App");
    /// </code>
    /// </example>
    public static MauiAppBuilder UseSpineSettings(this MauiAppBuilder builder, Action<SpineSettingsOptions>? configure = null)
    {
        var services = builder.Services;

        if (services.FirstOrDefault(static d => d.ServiceType == typeof(SpineSettingsOptions))?.ImplementationInstance is not SpineSettingsOptions options)
        {
            options = new SpineSettingsOptions();
            services.AddSingleton(options);
            SettingsStrings.EnsureRegistered();
        }
        configure?.Invoke(options);

        // Tried on every call: an app that calls this before UseSpine() has no Spine options yet.
        var assembly = typeof(AboutSheet).Assembly;
        builder.AddSpinePages(assembly, static services =>
        {
            services.AddTransient<AboutSheet>();
            services.AddTransient<AboutSheetViewModel>();
        });
        return builder.UseSpineEmbeddedSvgImages(assembly);
    }
}
