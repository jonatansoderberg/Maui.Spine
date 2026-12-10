namespace Plugin.Maui.Spine.Svg;

/// <summary>
/// A MAUI <see cref="Behavior{T}"/> that renders an embedded SVG resource as the
/// <see cref="ImageSource"/> of an <see cref="Image"/> or <see cref="ImageButton"/>.
/// </summary>
/// <remarks>
/// <para>
/// Attach this behavior directly in XAML or let <see cref="SvgImageSource.EnableSvgProperty"/>
/// attach it automatically. The behavior re-renders the SVG whenever the control is resized
/// or the application theme changes.
/// </para>
/// <para>
/// SVG resources are resolved via the <see cref="ResourceNameCache"/> singleton registered
/// by <see cref="MauiAppBuilderExtensions.UseSpineEmbeddedSvgImages(MauiAppBuilder)"/>.
/// </para>
/// </remarks>
public class SvgImageSourceBehavior : Behavior<View>
{
    private View? _associatedView;
    private ResourceNameCache? _svgRegistry;

    /// <summary>Identifies the <see cref="Svg"/> bindable property.</summary>
    public static readonly BindableProperty SvgProperty =
        BindableProperty.Create(nameof(Svg), typeof(string), typeof(SvgImageSourceBehavior), null,
            propertyChanged: static (b, _, _) => ((SvgImageSourceBehavior)b).UpdateImage());

    /// <summary>Identifies the <see cref="LightTintColor"/> bindable property.</summary>
    public static readonly BindableProperty LightTintColorProperty =
        BindableProperty.Create(nameof(LightTintColor), typeof(Color), typeof(SvgImageSourceBehavior), Colors.Black,
            propertyChanged: static (b, _, _) => ((SvgImageSourceBehavior)b).UpdateImage());

    /// <summary>Identifies the <see cref="DarkTintColor"/> bindable property.</summary>
    public static readonly BindableProperty DarkTintColorProperty =
        BindableProperty.Create(nameof(DarkTintColor), typeof(Color), typeof(SvgImageSourceBehavior), Colors.White,
            propertyChanged: static (b, _, _) => ((SvgImageSourceBehavior)b).UpdateImage());

    /// <summary>Identifies the <see cref="TintColor"/> bindable property.</summary>
    public static readonly BindableProperty TintColorProperty =
        BindableProperty.Create(nameof(TintColor), typeof(Color), typeof(SvgImageSourceBehavior), null,
            propertyChanged: static (b, _, _) => ((SvgImageSourceBehavior)b).UpdateImage());

    /// <summary>Identifies the <see cref="Padding"/> bindable property.</summary>
    public static readonly BindableProperty PaddingProperty =
        BindableProperty.Create(nameof(Padding), typeof(Thickness), typeof(SvgImageSourceBehavior), new Thickness(5),
            propertyChanged: static (b, _, _) => ((SvgImageSourceBehavior)b).UpdateImage());

    /// <summary>Identifies the <see cref="AdjustColorsForDark"/> bindable property.</summary>
    public static readonly BindableProperty AdjustColorsForDarkProperty =
        BindableProperty.Create(nameof(AdjustColorsForDark), typeof(bool?), typeof(SvgImageSourceBehavior), null,
            propertyChanged: static (b, _, _) => ((SvgImageSourceBehavior)b).UpdateImage());

    /// <summary>Identifies the <see cref="LineWidthScale"/> bindable property.</summary>
    public static readonly BindableProperty LineWidthScaleProperty =
        BindableProperty.Create(nameof(LineWidthScale), typeof(double), typeof(SvgImageSourceBehavior), 1.0,
            propertyChanged: static (b, _, _) => ((SvgImageSourceBehavior)b).UpdateImage());

    /// <summary>Identifies the <see cref="RoundLineEnds"/> bindable property.</summary>
    public static readonly BindableProperty RoundLineEndsProperty =
        BindableProperty.Create(nameof(RoundLineEnds), typeof(bool), typeof(SvgImageSourceBehavior), false,
            propertyChanged: static (b, _, _) => ((SvgImageSourceBehavior)b).UpdateImage());

    /// <summary>
    /// Gets or sets the short SVG resource name to render (e.g. <c>"icon.svg"</c>).
    /// </summary>
    public string Svg
    {
        get => (string)GetValue(SvgProperty);
        set => SetValue(SvgProperty, value);
    }

    /// <summary>
    /// Gets or sets the tint colour applied to the SVG when the app is in
    /// <see cref="AppTheme.Light"/> mode. Defaults to <see cref="Colors.Black"/>, like
    /// <see cref="SvgImageSource"/>'s attached property; <see cref="Colors.Transparent"/> keeps the SVG's own colours.
    /// </summary>
    public Color LightTintColor
    {
        get => (Color)GetValue(LightTintColorProperty);
        set => SetValue(LightTintColorProperty, value);
    }

    /// <summary>
    /// Gets or sets the tint colour applied to the SVG when the app is in
    /// <see cref="AppTheme.Dark"/> mode. Defaults to <see cref="Colors.White"/>, like
    /// <see cref="SvgImageSource"/>'s attached property; <see cref="Colors.Transparent"/> keeps the SVG's own colours.
    /// </summary>
    public Color DarkTintColor
    {
        get => (Color)GetValue(DarkTintColorProperty);
        set => SetValue(DarkTintColorProperty, value);
    }

    /// <summary>
    /// Gets or sets an absolute tint colour that overrides <see cref="LightTintColor"/> and
    /// <see cref="DarkTintColor"/> regardless of the current app theme. When <see langword="null"/>
    /// (the default), the tint is resolved from the theme-aware properties.
    /// </summary>
    public Color? TintColor
    {
        get => (Color?)GetValue(TintColorProperty);
        set => SetValue(TintColorProperty, value);
    }

    /// <summary>
    /// Gets or sets the padding (in pixels) inset from each edge of the canvas before the SVG
    /// is drawn. Defaults to a uniform padding of <c>5</c>.
    /// </summary>
    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the SVG's own colours take their dark tones in the dark theme, from
    /// <see cref="SvgImageOptions.DarkColors"/> or the automatic rule. The tint is left as it is.
    /// <see langword="null"/> (the default) follows <see cref="SvgImageOptions.AdjustColorsForDark"/>.
    /// </summary>
    public bool? AdjustColorsForDark
    {
        get => (bool?)GetValue(AdjustColorsForDarkProperty);
        set => SetValue(AdjustColorsForDarkProperty, value);
    }

    /// <summary>
    /// Gets or sets a multiplier for every stroke width in the SVG: above <c>1</c> for thicker lines
    /// when the icon is small, below for thinner ones when it is large. Defaults to <c>1</c>.
    /// </summary>
    public double LineWidthScale
    {
        get => (double)GetValue(LineWidthScaleProperty);
        set => SetValue(LineWidthScaleProperty, value);
    }

    /// <summary>
    /// Gets or sets whether every stroke ends in a half circle and turns round corners, as SF Symbols and
    /// Material icons do. Defaults to <see langword="false"/>, the SVG's own ends.
    /// </summary>
    public bool RoundLineEnds
    {
        get => (bool)GetValue(RoundLineEndsProperty);
        set => SetValue(RoundLineEndsProperty, value);
    }

    /// <inheritdoc/>
    protected override void OnAttachedTo(View bindable)
    {
        base.OnAttachedTo(bindable);
        _associatedView = bindable;

        _svgRegistry = IPlatformApplication.Current?.Services
            .GetService<ResourceNameCache>();

        if (Application.Current is not null)
            Application.Current.RequestedThemeChanged += OnRequestedThemeChanged;

        _associatedView.SizeChanged += OnViewSizeChanged;
        _associatedView.HandlerChanged += OnViewHandlerChanged;

        UpdateImage();
    }

    /// <summary>Set while several values change together (SvgImageSource.ApplyValues): one render afterwards.</summary>
    internal bool Suspended { get; set; }

    // A view without a handler is not in a window yet: its values may still change (a row sets the glyph, then the
    // colour, the padding and the line width), so it renders once, when the handler comes.
    private bool _pending;

    // What the view shows now: the same render again (the size the layout gave equals the requested one) would only
    // make the platform decode the same bitmap again.
    private string? _shownKey;

    private void OnViewHandlerChanged(object? sender, EventArgs e)
    {
        if (_associatedView?.Handler is null)
        {
            // Taken out of the window: the next handler gets a new platform view, which has no image yet.
            _shownKey = null;
            return;
        }

        if (_pending)
            UpdateImage();
    }

    /// <inheritdoc/>
    protected override void OnDetachingFrom(View bindable)
    {
        base.OnDetachingFrom(bindable);

        if (Application.Current is not null)
            Application.Current.RequestedThemeChanged -= OnRequestedThemeChanged;

        if (_associatedView is not null)
        {
            _associatedView.SizeChanged -= OnViewSizeChanged;
            _associatedView.HandlerChanged -= OnViewHandlerChanged;
        }

        _associatedView = null;
        _svgRegistry = null;
    }

    private void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        UpdateImage();
    }

    private void OnViewSizeChanged(object? sender, EventArgs e)
    {
        UpdateImage();
    }

    /// <summary>
    /// Re-renders the SVG at the current size and theme and updates the image source
    /// of the associated <see cref="Image"/> or <see cref="ImageButton"/>.
    /// </summary>
    /// <remarks>
    /// This method is called automatically when the view is resized or the app theme changes.
    /// Call it manually only if you change a property (e.g. <see cref="Svg"/>) programmatically
    /// and need an immediate refresh outside of the normal property-change cycle.
    /// </remarks>
    public async void UpdateImage()
    {
        if (_associatedView is null || Suspended)
            return;

        if (_associatedView.Handler is null)
        {
            _pending = true;
            return;
        }

        _pending = false;

        if (string.IsNullOrWhiteSpace(Svg))
        {
            _shownKey = null;
            SetSource(null);
            return;
        }

        var width = _associatedView.Width > 0 ? _associatedView.Width : _associatedView.WidthRequest;
        var height = _associatedView.Height > 0 ? _associatedView.Height : _associatedView.HeightRequest;

        if (width <= 0 && height <= 0)
            width = height = 32;
        else if (width <= 0)
            width = height;
        else if (height <= 0)
            height = width;

        var theme = Application.Current?.RequestedTheme ?? AppTheme.Light;
        var tint = TintColor ?? (theme == AppTheme.Dark ? DarkTintColor : LightTintColor);

        var resourceName = _svgRegistry?.Resolve(Svg) ?? Svg;
        var adjustColors = theme == AppTheme.Dark && (AdjustColorsForDark ?? SvgBitmapLoader.Options.AdjustColorsForDark);

        var key = string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"{resourceName}|{width:F2}x{height:F2}|{tint?.ToArgbHex(true)}|{Padding}|{adjustColors}|{LineWidthScale:F3}|{RoundLineEnds}");
        if (key == _shownKey)
            return;
        _shownKey = key;

        var source = SvgBitmapLoader.LoadFromEmbedded(resourceName, width, height, tint, Padding, adjustColors, (float)LineWidthScale, RoundLineEnds);

        // Already on the main thread is the common case (attach, size change), and a deferred set
        // lands one loop later than the cell that shows the view, which on Android is a visible
        // frame or more (#345).
        if (MainThread.IsMainThread)
        {
            SetSource(source);
            return;
        }

        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_associatedView is not null)
                SetSource(source);
        });
    }

    private void SetSource(ImageSource? source)
    {
        switch (_associatedView)
        {
            case Image img:
                img.Source = source;
                break;
            case ImageButton btn:
                btn.Source = source;
                break;
        }
    }
}
