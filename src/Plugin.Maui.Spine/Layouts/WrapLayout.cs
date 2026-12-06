using Microsoft.Maui.Layouts;

namespace Plugin.Maui.Spine.Layouts;

/// <summary>
/// Children at their own size, side by side, onto a new line when the next one does not fit: colour swatches, tags,
/// chips. Measures with the width it is given and is as tall as its lines, also inside a <c>SpineSection</c> or a
/// <c>VerticalStackLayout</c>, where a wrapping <c>FlexLayout</c> measures taller than its lines and leaves an empty band
/// under them. Works with <c>BindableLayout.ItemsSource</c>.
/// </summary>
public sealed class WrapLayout : Layout, ILayoutManager
{
    /// <summary>Identifies the <see cref="HorizontalSpacing"/> bindable property.</summary>
    public static readonly BindableProperty HorizontalSpacingProperty = BindableProperty.Create(
        nameof(HorizontalSpacing), typeof(double), typeof(WrapLayout), 0.0,
        propertyChanged: (b, _, _) => ((WrapLayout)b).InvalidateMeasure());

    /// <summary>Identifies the <see cref="VerticalSpacing"/> bindable property.</summary>
    public static readonly BindableProperty VerticalSpacingProperty = BindableProperty.Create(
        nameof(VerticalSpacing), typeof(double), typeof(WrapLayout), 0.0,
        propertyChanged: (b, _, _) => ((WrapLayout)b).InvalidateMeasure());

    /// <summary>The gap between two children on a line. 0 by default.</summary>
    public double HorizontalSpacing { get => (double)GetValue(HorizontalSpacingProperty); set => SetValue(HorizontalSpacingProperty, value); }

    /// <summary>The gap between two lines. 0 by default.</summary>
    public double VerticalSpacing { get => (double)GetValue(VerticalSpacingProperty); set => SetValue(VerticalSpacingProperty, value); }

    /// <inheritdoc/>
    protected override ILayoutManager CreateLayoutManager() => this;

    Size ILayoutManager.Measure(double widthConstraint, double heightConstraint)
    {
        foreach (var child in this)
        {
            if (child.Visibility != Visibility.Collapsed)
                child.Measure(double.PositiveInfinity, double.PositiveInfinity);
        }

        var width = double.IsInfinity(widthConstraint) ? double.PositiveInfinity : widthConstraint - Padding.HorizontalThickness;
        var (widest, height) = Lines(width, static (_, _) => { });
        return new Size(
            double.IsInfinity(widthConstraint) ? widest + Padding.HorizontalThickness : widthConstraint,
            height + Padding.VerticalThickness);
    }

    Size ILayoutManager.ArrangeChildren(Rect bounds)
    {
        var left = bounds.Left + Padding.Left;
        var top = bounds.Top + Padding.Top;
        Lines(bounds.Width - Padding.HorizontalThickness, (child, frame) => child.Arrange(frame.Offset(left, top)));
        return bounds.Size;
    }

    // Lays the measured children out in lines no wider than width; gives each its frame and returns the widest line and
    // the height of them all.
    (double Widest, double Height) Lines(double width, Action<IView, Rect> place)
    {
        double x = 0, y = 0, lineHeight = 0, widest = 0;
        var any = false;

        foreach (var child in this)
        {
            if (child.Visibility == Visibility.Collapsed)
                continue;

            var size = child.DesiredSize;
            if (x > 0 && x + size.Width > width)
            {
                y += lineHeight + VerticalSpacing;
                x = lineHeight = 0;
            }

            place(child, new Rect(x, y, size.Width, size.Height));
            widest = Math.Max(widest, x + size.Width);
            x += size.Width + HorizontalSpacing;
            lineHeight = Math.Max(lineHeight, size.Height);
            any = true;
        }

        return (widest, any ? y + lineHeight : 0);
    }
}
