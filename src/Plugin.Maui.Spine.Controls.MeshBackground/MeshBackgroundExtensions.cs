using SkiaSharp.Views.Maui.Controls.Hosting;

namespace Plugin.Maui.Spine.Controls;

public static class MeshBackgroundExtensions
{
    /// <summary>
    /// Registers the SkiaSharp renderers required by <see cref="MeshBackground"/>. <c>UseSpine()</c>
    /// calls it for an app that references this package; an app without Spine calls it itself.
    /// Calling it more than once is harmless.
    /// </summary>
    public static MauiAppBuilder UseSpineMeshBackground(this MauiAppBuilder builder)
    {
        if (builder.Services.Any(static d => d.ServiceType == typeof(Registered)))
            return builder;

        builder.Services.AddSingleton(new Registered());
        builder.UseSkiaSharp();
        return builder;
    }

    /// <summary>The old name of <c>UseSpineMeshBackground</c>.</summary>
    [Obsolete("Renamed UseSpineMeshBackground. The old name is removed in a later release.")]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public static MauiAppBuilder UseMeshBackground(this MauiAppBuilder builder) => builder.UseSpineMeshBackground();

    private sealed class Registered;
}
