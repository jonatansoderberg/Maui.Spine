namespace MauiSpineSampleApp.Pages.Lifetime;

[NavigableRegion(Title = "Page lifetime")]
public partial class LifetimePage
{
    public LifetimePage() => InitializeComponent();

    // The view's own hook: what belongs to the view (an animation, the focus) and not to the view model.
    protected override void OnAppearing(NavigationDirection navigationDirection)
    {
        AppearanceLabel.Text = $"The view appeared at {DateTime.Now:T} ({navigationDirection})";
        AppearanceLabel.Opacity = 0;
        _ = AppearanceLabel.FadeToAsync(1, 600);
    }

    protected override void OnDisappearing(NavigationDirection navigationDirection) => AppearanceLabel.CancelAnimations();
}
