using Plugin.Maui.Spine.Presentation;

namespace Plugin.Maui.Spine.Extensions;

/// <summary>
/// A <see cref="ContinuousRoundRectangle"/> in one word, where XAML has <c>RoundRectangle 16</c> for MAUI's own:
/// <c>StrokeShape="{ContinuousCorners 16}"</c>, or <c>"{ContinuousCorners '16,16,0,0'}"</c> with a radius for each corner.
/// </summary>
/// <example>
/// <code>
/// &lt;Border StrokeShape="{ContinuousCorners 16}" StrokeThickness="0"&gt;
/// </code>
/// </example>
[AcceptEmptyServiceProvider]
[ContentProperty(nameof(CornerRadius))]
public sealed class ContinuousCornersExtension : IMarkupExtension<ContinuousRoundRectangle>
{
    /// <summary>The radius of the corners: one for all, or top left, top right, bottom left and bottom right.</summary>
    public CornerRadius CornerRadius { get; set; }

    /// <inheritdoc/>
    public ContinuousRoundRectangle ProvideValue(IServiceProvider serviceProvider) => new() { CornerRadius = CornerRadius };

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
