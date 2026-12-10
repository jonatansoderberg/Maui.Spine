using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Svg;

namespace Plugin.Maui.Spine.Settings;

/// <summary>Registers the settings package.</summary>
public static class SpineSettingsExtensions
{
    /// <summary>
    /// Registers the About sheet for navigation, and the package's icons and text. <c>UseSpine()</c> calls it for an
    /// app that references the package, so an app calls it only to set options, after <c>UseSpine()</c>.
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

        // UseSpine() has registered the package already: a call of the app's own only sets the options.
        if (services.FirstOrDefault(static d => d.ServiceType == typeof(SpineSettingsOptions))?.ImplementationInstance is SpineSettingsOptions registered)
        {
            configure?.Invoke(registered);
            return builder;
        }

        var spine = services.FirstOrDefault(static d => d.ServiceType == typeof(SpineOptions))?.ImplementationInstance as SpineOptions
            ?? throw new InvalidOperationException("Spine settings: call UseSpineSettings after UseSpine(), so the About sheet can be registered.");

        var options = new SpineSettingsOptions();
        configure?.Invoke(options);
        services.AddSingleton(options);

        SettingsStrings.EnsureRegistered();
        var assembly = typeof(AboutSheet).Assembly;
        spine.AddAssembly(assembly);
        services.AddTransient<AboutSheet>();
        services.AddTransient<AboutSheetViewModel>();
        builder.UseEmbeddedSvgImages(assembly);
        return builder;
    }
}
