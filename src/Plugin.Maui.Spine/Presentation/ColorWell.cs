namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// The colour well of iOS's settings (<c>UIColorWell</c>): a ring of every hue round a disc of the colour in use, drawn
/// the same on every platform. It shows a colour and takes no taps: put it in a <c>SpineRow</c>'s accessory and let the
/// row's command open <see cref="ColorPicker"/>.
/// </summary>
/// <example>
/// <code>
/// &lt;SpineRow Icon="palette.svg" Title="Colour" Command="{Binding PickColorCommand}"&gt;
///     &lt;SpineRow.Accessory&gt;
///         &lt;ColorWell SelectedColor="{Binding Colour}" /&gt;
///     &lt;/SpineRow.Accessory&gt;
/// &lt;/SpineRow&gt;
/// </code>
/// </example>
public sealed class ColorWell : GraphicsView, IDrawable
{
    /// <summary>Identifies the <see cref="SelectedColor"/> bindable property.</summary>
    public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
        nameof(SelectedColor), typeof(Color), typeof(ColorWell), null,
        propertyChanged: static (b, _, _) => ((ColorWell)b).Invalidate());

    /// <summary>The colour in the middle. <see langword="null"/> draws the ring alone.</summary>
    public Color? SelectedColor
    {
        get => (Color?)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    /// <summary>A 30-point well, centred vertically, that lets taps through to the row it is in.</summary>
    public ColorWell()
    {
        Drawable = this;
        WidthRequest = HeightRequest = 30;
        VerticalOptions = LayoutOptions.Center;
        InputTransparent = true;
    }

    void IDrawable.Draw(ICanvas canvas, RectF rect)
    {
        const float ring = 3f, gap = 2f;
        // MAUI has no sweep gradient: the ring is short arcs, red at the top and round clockwise as UIColorWell has it.
        const int steps = 90;
        var size = Math.Min(rect.Width, rect.Height);
        var centre = rect.Center;
        var radius = size / 2 - ring / 2;

        canvas.StrokeSize = ring;
        canvas.StrokeLineCap = LineCap.Butt;
        for (var i = 0; i < steps; i++)
        {
            canvas.StrokeColor = Color.FromHsla(i / (float)steps, 0.85, 0.55);
            var start = 90f - i * 360f / steps;
            // A degree of overlap each way, so no hairline gaps show between the arcs.
            canvas.DrawArc(centre.X - radius, centre.Y - radius, 2 * radius, 2 * radius, start + 1f, start - 360f / steps - 1f, true, false);
        }

        if (SelectedColor is not { } color)
            return;

        canvas.FillColor = color;
        canvas.FillCircle(centre, size / 2 - ring - gap);
    }
}
