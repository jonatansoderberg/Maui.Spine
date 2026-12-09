using Plugin.Maui.Spine.Extensions;

namespace MauiSpineSampleApp.Pages.Reference;

/// <summary>Pages fade in over the page below and fade out again, in place of the slide.</summary>
/// <remarks>
/// Registered after <c>UseSpine()</c>: <c>builder.Services.AddSingleton&lt;ISpineTransitions, FadeTransitions&gt;();</c>
/// </remarks>
public sealed class FadeTransitions : DefaultSpineTransitions
{
    // The arriving page fades in; the page below stays where it is.
    public override Task AnimatePushAsync(SpineTransitionContext transition)
    {
        transition.Front.Opacity = 0;
        return transition.Front.SpineFadeToAsync(1, Duration, Ease);
    }

    // The leaving page fades out and uncovers the page below.
    public override Task AnimatePopAsync(SpineTransitionContext transition) =>
        transition.Front.SpineFadeToAsync(0, Duration, Ease);
}
