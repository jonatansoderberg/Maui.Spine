using System.Windows.Input;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Svg;

namespace Plugin.Maui.Spine.Controls;

/// <summary>
/// A slider as a row of a <see cref="SpineSection"/>, laid out the way each platform's own settings show brightness
/// and volume:
/// <list type="bullet">
/// <item>iOS and the Mac (Display, Sound): an icon or a word at each end and the slider between, no title or value;
/// the section's header names it, and the title is what VoiceOver says.</item>
/// <item>Android: the title and the value on a line, then the icon and the slider (Material's settings slider).</item>
/// <item>Windows: one card row with the icon and the title, then the slider with the value at its end.</item>
/// </list>
/// </summary>
/// <remarks>
/// <see cref="Value"/> follows the thumb while it moves; <see cref="Command"/> runs once, when the slider is let go,
/// for a value that is sent somewhere. Fonts, colours and insets come from <see cref="SpineRowStyleOptions"/>: the
/// title in the title's, the value, the end words and the icons in the detail's.
/// </remarks>
/// <example>
/// <code>
/// &lt;SpineSection Header="Brightness"&gt;
///     &lt;SpineSliderRow Title="Brightness" ValueText="{Binding BrightnessText}" Value="{Binding Brightness}"
///                     MinimumIcon="sun.svg" MaximumIcon="sun.svg" Command="{Binding SendBrightnessCommand}" /&gt;
/// &lt;/SpineSection&gt;
/// </code>
/// </example>
public class SpineSliderRow : ContentView
{
    static readonly bool IsAndroid = DeviceInfo.Platform == DevicePlatform.Android;
    static readonly bool IsWindows = DeviceInfo.Platform == DevicePlatform.WinUI;

    public static readonly BindableProperty ValueProperty = BindableProperty.Create(
        nameof(Value), typeof(double), typeof(SpineSliderRow), 0d, BindingMode.TwoWay);

    public static readonly BindableProperty MinimumProperty = BindableProperty.Create(
        nameof(Minimum), typeof(double), typeof(SpineSliderRow), 0d);

    public static readonly BindableProperty MaximumProperty = BindableProperty.Create(
        nameof(Maximum), typeof(double), typeof(SpineSliderRow), 1d);

    public static readonly BindableProperty CommandProperty = BindableProperty.Create(
        nameof(Command), typeof(ICommand), typeof(SpineSliderRow), null);

    public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(
        nameof(CommandParameter), typeof(object), typeof(SpineSliderRow), null);

    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(SpineSliderRow), null,
        propertyChanged: static (b, _, n) => SemanticProperties.SetDescription(((SpineSliderRow)b)._slider, n as string));

    public static readonly BindableProperty ValueTextProperty = BindableProperty.Create(
        nameof(ValueText), typeof(string), typeof(SpineSliderRow), null);

    public static readonly BindableProperty MinimumIconProperty = BindableProperty.Create(
        nameof(MinimumIcon), typeof(string), typeof(SpineSliderRow), null,
        propertyChanged: static (b, _, _) => ((SpineSliderRow)b).ApplyEnds());

    public static readonly BindableProperty MaximumIconProperty = BindableProperty.Create(
        nameof(MaximumIcon), typeof(string), typeof(SpineSliderRow), null,
        propertyChanged: static (b, _, _) => ((SpineSliderRow)b).ApplyEnds());

    public static readonly BindableProperty MinimumTextProperty = BindableProperty.Create(
        nameof(MinimumText), typeof(string), typeof(SpineSliderRow), null,
        propertyChanged: static (b, _, _) => ((SpineSliderRow)b).ApplyEnds());

    public static readonly BindableProperty MaximumTextProperty = BindableProperty.Create(
        nameof(MaximumText), typeof(string), typeof(SpineSliderRow), null,
        propertyChanged: static (b, _, _) => ((SpineSliderRow)b).ApplyEnds());

    public static readonly BindableProperty StyleOptionsProperty = BindableProperty.Create(
        nameof(StyleOptions), typeof(SpineRowStyleOptions), typeof(SpineSliderRow), null,
        propertyChanged: static (b, _, _) => ((SpineSliderRow)b).Repaint());

    /// <summary>Where the thumb is, between <see cref="Minimum"/> and <see cref="Maximum"/>. Binds two-way by default.</summary>
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>The low end. 0 by default.</summary>
    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>The high end. 1 by default.</summary>
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>Run when the slider is let go, with <see cref="CommandParameter"/>.</summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>Shown on Android and Windows; on iOS and the Mac only what a screen reader says for the slider.</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>The value as text ("40 %"), shown on Android and Windows.</summary>
    public string? ValueText
    {
        get => (string?)GetValue(ValueTextProperty);
        set => SetValue(ValueTextProperty, value);
    }

    /// <summary>An SVG at the low end (iOS, Mac).</summary>
    public string? MinimumIcon
    {
        get => (string?)GetValue(MinimumIconProperty);
        set => SetValue(MinimumIconProperty, value);
    }

    /// <summary>An SVG at the high end (iOS, Mac), and the row's icon on Android and Windows.</summary>
    public string? MaximumIcon
    {
        get => (string?)GetValue(MaximumIconProperty);
        set => SetValue(MaximumIconProperty, value);
    }

    /// <summary>A word at the low end instead of an icon (iOS, Mac), for a scale an icon cannot say ("Harder").</summary>
    public string? MinimumText
    {
        get => (string?)GetValue(MinimumTextProperty);
        set => SetValue(MinimumTextProperty, value);
    }

    /// <summary>A word at the high end instead of an icon (iOS, Mac).</summary>
    public string? MaximumText
    {
        get => (string?)GetValue(MaximumTextProperty);
        set => SetValue(MaximumTextProperty, value);
    }

    public SpineRowStyleOptions? StyleOptions
    {
        get => (SpineRowStyleOptions?)GetValue(StyleOptionsProperty);
        set => SetValue(StyleOptionsProperty, value);
    }

    readonly Slider _slider = new() { VerticalOptions = LayoutOptions.Center };
    readonly Image _minimumIcon = NewIcon();
    readonly Image _maximumIcon = NewIcon();
    readonly Label _minimumText = new() { VerticalOptions = LayoutOptions.Center };
    readonly Label _maximumText = new() { VerticalOptions = LayoutOptions.Center };
    readonly Label _title = new() { VerticalOptions = LayoutOptions.Center };
    readonly Label _value = new() { VerticalOptions = LayoutOptions.Center };
    readonly Grid _grid;

    public SpineSliderRow()
    {
        _slider.SetBinding(Slider.MinimumProperty, new Binding(nameof(Minimum), source: this));
        _slider.SetBinding(Slider.MaximumProperty, new Binding(nameof(Maximum), source: this));
        _slider.SetBinding(Slider.ValueProperty, new Binding(nameof(Value), BindingMode.TwoWay, source: this));
        _slider.DragCompleted += (_, _) =>
        {
            if (Command is { } command && command.CanExecute(CommandParameter))
                command.Execute(CommandParameter);
        };
        _title.SetBinding(Label.TextProperty, new Binding(nameof(Title), source: this));
        _value.SetBinding(Label.TextProperty, new Binding(nameof(ValueText), source: this));
        _minimumText.SetBinding(Label.TextProperty, new Binding(nameof(MinimumText), source: this));
        _maximumText.SetBinding(Label.TextProperty, new Binding(nameof(MaximumText), source: this));

        _grid = IsAndroid ? AndroidLayout() : IsWindows ? WindowsLayout() : AppleLayout();
        Content = _grid;

        ApplyEnds();
        Repaint();
        SpineTheme.Track(this, Repaint);
    }

    static Image NewIcon() => new() { VerticalOptions = LayoutOptions.Center };

    Grid AppleLayout() => new()
    {
        ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
        Children =
        {
            At(_minimumIcon, 0), At(_minimumText, 0),
            At(_slider, 1),
            At(_maximumIcon, 2), At(_maximumText, 2),
        },
    };

    Grid AndroidLayout()
    {
        _value.HorizontalOptions = LayoutOptions.End;
        return new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)],
            RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)],
            RowSpacing = 4,
            Children = { At(_title, 1), At(_value, 1), At(_maximumIcon, 0, 1), At(_slider, 1, 1) },
        };
    }

    Grid WindowsLayout()
    {
        _slider.WidthRequest = 200;
        _value.MinimumWidthRequest = 36;
        _value.HorizontalTextAlignment = TextAlignment.End;
        return new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)],
            Children = { At(_maximumIcon, 0), At(_title, 1), At(_slider, 2), At(_value, 3) },
        };
    }

    static View At(View view, int column, int row = 0)
    {
        Grid.SetColumn(view, column);
        Grid.SetRow(view, row);
        return view;
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == IsEnabledProperty.PropertyName)
            _grid.Opacity = IsEnabled ? 1 : SpineRowStyleOptions.Resolve(StyleOptions).DisabledOpacity;
    }

    // iOS and the Mac show an end's word instead of its icon; Android and Windows show one icon, the high end's.
    void ApplyEnds()
    {
        var apple = !IsAndroid && !IsWindows;
        SetIcon(_minimumIcon, apple && string.IsNullOrEmpty(MinimumText) ? MinimumIcon : null);
        SetIcon(_maximumIcon, apple ? (string.IsNullOrEmpty(MaximumText) ? MaximumIcon : null) : MaximumIcon ?? MinimumIcon);
        _minimumText.IsVisible = apple && !string.IsNullOrEmpty(MinimumText);
        _maximumText.IsVisible = apple && !string.IsNullOrEmpty(MaximumText);
    }

    static void SetIcon(Image image, string? svg)
    {
        image.IsVisible = !string.IsNullOrEmpty(svg);
        if (image.IsVisible)
            SvgImageSource.SetSvg(image, svg!);
    }

    void Repaint()
    {
        var style = SpineRowStyleOptions.Resolve(StyleOptions);

        _grid.Padding = IsAndroid
            ? new Thickness(style.Padding.Left, style.Padding.Top + 4, style.Padding.Right, style.Padding.Bottom)
            : new Thickness(style.Padding.Left, 0, style.Padding.Right, 0);
        _grid.ColumnSpacing = style.Spacing;
        _grid.MinimumHeightRequest = IsAndroid ? style.TwoLineMinimumHeight : style.MinimumHeight;
        _grid.Opacity = IsEnabled ? 1 : style.DisabledOpacity;

        foreach (var icon in new[] { _minimumIcon, _maximumIcon })
        {
            icon.WidthRequest = icon.HeightRequest = style.IconSize;
            if (style.IconPadding is { } padding)
                SvgImageSource.SetPadding(icon, new Thickness(padding));
            else
                icon.ClearValue(SvgImageSource.PaddingProperty);
            if (style.IconLineWidthScale is { } scale)
                SvgImageSource.SetLineWidthScale(icon, scale);
            else
                icon.ClearValue(SvgImageSource.LineWidthScaleProperty);
            // The ends of a scale are grey in the system's settings, not in the accent.
            SvgImageSource.SetTintColor(icon, style.DetailColor!);
        }

        _title.TextColor = style.TitleColor;
        _title.FontSize = style.TitleFontSize;
        _title.FontFamily = style.FontFamily;

        foreach (var label in new[] { _value, _minimumText, _maximumText })
        {
            label.TextColor = style.DetailColor;
            label.FontSize = IsAndroid ? style.DetailFontSize : style.ValueFontSize;
            label.FontFamily = style.FontFamily;
        }
    }
}
