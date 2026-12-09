namespace Plugin.Maui.Spine.Core;

/// <summary>
/// Spine's styles by role. In XAML they are application resources under the names in <see cref="Keys"/>
/// (<c>Style="{StaticResource FootnoteLabel}"</c>), merged by the main package's theme service; in C# they
/// come from the methods here.
/// </summary>
/// <remarks>
/// A style sets what the role decides and nothing else, so the app's implicit style still gives the font
/// family and the ink.
/// </remarks>
public static class SpineStyles
{
    static readonly Dictionary<SpineTextStyle, Style> Labels = [];
    static readonly Dictionary<SpineButtonRole, Style> Buttons = [];

    /// <summary>The resource keys the styles have in XAML.</summary>
    public static class Keys
    {
        /// <summary>The <c>Label</c> style of <see cref="SpineTextStyle.Title"/>.</summary>
        public const string TitleLabel = nameof(TitleLabel);

        /// <summary>The <c>Label</c> style of <see cref="SpineTextStyle.Headline"/>.</summary>
        public const string HeadlineLabel = nameof(HeadlineLabel);

        /// <summary>The <c>Label</c> style of <see cref="SpineTextStyle.Body"/>.</summary>
        public const string BodyLabel = nameof(BodyLabel);

        /// <summary>The <c>Label</c> style of <see cref="SpineTextStyle.Subheadline"/>.</summary>
        public const string SubheadlineLabel = nameof(SubheadlineLabel);

        /// <summary>The <c>Label</c> style of <see cref="SpineTextStyle.Footnote"/>.</summary>
        public const string FootnoteLabel = nameof(FootnoteLabel);

        /// <summary>The <c>Label</c> style of <see cref="SpineTextStyle.Caption"/>.</summary>
        public const string CaptionLabel = nameof(CaptionLabel);

        /// <summary>The <c>Button</c> style of <see cref="SpineButtonRole.Primary"/>.</summary>
        public const string PrimaryButton = nameof(PrimaryButton);

        /// <summary>The <c>Button</c> style of <see cref="SpineButtonRole.Secondary"/>.</summary>
        public const string SecondaryButton = nameof(SecondaryButton);

        /// <summary>The <c>Button</c> style of <see cref="SpineButtonRole.Tonal"/>.</summary>
        public const string TonalButton = nameof(TonalButton);

        /// <summary>The <c>Button</c> style of <see cref="SpineButtonRole.Plain"/>.</summary>
        public const string PlainButton = nameof(PlainButton);

        /// <summary>The <c>Button</c> style of <see cref="SpineButtonRole.Destructive"/>.</summary>
        public const string DestructiveButton = nameof(DestructiveButton);
    }

    /// <summary>A <c>Label</c> style with the size and weight of <paramref name="style"/>.</summary>
    public static Style Label(SpineTextStyle style)
    {
        if (Labels.TryGetValue(style, out var cached))
            return cached;

        return Labels[style] = new Style(typeof(Label))
        {
            Setters =
            {
                new Setter { Property = Microsoft.Maui.Controls.Label.FontSizeProperty, Value = SpineMetrics.FontSize(style) },
                new Setter { Property = Microsoft.Maui.Controls.Label.FontAttributesProperty, Value = SpineMetrics.FontAttributes(style) },
            },
        };
    }

    /// <summary>
    /// A <c>Button</c> style for <paramref name="role"/>: the platform's height (never under its least tap
    /// target), corners and text size, a dimmed pressed and disabled state, and colours that follow the theme
    /// and the accent.
    /// </summary>
    /// <remarks>
    /// The colours are the application resources <c>Accent</c>, <c>OnAccent</c> and those of
    /// <see cref="SpineColors.Keys"/>, read as dynamic resources: the style follows a change of theme or accent,
    /// and needs the main package's theme service (<c>UseSpine</c>) to have them.
    /// </remarks>
    public static Style Button(SpineButtonRole role)
    {
        if (Buttons.TryGetValue(role, out var cached))
            return cached;

        var (background, text) = role switch
        {
            SpineButtonRole.Primary => ("Accent", "OnAccent"),
            SpineButtonRole.Secondary => (SpineColors.Keys.ControlFill, SpineColors.Keys.PrimaryText),
            SpineButtonRole.Tonal => (SpineColors.Keys.AccentSubtle, "Accent"),
            SpineButtonRole.Destructive => (SpineColors.Keys.ControlFill, SpineColors.Keys.Destructive),
            _ => (null, "Accent"),
        };

        var apple = DeviceInfo.Platform == DevicePlatform.iOS || DeviceInfo.Platform == DevicePlatform.MacCatalyst;
        var android = DeviceInfo.Platform == DevicePlatform.Android;
        var horizontal = android ? 24 : DeviceInfo.Platform == DevicePlatform.WinUI ? 12 : PlatformValue.IsMacIdiom ? 14 : 20;

        var style = new Style(typeof(Button))
        {
            Setters =
            {
                new Setter { Property = Microsoft.Maui.Controls.Button.TextColorProperty, Value = new Microsoft.Maui.Controls.Internals.DynamicResource(text) },
                new Setter { Property = Microsoft.Maui.Controls.Button.FontSizeProperty, Value = SpineMetrics.ButtonFontSize },
                new Setter
                {
                    Property = Microsoft.Maui.Controls.Button.FontAttributesProperty,
                    Value = apple && role == SpineButtonRole.Primary ? FontAttributes.Bold : FontAttributes.None,
                },
                new Setter { Property = Microsoft.Maui.Controls.Button.CornerRadiusProperty, Value = (int)SpineMetrics.ButtonCornerRadius },
                new Setter { Property = Microsoft.Maui.Controls.Button.BorderWidthProperty, Value = 0d },
                new Setter { Property = Microsoft.Maui.Controls.Button.PaddingProperty, Value = new Thickness(horizontal, 6) },
                new Setter { Property = VisualElement.MinimumHeightRequestProperty, Value = SpineMetrics.ControlHeight },
                new Setter { Property = VisualElement.MinimumWidthRequestProperty, Value = SpineMetrics.ControlHeight },
                new Setter { Property = VisualStateManager.VisualStateGroupsProperty, Value = ButtonStates(dimPressed: !android) },
            },
        };

        style.Setters.Add(background is null
            ? new Setter { Property = VisualElement.BackgroundColorProperty, Value = Colors.Transparent }
            : new Setter { Property = VisualElement.BackgroundColorProperty, Value = new Microsoft.Maui.Controls.Internals.DynamicResource(background) });

        return Buttons[role] = style;
    }

    // Android answers a press with its ripple; elsewhere the whole button dims. A disabled button is dimmed as a
    // disabled row is. The setter clones the list for each button. The main package's icon button styles use it too.
    internal static VisualStateGroupList ButtonStates(bool dimPressed)
    {
        static VisualState State(string name, double? opacity)
        {
            var state = new VisualState { Name = name };
            if (opacity is { } value)
                state.Setters.Add(new Setter { Property = VisualElement.OpacityProperty, Value = value });
            return state;
        }

        return
        [
            new VisualStateGroup
            {
                Name = "CommonStates",
                States =
                {
                    State("Normal", null),
                    State("PointerOver", null),
                    State("Pressed", dimPressed ? 0.6 : null),
                    State("Disabled", 0.4),
                },
            },
        ];
    }

    /// <summary>Every style with its key, for the dictionary the theme service merges into the application resources.</summary>
    internal static IEnumerable<KeyValuePair<string, Style>> Resources() =>
        Enum.GetValues<SpineTextStyle>().Select(style => new KeyValuePair<string, Style>(style + "Label", Label(style)))
            .Concat(Enum.GetValues<SpineButtonRole>().Select(role => new KeyValuePair<string, Style>(role + "Button", Button(role))));
}
