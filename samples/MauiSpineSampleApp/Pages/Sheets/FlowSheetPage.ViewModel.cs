namespace MauiSpineSampleApp.Pages.Sheets;

public partial class FlowSheetPageViewModel(INavigationService _navigation) : ViewModelBase
{
    public override Task OnAppearingAsync(NavigationDirection navigationDirection)
    {
        if (navigationDirection != NavigationDirection.Back)
            FlowSheetLog.Clear();

        FlowSheetLog.Add("step 1 appeared");
        return Task.CompletedTask;
    }

    public override Task OnDisappearingAsync(NavigationDirection navigationDirection)
    {
        FlowSheetLog.Add("step 1 disappeared");
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task Next() => _navigation.NavigateToAsync<FlowStepSheetPage>();
}

public partial class FlowStepSheetPageViewModel(INavigationService _navigation) : ViewModelBase
{
    public override Task OnAppearingAsync(NavigationDirection navigationDirection)
    {
        FlowSheetLog.Add("step 2 appeared");
        return Task.CompletedTask;
    }

    public override Task OnDisappearingAsync(NavigationDirection navigationDirection)
    {
        FlowSheetLog.Add("step 2 disappeared");
        return Task.CompletedTask;
    }

    // CloseAsync would go back to step 1: this page is not the sheet's only one.
    [RelayCommand]
    private Task Done() => _navigation.CloseSheetAsync();
}
