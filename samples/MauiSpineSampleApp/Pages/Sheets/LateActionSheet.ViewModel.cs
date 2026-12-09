namespace MauiSpineSampleApp.Pages.Sheets;

public partial class LateActionSheetViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Status { get; set; } = "Loading…";

    // A sheet comes up when OnAppearingAsync has finished, so the loading is started here and not awaited.
    public override Task OnAppearingAsync(NavigationDirection navigationDirection)
    {
        _ = LoadAsync();
        return base.OnAppearingAsync(navigationDirection);
    }

    // Shown only once there is something to share, the way a scanner shows its torch once the camera has started
    private async Task LoadAsync()
    {
        try
        {
            await Task.Delay(300, PageLifetime);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        PageActions.First(a => a.Command == ShareCommand).IsVisible = true;
        Status = "Ready to share.";
    }

    [PageAction(Icon = "share.svg", IsVisible = false)]
    [RelayCommand]
    private void Share() => Status = "Shared.";
}
