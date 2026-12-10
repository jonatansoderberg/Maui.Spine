using System.ComponentModel;
using System.Reflection;

namespace Plugin.Maui.Spine.Core;

/// <summary>For a Spine package that has pages of its own.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class SpinePackagePages
{
    /// <summary>
    /// Adds a package's assembly to the ones Spine reads pages from and runs <paramref name="register"/> for the
    /// pages' services, once. Before <c>UseSpine()</c> there is nothing to add them to: it does nothing then and
    /// returns <see langword="false"/>, and the package's <c>SpineModule</c> registration, which <c>UseSpine()</c>
    /// runs, calls it again. That is what lets a package's <c>UseSpineX()</c> come before or after <c>UseSpine()</c>.
    /// </summary>
    /// <param name="builder">The app's builder.</param>
    /// <param name="assembly">The package's assembly, with its pages.</param>
    /// <param name="register">Registers the pages, their view models and what only they need.</param>
    /// <returns>Whether this call added them.</returns>
    public static bool AddSpinePages(this MauiAppBuilder builder, Assembly assembly, Action<IServiceCollection> register)
    {
        // The navigation registry is built on first use, so an assembly added after UseSpine() scanned is still in time.
        if (builder.Services.FirstOrDefault(static d => d.ServiceType == typeof(SpineOptions) && !d.IsKeyedService)?.ImplementationInstance is not SpineOptions spine
            || spine.Assemblies.Contains(assembly))
            return false;

        spine.AddAssembly(assembly);
        register(builder.Services);
        return true;
    }
}
