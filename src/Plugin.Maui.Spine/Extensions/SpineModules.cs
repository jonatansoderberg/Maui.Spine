using System.ComponentModel;
using System.Reflection;

namespace Plugin.Maui.Spine.Extensions;

/// <summary>
/// The builder registrations of the Spine packages an app references, run by
/// <see cref="SpineAppBuilderExtensions.UseSpine"/>.
/// </summary>
/// <remarks>
/// Filled at build time, not by scanning: each package that needs the <see cref="MauiAppBuilder"/>
/// declares a <c>&lt;SpineModule&gt;</c> item in its <c>buildTransitive</c> props, and
/// <c>Plugin.Maui.Spine.targets</c> generates a <c>[ModuleInitializer]</c> in the app that calls
/// <see cref="Add"/> once per module. See <c>docs/wiki/packages.md</c>.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class SpineModules
{
    private static readonly List<Action<MauiAppBuilder>> Registrations = [];

    /// <summary>Adds a package's registration. Called by the generated module initializer.</summary>
    public static void Add(Action<MauiAppBuilder> register) => Registrations.Add(register);

    /// <summary>
    /// The app's own assembly, where <c>UseSpine()</c> looks for pages when the app names none.
    /// <see cref="Assembly.GetEntryAssembly"/> is null on Android, so the app's module initializer says which it is.
    /// </summary>
    internal static Assembly? AppAssembly { get; private set; }

    /// <summary>Names the app's assembly. Called by the generated module initializer.</summary>
    public static void SetAppAssembly(Assembly assembly) => AppAssembly = assembly;

    internal static void Run(MauiAppBuilder builder)
    {
        foreach (var register in Registrations)
            register(builder);
    }
}
