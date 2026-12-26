namespace MauiSpineSampleApp.Pages.Fitting;

public partial class FittingPageViewModel : SampleViewModel
{
    [ObservableProperty]
    public partial double Room { get; set; } = 320;

    [ObservableProperty]
    public partial string Text { get; set; } = "Archipelago Summer Games International";
}
