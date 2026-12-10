using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;

namespace Plugin.Maui.Spine;

/// <summary>
/// Registers Spine with the MAUI application builder. The package adds this class to the app's global usings,
/// so <c>builder.UseSpine()</c> needs no <c>using</c> (<c>SpineGlobalUsings=false</c> in the project file turns that off).
/// </summary>
public static class SpineAppBuilderExtensions
{
    /// <summary>
    /// Registers the Spine navigation framework with the MAUI application.
    /// Call this from <c>MauiProgram.cs</c> before <c>builder.Build()</c>.
    /// It also registers every other Spine package the app references (see <see cref="SpineModules"/>);
    /// a package's own <c>UseSpineXxx</c> call is needed only to change its options, before or after this one.
    /// Call it once: a second call is ignored, with a line in the console.
    /// </summary>
    /// <param name="builder">The <see cref="MauiAppBuilder"/> to configure.</param>
    /// <param name="configure">
    /// Optional delegate to customise <see cref="SpineOptions"/> (assemblies, defaults, platform settings, shortcuts).
    /// </param>
    /// <returns>The same <paramref name="builder"/> for fluent chaining.</returns>
    /// <example>
    /// <code>
    /// builder.UseSpine(options =>
    /// {
    ///     options.Windows.InitialWidth = 900;
    /// });
    /// </code>
    /// </example>
    public static MauiAppBuilder UseSpine(this MauiAppBuilder builder, Action<SpineOptions>? configure = null) =>
        SpineExtensions.Register(builder, configure);
}
