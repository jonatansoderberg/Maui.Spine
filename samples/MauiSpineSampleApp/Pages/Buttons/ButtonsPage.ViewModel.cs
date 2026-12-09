namespace MauiSpineSampleApp.Pages.Buttons;

public partial class ButtonsPageViewModel : SampleViewModel
{
    [ObservableProperty]
    public partial string Log { get; set; } = "Tap a button or the card.";

    [RelayCommand]
    private void Press(string name) => Log = $"{name} at {DateTime.Now:HH:mm:ss}";
}
