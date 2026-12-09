namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// Where something drawn over an image is, in the image's own coordinates. No MAUI types beyond plain
/// numbers, so the tests can run it.
/// </summary>
internal static class BackdropArea
{
    /// <summary>
    /// <paramref name="over"/>, a frame in the window, as a rectangle in the coordinates of an image whose
    /// top left corner is at <paramref name="imageX"/>, <paramref name="imageY"/> in the window and which is
    /// drawn <paramref name="scaleX"/> by <paramref name="scaleY"/> times its laid out size.
    /// </summary>
    /// <remarks>
    /// A platform reports where a scaled image's corner is on screen, but the image's width and height,
    /// which place its pixels, stay those of its layout: a page that stretches its hero photo when it is
    /// pulled past its top (a transform, so nothing is laid out again) had the buttons at the photo's far
    /// edge counted as outside it. An image scaled to nothing gets an empty rectangle, which covers nothing.
    /// </remarks>
    public static (double X, double Y, double Width, double Height) InImage(
        (double X, double Y, double Width, double Height) over, double imageX, double imageY, double scaleX, double scaleY)
    {
        if (scaleX <= 0 || scaleY <= 0)
            return default;

        return ((over.X - imageX) / scaleX, (over.Y - imageY) / scaleY, over.Width / scaleX, over.Height / scaleY);
    }
}
