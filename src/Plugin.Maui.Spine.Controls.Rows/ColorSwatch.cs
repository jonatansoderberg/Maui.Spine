namespace Plugin.Maui.Spine.Controls;

/// <summary>
/// One disc of a <see cref="ColorSwatches"/>: a colour, the colour it has in dark mode when that differs, and the
/// name a screen reader and a pointer's tooltip give it.
/// </summary>
/// <remarks>
/// The properties are bindable and the control follows them, so a view model that renames its swatches when the
/// language changes keeps the same list. Derive from it to carry what the app chooses with the colour.
/// </remarks>
public class ColorSwatch : BindableObject
{
    /// <summary>Identifies the <see cref="Color"/> bindable property.</summary>
    public static readonly BindableProperty ColorProperty = BindableProperty.Create(
        nameof(Color), typeof(Color), typeof(ColorSwatch));

    /// <summary>Identifies the <see cref="DarkColor"/> bindable property.</summary>
    public static readonly BindableProperty DarkColorProperty = BindableProperty.Create(
        nameof(DarkColor), typeof(Color), typeof(ColorSwatch));

    /// <summary>Identifies the <see cref="Name"/> bindable property.</summary>
    public static readonly BindableProperty NameProperty = BindableProperty.Create(
        nameof(Name), typeof(string), typeof(ColorSwatch));

    /// <summary>A swatch whose properties are set afterwards.</summary>
    public ColorSwatch()
    {
    }

    /// <summary>A swatch of <paramref name="color"/> called <paramref name="name"/>.</summary>
    /// <param name="color">The colour of the disc.</param>
    /// <param name="name">What a screen reader and a tooltip call it.</param>
    /// <param name="darkColor">The colour in dark mode; <see langword="null"/> = the same in both.</param>
    public ColorSwatch(Color color, string? name = null, Color? darkColor = null)
    {
        Color = color;
        Name = name;
        DarkColor = darkColor;
    }

    /// <summary>The colour of the disc.</summary>
    public Color? Color
    {
        get => (Color?)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    /// <summary>The colour of the disc in dark mode. <see langword="null"/> = <see cref="Color"/> in both themes.</summary>
    public Color? DarkColor
    {
        get => (Color?)GetValue(DarkColorProperty);
        set => SetValue(DarkColorProperty, value);
    }

    /// <summary>What a screen reader and a pointer's tooltip call the colour: "Blue". Without one they get its hex code.</summary>
    public string? Name
    {
        get => (string?)GetValue(NameProperty);
        set => SetValue(NameProperty, value);
    }

    /// <summary>The colour the disc has in <paramref name="theme"/>.</summary>
    public Color? ColorFor(AppTheme theme) => theme == AppTheme.Dark ? DarkColor ?? Color : Color;
}
