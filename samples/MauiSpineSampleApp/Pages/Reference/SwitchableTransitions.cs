namespace MauiSpineSampleApp.Pages.Reference;

/// <summary>
/// Only in the Showcase: lets the Reference page turn <see cref="FadeTransitions"/> on and off while the app runs.
/// An app registers the one implementation it wants.
/// </summary>
public sealed class SwitchableTransitions : ISpineTransitions
{
    private readonly ISpineTransitions _standard = new DefaultSpineTransitions();
    private readonly ISpineTransitions _fade = new FadeTransitions();

    public static bool UseFade { get; set; }

    private ISpineTransitions Current => UseFade ? _fade : _standard;

    public Task AnimateSetRootAsync(View view) => Current.AnimateSetRootAsync(view);
    public Task AnimateNavigateToShowAsync(View view) => Current.AnimateNavigateToShowAsync(view);
    public Task AnimateNavigateToHideAsync(View view) => Current.AnimateNavigateToHideAsync(view);
    public Task AnimateBackShowAsync(View view) => Current.AnimateBackShowAsync(view);
    public Task AnimateBackHideAsync(View view) => Current.AnimateBackHideAsync(view);
    public Task AnimatePushAsync(SpineTransitionContext transition) => Current.AnimatePushAsync(transition);
    public Task AnimatePopAsync(SpineTransitionContext transition) => Current.AnimatePopAsync(transition);
    public Task ResetHiddenViewAsync(View view) => Current.ResetHiddenViewAsync(view);
    public Task AnimateInteractiveBackCompleteAsync(View front, View back, double progress) => Current.AnimateInteractiveBackCompleteAsync(front, back, progress);
    public Task AnimateInteractiveBackCancelAsync(View front, View back) => Current.AnimateInteractiveBackCancelAsync(front, back);
    public uint InteractiveGestureDuration => Current.InteractiveGestureDuration;
    public Easing InteractiveGestureEasing => Current.InteractiveGestureEasing;
}
