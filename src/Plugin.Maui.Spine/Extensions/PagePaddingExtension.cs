using Plugin.Maui.Spine.Presentation;

namespace Plugin.Maui.Spine.Extensions;

/// <summary>
/// <see cref="HeaderBarConstants.PageMargin"/> on the left and right, with a top and a bottom of the page's own:
/// <c>Padding="{PagePadding Top=12}"</c>. Without either it is <see cref="HeaderBarConstants.PagePadding"/>.
/// A page that scrolls under the bottom bar needs no <see cref="Bottom"/>: Spine keeps
/// <see cref="HeaderBarConstants.PageBottomSpace"/> after its last row.
/// </summary>
/// <example>
/// <code>
/// &lt;ScrollView&gt;
///     &lt;VerticalStackLayout Padding="{PagePadding Top=12}" Spacing="12"&gt;
/// </code>
/// </example>
[AcceptEmptyServiceProvider]
public sealed class PagePaddingExtension : IMarkupExtension<Thickness>
{
    /// <summary>The padding above the content.</summary>
    public double Top { get; set; }

    /// <summary>The padding below the content.</summary>
    public double Bottom { get; set; }

    /// <inheritdoc/>
    public Thickness ProvideValue(IServiceProvider serviceProvider) =>
        new(HeaderBarConstants.PageMargin, Top, HeaderBarConstants.PageMargin, Bottom);

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
