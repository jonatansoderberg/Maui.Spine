namespace Plugin.Maui.Spine.Scanner;

/// <summary>Registers <c>Plugin.Maui.Spine.Scanner.Core</c> with a <see cref="MauiAppBuilder"/>.</summary>
public static class ScannerViewExtensions
{
    /// <summary>
    /// Registers <see cref="BarcodeScannerView"/>'s camera handlers. <c>UseSpine()</c> and
    /// <c>UseSpineScanner()</c> call it; call it yourself in an app without the main package.
    /// Calling it more than once is harmless.
    /// </summary>
    /// <example>
    /// <code>
    /// builder.UseMauiApp&lt;App&gt;().UseSpineScannerView();
    /// </code>
    /// </example>
    public static MauiAppBuilder UseSpineScannerView(this MauiAppBuilder builder)
    {
        if (builder.Services.Any(static s => s.ServiceType == typeof(Registered)))
            return builder;
        builder.Services.AddSingleton<Registered>();

#if IOS || MACCATALYST || ANDROID
        builder.ConfigureMauiHandlers(static handlers => handlers.AddHandler<BarcodeScannerView, BarcodeScannerViewHandler>());
#endif

        ScannerStrings.EnsureRegistered();
        return builder;
    }

    private sealed class Registered;
}
