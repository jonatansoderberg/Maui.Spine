using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Svg;

namespace Plugin.Maui.Spine.Scanner;

public static class ScannerExtensions
{
    /// <summary>
    /// Registers <see cref="BarcodeScannerView"/>'s camera handlers, the ready-made <see cref="BarcodeScannerPage"/>
    /// and <see cref="IBarcodeScanner"/>. <c>UseSpine()</c> calls it for an app that references this package. An
    /// app without the main package references <c>Plugin.Maui.Spine.Scanner.Core</c> and calls
    /// <see cref="ScannerViewExtensions.UseSpineScannerView"/>. It works before or after <c>UseSpine()</c>, and
    /// calling it more than once is harmless.
    /// </summary>
    public static MauiAppBuilder UseSpineScanner(this MauiAppBuilder builder)
    {
        builder.UseSpineScannerView();

        var assembly = typeof(ScannerExtensions).Assembly;
        builder.AddSpinePages(assembly, static services =>
        {
            services.AddTransient<BarcodeScannerPage>();
            services.AddTransient<BarcodeScannerPageViewModel>();
            services.AddSingleton<IBarcodeScanner, BarcodeScanner>();
        });
        builder.UseSpineEmbeddedSvgImages(assembly);
        return builder;
    }
}
