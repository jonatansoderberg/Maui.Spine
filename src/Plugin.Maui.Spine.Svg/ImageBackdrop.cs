using SkiaSharp;

namespace Plugin.Maui.Spine.Svg;

/// <summary>Whether the part of an image behind something is light or dark.</summary>
public enum BackdropTone
{
    /// <summary>Dark enough that what lies over it should be light.</summary>
    Dark,

    /// <summary>Light enough that what lies over it should be dark.</summary>
    Light,
}

/// <summary>
/// The pixels of an image a view shows, to ask how light the image is behind something drawn over
/// it: a button over a photo is white where the photo is dark and black where it is light.
/// </summary>
/// <remarks>
/// Used by <c>HeroCollectionView</c> for the buttons and labels in its header, and by Spine's header
/// bar for its own buttons over a page's <c>HeaderBar.Backdrop</c>. Load it once per image source
/// and dispose it when the source changes.
/// </remarks>
public sealed class ImageBackdrop : IDisposable
{
    // A background has to get this bright before what lies over it turns dark, and this dim again
    // before it turns back. Between the two the tone it had is kept, so something that sits near the
    // boundary does not flicker while the image moves.
    private const double LightAboveLuminance = 185;
    private const double DarkBelowLuminance = 165;
    private const int SampleGrid = 6;

    private readonly SKBitmap _bitmap;

    private ImageBackdrop(SKBitmap bitmap) => _bitmap = bitmap;

    /// <summary>
    /// Reads the image a source names: a file in the app package, a stream or a URI. Returns
    /// <see langword="null"/> for a source it cannot read.
    /// </summary>
    public static async Task<ImageBackdrop?> LoadAsync(ImageSource source) =>
        await LoadBitmapAsync(source) is { } bitmap ? new ImageBackdrop(bitmap) : null;

    /// <summary>
    /// The tone of the image behind <paramref name="area"/>, a rectangle in the coordinates of
    /// <paramref name="image"/> (its own top left is 0,0). An area that reaches outside the image is
    /// read from the nearest part inside it.
    /// </summary>
    /// <param name="image">The view that shows the image; its size and <see cref="Image.Aspect"/> place the pixels.</param>
    /// <param name="area">Where the thing drawn over the image is.</param>
    /// <param name="current">The tone it has now, kept while the image is neither clearly light nor clearly dark.</param>
    public BackdropTone ToneBehind(Image image, Rect area, BackdropTone? current)
    {
        var rect = MapToBitmap(area, GetImageDrawRect(image, _bitmap), _bitmap);
        double total = 0;

        for (int row = 0; row < SampleGrid; row++)
        {
            int y = Math.Clamp(rect.Top + (row * (rect.Height - 1) / (SampleGrid - 1)), 0, _bitmap.Height - 1);

            for (int col = 0; col < SampleGrid; col++)
            {
                int x = Math.Clamp(rect.Left + (col * (rect.Width - 1) / (SampleGrid - 1)), 0, _bitmap.Width - 1);
                var p = _bitmap.GetPixel(x, y);

                total += 0.299 * p.Red + 0.587 * p.Green + 0.114 * p.Blue;
            }
        }

        double average = total / (SampleGrid * SampleGrid);

        if (average > LightAboveLuminance) return BackdropTone.Light;
        if (average < DarkBelowLuminance) return BackdropTone.Dark;
        return current ?? BackdropTone.Dark;
    }

    /// <summary>
    /// How much of <paramref name="area"/> (in the coordinates of <paramref name="image"/>) lies over
    /// the view that shows the image, from 0 to 1: something that has scrolled off the image is no
    /// longer drawn over it.
    /// </summary>
    public static double Cover(Image image, Rect area)
    {
        if (area.Width <= 0 || area.Height <= 0 || image.Width <= 0 || image.Height <= 0)
            return 0;

        var over = area.Intersect(new Rect(0, 0, image.Width, image.Height));
        return over.IsEmpty ? 0 : over.Width * over.Height / (area.Width * area.Height);
    }

    public void Dispose() => _bitmap.Dispose();

    // On Windows, MauiImage resources are deployed with a DPI qualifier inserted before
    // the extension (e.g. "spine_hero.png" -> "spine_hero.scale-100.png").
    // Try the bare name first (all other platforms), then the scale-100 variant.
    private static IEnumerable<string> FileImageCandidates(string filename)
    {
        yield return filename;
        var dot = filename.LastIndexOf('.');
        if (dot > 0)
            yield return string.Concat(filename.AsSpan(0, dot), ".scale-100", filename.AsSpan(dot));
    }

#if IOS || MACCATALYST
    private static bool IsAppleCgbiPng(byte[] bytes) =>
        bytes.Length > 16 && bytes[12] == (byte)'C' && bytes[13] == (byte)'g' && bytes[14] == (byte)'B' && bytes[15] == (byte)'I';

    private static SKBitmap? FromUIImage(string file)
    {
        using var image = UIKit.UIImage.FromBundle(file) ?? UIKit.UIImage.FromBundle(System.IO.Path.GetFileNameWithoutExtension(file));
        using var png = image?.AsPNG();
        if (png is null)
            return null;
        using var stream = png.AsStream();
        return SKBitmap.Decode(stream);
    }
#endif

    private static async Task<SKBitmap?> LoadBitmapAsync(ImageSource source)
    {
        if (source is FileImageSource file)
        {
#if ANDROID
            // MauiImage items on Android are deployed to res/drawable, not app assets.
            // FileSystem.OpenAppPackageFileAsync only reads the assets folder, so we must
            // load via the Android resource system instead.
            var context = Android.App.Application.Context;
            var resourceName = System.IO.Path.GetFileNameWithoutExtension(file.File).ToLowerInvariant();
            var resourceId = context.Resources!.GetIdentifier(resourceName, "drawable", context.PackageName);
            if (resourceId != 0)
            {
                var androidBitmap = Android.Graphics.BitmapFactory.DecodeResource(context.Resources, resourceId);
                if (androidBitmap != null)
                {
                    try
                    {
                        using var ms = new MemoryStream();
                        androidBitmap.Compress(Android.Graphics.Bitmap.CompressFormat.Png!, 100, ms);
                        ms.Seek(0, SeekOrigin.Begin);
                        return SKBitmap.Decode(ms);
                    }
                    finally
                    {
                        androidBitmap.Recycle();
                    }
                }
            }
            return null;
#else
            foreach (var candidate in FileImageCandidates(file.File))
            {
                try
                {
                    using var stream = await FileSystem.OpenAppPackageFileAsync(candidate);
                    using var copy = new MemoryStream();
                    await stream.CopyToAsync(copy);
                    var bytes = copy.ToArray();
#if IOS || MACCATALYST
                    // A Release build turns the app's PNGs into Apple's CgBI form (its first chunk is CgBI), which Skia
                    // reads as nonsense: the header's buttons over a hero took the tone of a dark picture in every
                    // Release build. UIKit reads it, and writes a plain PNG.
                    if (IsAppleCgbiPng(bytes))
                        return FromUIImage(candidate);
#endif
                    return SKBitmap.Decode(bytes);
                }
                catch (IOException) { }
            }
            return null;
#endif
        }

        if (source is UriImageSource uri)
        {
            using var http = new HttpClient();
            var stream = await http.GetStreamAsync(uri.Uri);
            return SKBitmap.Decode(stream);
        }

        if (source is StreamImageSource streamSource)
        {
            var stream = await streamSource.Stream(CancellationToken.None);
            return SKBitmap.Decode(stream);
        }

        return null;
    }

    private static Rect GetImageDrawRect(Image image, SKBitmap bitmap)
    {
        double viewW = image.Width;
        double viewH = image.Height;
        double imgW = bitmap.Width;
        double imgH = bitmap.Height;
        double viewAspect = viewW / viewH;
        double imgAspect = imgW / imgH;

        switch (image.Aspect)
        {
            case Aspect.AspectFit:
                if (imgAspect > viewAspect)
                {
                    double height = viewW / imgAspect;
                    double y = (viewH - height) / 2;
                    return new Rect(0, y, viewW, height);
                }
                else
                {
                    double width = viewH * imgAspect;
                    double x = (viewW - width) / 2;
                    return new Rect(x, 0, width, viewH);
                }

            case Aspect.AspectFill:
                if (imgAspect > viewAspect)
                {
                    double width = viewH * imgAspect;
                    double x = (viewW - width) / 2;
                    return new Rect(x, 0, width, viewH);
                }
                else
                {
                    double height = viewW / imgAspect;
                    double y = (viewH - height) / 2;
                    return new Rect(0, y, viewW, height);
                }

            default:
                return new Rect(0, 0, viewW, viewH);
        }
    }

    private static SKRectI MapToBitmap(Rect element, Rect imageRect, SKBitmap bitmap)
    {
        double scaleX = bitmap.Width / imageRect.Width;
        double scaleY = bitmap.Height / imageRect.Height;

        double x = (element.X - imageRect.X) * scaleX;
        double y = (element.Y - imageRect.Y) * scaleY;

        double w = element.Width * scaleX;
        double h = element.Height * scaleY;

        return new SKRectI(
            (int)Math.Clamp(x, 0, bitmap.Width - 1),
            (int)Math.Clamp(y, 0, bitmap.Height - 1),
            (int)Math.Clamp(x + w, 0, bitmap.Width),
            (int)Math.Clamp(y + h, 0, bitmap.Height)
        );
    }
}
