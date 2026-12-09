using Plugin.Maui.Spine.Presentation;
using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

/// <summary>Where a header button is over a page's backdrop image, also while the image is drawn scaled.</summary>
public class BackdropAreaTests
{
    // An iPhone's width, a hero's height, and the trailing header button.
    const double ImageWidth = 402;
    const double ImageHeight = 320;
    static readonly (double X, double Y, double Width, double Height) Button = (342, 62, 44, 44);

    [Fact]
    public void An_unscaled_image_gives_the_frame_from_its_corner()
    {
        var area = BackdropArea.InImage(Button, imageX: 0, imageY: -20, scaleX: 1, scaleY: 1);

        Assert.Equal((342, 82, 44, 44), area);
    }

    [Fact]
    public void A_button_over_a_stretched_image_is_inside_it()
    {
        // The page is pulled 80 points past its top and the photo grows by as much from its bottom edge:
        // 1.25 times its size, its top at the window's top and a quarter of the extra width off each side.
        const double scale = (ImageHeight + 80) / ImageHeight;
        var imageX = -ImageWidth * (scale - 1) / 2;

        var area = BackdropArea.InImage(Button, imageX, imageY: 0, scale, scale);

        Assert.True(area.X >= 0 && area.X + area.Width <= ImageWidth);
        Assert.True(area.Y >= 0 && area.Y + area.Height <= ImageHeight);

        // Taken from the corner alone, as before, most of the button was off the image's right edge.
        Assert.True(Button.X - imageX + Button.Width / 2 > ImageWidth);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1.25, 1.25)]
    [InlineData(1, 1.4)]
    [InlineData(0.8, 0.8)]
    public void The_same_part_of_the_image_is_found_at_any_scale(double scaleX, double scaleY)
    {
        // What is drawn over the image's part at 300,50 moves and grows with the image.
        const double imageX = -37, imageY = 12;
        var over = (imageX + 300 * scaleX, imageY + 50 * scaleY, 40 * scaleX, 40 * scaleY);

        var area = BackdropArea.InImage(over, imageX, imageY, scaleX, scaleY);

        Assert.Equal(300, area.X, 6);
        Assert.Equal(50, area.Y, 6);
        Assert.Equal(40, area.Width, 6);
        Assert.Equal(40, area.Height, 6);
    }

    [Fact]
    public void An_image_scaled_to_nothing_is_under_nothing()
    {
        Assert.Equal(default, BackdropArea.InImage(Button, 0, 0, scaleX: 0, scaleY: 1));
    }
}
