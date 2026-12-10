using AsyncAwaitBestPractices;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Presentation;
using Plugin.Maui.Spine.Services;
using Plugin.Maui.Spine.Svg;
using System.Reflection;

namespace Plugin.Maui.Spine.Extensions;

/// <summary>
/// Extension methods that register Spine with the MAUI application builder.
/// </summary>
public static partial class SpineExtensions
{
    private const string BottomSheetRegionKey = "BottomSheet";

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
    public static MauiAppBuilder UseSpine(this MauiAppBuilder builder, Action<SpineOptions>? configure = null)
    {
        // A second call would register every service twice. Its options cannot join the first call's either: that
        // call has read them already (platform setup, page discovery, shortcuts, strings).
        if (builder.Services.Any(static d => d.ServiceType == typeof(SpineOptions) && !d.IsKeyedService))
        {
            Console.WriteLine(configure is null
                ? "[Spine] UseSpine() is called twice. The second call is ignored."
                : "[Spine] UseSpine() is called twice. The second call and its options are ignored: set them in the first call.");
            return builder;
        }

        var options = new SpineOptions();
        configure?.Invoke(options);
        Haptics.Options = options;

        ConfigurePlatform(builder, options);
        ConfigureHandlers(builder);

        var services = builder.Services;

        // register configured options so other services can consume defaults
        services.AddSingleton(options);

        services.AddSingleton<NavigationRegistry>();
        services.AddSingleton<ISpineTransitions, DefaultSpineTransitions>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<SpineReadiness>();
        services.AddSingleton<LinkService>();
        services.AddSingleton<Plugin.Maui.Spine.Common.ISpineLinks>(static sp => sp.GetRequiredService<LinkService>());
        LinkService.ConfigurePlatform(builder);
        services.AddSingleton<GuardRunner>();
        CommandGuards.Runner = static () => IPlatformApplication.Current?.Services.GetService<GuardRunner>();
        services.AddSingleton<ISystemInsetsProvider, SystemInsetsProvider>();
        services.AddSingleton<SpineHostProvider>();
        services.AddSingleton<TabBadgeService>();
        services.AddSingleton<ITabBadgeService>(sp => sp.GetRequiredService<TabBadgeService>());
        services.AddSingleton<ThemeService>();
        services.AddSingleton<Plugin.Maui.Spine.Common.ISpineStrings>(Plugin.Maui.Spine.Common.SpineStrings.Current);
        services.AddSingleton<IThemeService>(sp => sp.GetRequiredService<ThemeService>());

        services.AddTransient<NavigationRegionViewModel>();

        // Root region must have its own VM and explicit Region presentation
        services.AddSingleton<NavigationRegion>(sp =>
        {
            var viewModel = sp.GetRequiredService<NavigationRegionViewModel>();
            var transitions = sp.GetRequiredService<ISpineTransitions>();
            var insetsProvider = sp.GetRequiredService<ISystemInsetsProvider>();
            return new NavigationRegion(viewModel, NavigationPresentation.RegionPresentation, transitions, insetsProvider);
        });

        services.AddKeyedSingleton<NavigationRegion>(BottomSheetRegionKey, static (sp, _) =>
        {
            var viewModel = sp.GetRequiredService<NavigationRegionViewModel>();
            var transitions = sp.GetRequiredService<ISpineTransitions>();
            var insetsProvider = sp.GetRequiredService<ISystemInsetsProvider>();
            return new NavigationRegion(viewModel, NavigationPresentation.SheetPresentation, transitions, insetsProvider);
        });

        services.AddSingleton<SpineHostPage>(sp =>
        {
            var registry = sp.GetRequiredService<NavigationRegistry>();
            var rootRegion = sp.GetRequiredService<NavigationRegion>();
            var bottomSheetRegion = sp.GetRequiredKeyedService<NavigationRegion>(BottomSheetRegionKey);
            var hostProvider = sp.GetRequiredService<SpineHostProvider>();

            var page = new SpineHostPage(registry, rootRegion, bottomSheetRegion, hostProvider)
            {
                AppTitle = options.AppTitle,
                BottomSheetBackdrop = options.Windows.BottomSheetBackdrop
            };

            return page;
        });

        services.AddSingleton<SpineTabbedHostPage>(sp =>
        {
            var page = new SpineTabbedHostPage(
                sp.GetRequiredService<NavigationRegistry>(),
                sp.GetRequiredService<SpineOptions>(),
                sp.GetRequiredService<ISpineTransitions>(),
                sp.GetRequiredService<ISystemInsetsProvider>(),
                sp.GetRequiredKeyedService<NavigationRegion>(BottomSheetRegionKey),
                sp.GetRequiredService<SpineHostProvider>(),
                sp.GetRequiredService<TabBadgeService>(),
                sp.GetRequiredService<IThemeService>(),
                sp.GetRequiredService<Plugin.Maui.Spine.Svg.ResourceNameCache>(),
                sp.GetRequiredService<GuardRunner>(),
                sp)
            {
                AppTitle = options.AppTitle,
                BottomSheetBackdrop = options.Windows.BottomSheetBackdrop
            };

            return page;
        });

        // The window root: the tab host when [NavigableTab] pages were discovered, otherwise the
        // plain single-region host. SpineHostProvider allows runtime swaps (logout → login).
        services.AddSingleton<ISpineHost>(sp =>
        {
            var hostProvider = sp.GetRequiredService<SpineHostProvider>();
            if (hostProvider.Current is not null)
                return hostProvider.Current;

            var registry = sp.GetRequiredService<NavigationRegistry>();
            ISpineHost host = registry.Tabs.Count > 0
                ? sp.GetRequiredService<SpineTabbedHostPage>()
                : sp.GetRequiredService<SpineHostPage>();

            hostProvider.SetCurrent(host);
            return host;
        });

        // The app's own assembly first, named by its generated module initializer; the entry assembly
        // (null on Android) only for an app built without Spine's targets.
        if (SpineModules.AppAssembly is { } appAssembly)
        {
            if (!options.Assemblies.Contains(appAssembly))
                options.Assemblies.Insert(0, appAssembly);
        }
        else if (options.Assemblies.Count == 0 && Assembly.GetEntryAssembly() is { } entryAssembly)
        {
            options.Assemblies.Add(entryAssembly);
        }

        if (options.DiscoverNavigables)
            RegisterNavigables(services, options.Assemblies);

        RegisterShortcuts(builder, options);
        RegisterSearch(builder);

        // Initialize SVG resource cache with the app's assemblies — fixes both
        // SvgImageSource.Svg="..." in XAML and ISvgIconService.FromEmbeddedSvg("...").
        // Spine's own assembly carries the header bar's back and close glyphs.
        builder.UseSpineEmbeddedSvgImages([.. options.Assemblies, typeof(SpineOptions).Assembly]);
        StringsSetup.AddProviders(options);

        // Register ISvgIconService (no-op if already registered via an explicit UseSpineSvgIcon() call).
        builder.UseSpineSvgIcon();

        // Last, so a package's registration finds navigation, SVG and strings in place.
        SpineModules.Run(builder);

        return builder;
    }

static partial void ConfigurePlatform(MauiAppBuilder builder, SpineOptions options);
    static partial void ConfigureHandlers(MauiAppBuilder builder);

private static void RegisterShortcuts(MauiAppBuilder builder, SpineOptions options)
    {
        var config = options.Shortcuts;
        if (config.HandlerType is null || config.Items.Count == 0)
            return;

        var services = builder.Services;

        // Register the concrete handler type so it can be injected directly by the app
        services.AddSingleton(config.HandlerType);
        // Also expose it as IShortcutHandler for Spine's internal resolution
        services.AddSingleton(typeof(IShortcutHandler),
            sp => sp.GetRequiredService(config.HandlerType));

        builder.ConfigureEssentials(essentials =>
        {
            foreach (var shortcut in config.Items)
                essentials.AddAppAction(new AppAction(shortcut.Id, shortcut.Title, shortcut.Subtitle, ShortcutIcons.ForAppAction(shortcut)));

            essentials.OnAppAction(async appAction =>
            {
                if (IPlatformApplication.Current?.Services.GetService(typeof(IShortcutHandler)) is IShortcutHandler handler)
                    await handler.InvokeAsync(appAction.Id);
            });
        });

        // After MAUI's own initializer, which hands the shortcuts to the platform.
        services.AddSingleton<IMauiInitializeService>(new ShortcutIcons.Initializer(config.Items));
    }

    private static void RegisterSearch(MauiAppBuilder builder)
    {
        builder.Services.AddSingleton<SearchIndex>();
        builder.Services.AddSingleton<ISearchIndex>(sp => sp.GetRequiredService<SearchIndex>());
        // After the shortcuts' initializer: on Android, MAUI's app actions replace every dynamic shortcut, the search ones too.
        builder.Services.AddSingleton<IMauiInitializeService>(new SearchIndex.Initializer());
        SearchIndex.ConfigurePlatform(builder);
    }

    private static void RegisterNavigables(IServiceCollection services, IEnumerable<Assembly> assemblies)
    {
        foreach (var assembly in assemblies)
        {
            foreach (var type in assembly.GetTypes())
            {
                if (!type.IsClass || type.IsAbstract)
                    continue;

                if (type.BaseType is not { IsGenericType: true } baseType)
                    continue;

                if (baseType.GetGenericTypeDefinition() != typeof(SpinePage<>))
                    continue;

                if (type.GetCustomAttribute<NavigableAttribute>() is not { } navigable)
                    continue;

                var viewModelType = baseType.GetGenericArguments()[0];
                var lifetime = navigable.Lifetime;

                services.Add(new ServiceDescriptor(type, type, lifetime));
                services.Add(new ServiceDescriptor(viewModelType, viewModelType, lifetime));
            }
        }
    }
}