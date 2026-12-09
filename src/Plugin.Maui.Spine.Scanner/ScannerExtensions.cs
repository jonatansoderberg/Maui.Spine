using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Svg;

namespace Plugin.Maui.Spine.Scanner;

public static class ScannerExtensions
{
    /// <summary>
    /// Registers <see cref="BarcodeScannerView"/>'s camera handlers, the ready-made <see cref="BarcodeScannerPage"/>
    /// and <see cref="IBarcodeScanner"/>. <c>UseSpine()</c> calls it for an app that references this package. An
    /// app without the main package references <c>Plugin.Maui.Spine.Scanner.Core</c> and calls
    /// <see cref="ScannerViewExtensions.UseSpineScannerView"/>. Calling it more than once is harmless.
    /// </summary>
    public static MauiAppBuilder UseSpineScanner(this MauiAppBuilder builder)
    {
        if (builder.Services.Any(static s => s.ServiceType == typeof(Registered)))
            return builder;
        builder.Services.AddSingleton<Registered>();

        builder.UseSpineScannerView();

        // The page lives in this package: Spine has already scanned the app's assemblies by now, but its
        // navigation registry is built on first use, so adding the assembly here is still in time
        var assembly = typeof(ScannerExtensions).Assembly;
        if (builder.Services.FirstOrDefault(static s => s.ServiceType == typeof(SpineOptions))?.ImplementationInstance is SpineOptions options
            && !options.Assemblies.Contains(assembly))
        {
            options.AddAssembly(assembly);
            builder.Services.AddTransient<BarcodeScannerPage>();
            builder.Services.AddTransient<BarcodeScannerPageViewModel>();
            builder.Services.AddSingleton<IBarcodeScanner, BarcodeScanner>();
        }
        builder.UseEmbeddedSvgImages(assembly);
        return builder;
    }

    private sealed class Registered;
}
