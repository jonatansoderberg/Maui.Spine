namespace MauiSpineSampleApp.Pages.Sheets;

public partial class SheetsPageViewModel : SampleViewModel
{
    private readonly INavigationService _navigation;

    public SheetsPageViewModel(INavigationService navigation)
    {
        _navigation = navigation;

        // This page stays shown under its sheets, so it hears what the flow's pages are told.
        WhileVisible(h => FlowSheetLog.Changed += h, h => FlowSheetLog.Changed -= h, () => FlowLog = FlowSheetLog.Text);
    }

    [RelayCommand] private async Task ShowDetents() => await _navigation.NavigateToAsync<SamplePage>();
    [RelayCommand] private async Task ShowCompact() => await _navigation.NavigateToAsync<SmallSheetPage>();
    [RelayCommand] private async Task ShowFullScreen() => await _navigation.NavigateToAsync<FullscreenSheetPage>();
    [RelayCommand] private async Task ShowBlurred() => await _navigation.NavigateToAsync<SimpleBottomSheetPage>();
    [RelayCommand] private async Task ShowEditSheet() => await _navigation.NavigateToAsync<EditSheetPage>();
    [RelayCommand] private async Task ShowLoginSheet() => await _navigation.NavigateToAsync<LoginSheetPage>();
    [RelayCommand] private async Task ShowFit() => await _navigation.NavigateToAsync<FitSheetPage>();
    [RelayCommand] private async Task ShowFlow() => await _navigation.NavigateToAsync<FlowSheetPage>();

    [ObservableProperty]
    public partial string FlowLog { get; set; } = FlowSheetLog.Text;

    [RelayCommand] private async Task ShowLateAction() => await _navigation.NavigateToAsync<LateActionSheet>();
}
