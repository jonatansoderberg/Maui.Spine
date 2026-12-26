namespace MauiSpineSampleApp.Pages.Corners;

public partial class CornersPageViewModel : SampleViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Radius))]
    public partial double Size { get; set; } = 48;

    public CornerRadius Radius => new(Math.Round(Size));

    [ObservableProperty]
    public partial int Taps { get; set; }

    [RelayCommand]
    private void Tap() => Taps++;
}
