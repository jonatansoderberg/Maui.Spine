#if IOS || MACCATALYST
using Microsoft.Maui.Platform;
using UIKit;
#endif

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// The system's own colour picker, where there is one: <c>UIColorPickerViewController</c> on iOS and Mac Catalyst
/// (grid, spectrum and sliders). Android and Windows have none; there <see cref="IsSupported"/> is
/// <see langword="false"/> and an app offers its own choice of colours.
/// </summary>
/// <example>
/// <code>
/// var picked = await ColorPicker.PickAsync(Colour, "Colour", changing: c =&gt; Preview = c);
/// if (picked is not null)
///     Colour = picked;
/// </code>
/// </example>
public static class ColorPicker
{
    /// <summary>Whether the platform has a colour picker: iOS and Mac Catalyst.</summary>
    public static bool IsSupported =>
#if IOS || MACCATALYST
        true;
#else
        false;
#endif

    /// <summary>
    /// Shows the picker with <paramref name="color"/> chosen (white when <see langword="null"/>), over the page on top.
    /// <paramref name="changing"/> follows each change while it is open, for a preview.
    /// </summary>
    /// <param name="color">The colour chosen when the picker opens.</param>
    /// <param name="title">The picker's title.</param>
    /// <param name="changing">Called with each colour picked while the picker is open.</param>
    /// <param name="supportsAlpha">Whether the picker offers opacity. Off by default.</param>
    /// <returns>
    /// The colour chosen when the picker is closed, or <see langword="null"/> when it is the one it opened with, or
    /// where there is no picker.
    /// </returns>
    public static Task<Color?> PickAsync(Color? color, string? title = null, Action<Color>? changing = null, bool supportsAlpha = false)
    {
#if IOS || MACCATALYST
        if (Microsoft.Maui.ApplicationModel.Platform.GetCurrentUIViewController() is not { } top)
            return Task.FromResult<Color?>(null);

        var start = color ?? Colors.White;
        var chosen = start;
        var done = new TaskCompletionSource<Color?>();
        var picker = new UIColorPickerViewController
        {
            SupportsAlpha = supportsAlpha,
            Title = title,
            SelectedColor = start.ToPlatform(),
        };
        picker.Delegate = new PickerDelegate(
            picked =>
            {
                chosen = picked;
                changing?.Invoke(picked);
            },
            () => done.TrySetResult(Same(chosen, start) ? null : chosen));
        top.PresentViewController(picker, true, null);
        return done.Task;
#else
        return Task.FromResult<Color?>(null);
#endif
    }

    // The picker gives back components that differ in the last bits from the colour it was given.
    static bool Same(Color a, Color b) => a.ToArgbHex(includeAlpha: true) == b.ToArgbHex(includeAlpha: true);

#if IOS || MACCATALYST
    sealed class PickerDelegate(Action<Color> changed, Action finished) : UIColorPickerViewControllerDelegate
    {
        public override void DidSelectColor(UIColorPickerViewController viewController, UIColor color, bool continuously)
        {
            // Wide-gamut colours come back outside 0–1.
            color.GetRGBA(out var r, out var g, out var b, out var a);
            static float C(nfloat v) => (float)Math.Clamp((double)v, 0, 1);
            changed(new Color(C(r), C(g), C(b), C(a)));
        }

        public override void DidFinish(UIColorPickerViewController viewController) => finished();
    }
#endif
}
