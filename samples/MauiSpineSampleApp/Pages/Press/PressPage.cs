using Plugin.Maui.Spine.Extensions;

namespace MauiSpineSampleApp.Pages.Press;

[NavigableRegion(Title = "A press that finishes")]
public partial class PressPage
{
    public PressPage() => InitializeComponent();

    // A press of the app's own: down at once, back with a spring, and Spine is told of it before the page is asked for.
    async void OnSpringTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not View view || PressMotion.IsLeaving)
            return;

        view.Scale = 0.86;
        PressMotion.Track(view.ScaleToAsync(1, 220, Easing.SpringOut));
        await ((PressPageViewModel)BindingContext).OpenCommand.ExecuteAsync(null);
    }
}
