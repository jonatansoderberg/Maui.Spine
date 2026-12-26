using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// A label whose text finds room for itself: at its full size when there is room, then a little smaller, then on the
/// lines <see cref="Label.MaxLines"/> allows, and cut off with an ellipsis only when nothing else is left.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Label.FontSize"/> is the size it has when there is room, and stays what the app set: only what is drawn
/// changes. The user's own text size counts, as on any label.
/// </para>
/// <para>
/// One line unless <see cref="Label.MaxLines"/> says otherwise. The text is measured in the room the layout offers, so
/// a label in an <c>Auto</c> column, which is offered all the room there is, has nothing to fit into: give it a star
/// column or a width. In a row of a fixed height the lines are kept to that height too.
/// </para>
/// <para>iOS, Mac Catalyst and Android. On Windows it is a label that ends in an ellipsis.</para>
/// </remarks>
/// <example>
/// <code>
/// &lt;Grid ColumnDefinitions="*,Auto"&gt;
///     &lt;FitLabel Text="{Binding Course}" FontSize="20" MaxLines="2" /&gt;
///     &lt;FitLabel Grid.Column="1" Text="{Binding Time}" WidthRequest="64" IsAlwaysWhole="True" /&gt;
/// &lt;/Grid&gt;
/// </code>
/// </example>
public sealed partial class FitLabel : Label
{
    /// <summary>Bindable property for <see cref="MinimumFontSize"/>.</summary>
    public static readonly BindableProperty MinimumFontSizeProperty = BindableProperty.Create(
        nameof(MinimumFontSize), typeof(double), typeof(FitLabel), 0d, propertyChanged: Refit);

    /// <summary>Bindable property for <see cref="IsAlwaysWhole"/>.</summary>
    public static readonly BindableProperty IsAlwaysWholeProperty = BindableProperty.Create(
        nameof(IsAlwaysWhole), typeof(bool), typeof(FitLabel), false, propertyChanged: Refit);

    /// <summary>Creates the label, on one line that ends in an ellipsis.</summary>
    public FitLabel()
    {
        MaxLines = 1;
        LineBreakMode = LineBreakMode.TailTruncation;
    }

    /// <summary>Whether the text is fitted here: iOS, Mac Catalyst and Android.</summary>
    public static bool IsSupported =>
#if ANDROID || IOS || MACCATALYST
        true;
#else
        false;
#endif

    /// <summary>
    /// The smallest the text gets before it takes another line or is cut. 0 (the default) is a little over three
    /// quarters of <see cref="Label.FontSize"/>, and never below 11: the rows of a list still look like one list.
    /// </summary>
    public double MinimumFontSize
    {
        get => (double)GetValue(MinimumFontSizeProperty);
        set => SetValue(MinimumFontSizeProperty, value);
    }

    /// <summary>
    /// For a time, a number or a price: it is never cut and never broken, and gets as small as it has to.
    /// <see cref="MinimumFontSize"/> and <see cref="Label.MaxLines"/> do not count then.
    /// </summary>
    public bool IsAlwaysWhole
    {
        get => (bool)GetValue(IsAlwaysWholeProperty);
        set => SetValue(IsAlwaysWholeProperty, value);
    }

    static void Refit(BindableObject bindable, object? oldValue, object? newValue) => ((FitLabel)bindable).InvalidateMeasure();

    /// <inheritdoc/>
    protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
    {
        ShowFitted(new Size(
            widthConstraint - Margin.HorizontalThickness - Padding.HorizontalThickness,
            heightConstraint - Margin.VerticalThickness - Padding.VerticalThickness));
        return base.MeasureOverride(widthConstraint, heightConstraint);
    }

    /// <summary>Puts the size and the lines that fit in <paramref name="room"/> on the platform's label.</summary>
    partial void ShowFitted(Size room);

    /// <summary>What to do with this label's text, from its properties and the platform's measurements.</summary>
    TextFit FitIn(string text, Size room, double full, double lineHeight, Func<string, double> width) => TextFit.Find(
        text,
        room.Width,
        room.Height,
        full,
        // The app's size is in the design's points, the full one in the user's text size: the smallest follows it.
        MinimumFontSize > 0 && FontSize > 0 ? MinimumFontSize * full / FontSize : Math.Max(TextFit.SmallestSize, full * TextFit.SmallestPart),
        lineHeight,
        MaxLines,
        IsAlwaysWhole,
        width);
}
