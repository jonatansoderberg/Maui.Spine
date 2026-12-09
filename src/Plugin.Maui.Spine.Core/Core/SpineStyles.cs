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

    /// <summary>Every style with its key, for the dictionary the theme service merges into the application resources.</summary>
    internal static IEnumerable<KeyValuePair<string, Style>> Resources() =>
        Enum.GetValues<SpineTextStyle>().Select(style => new KeyValuePair<string, Style>(style + "Label", Label(style)));
}
