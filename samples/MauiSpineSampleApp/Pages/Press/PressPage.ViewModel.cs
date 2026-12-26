namespace MauiSpineSampleApp.Pages.Press;

public partial class PressPageViewModel(INavigationService navigation, SpineOptions options) : SampleViewModel
{
    // An app sets it once, in UseSpine. Here it can be changed while the app runs, to feel the difference.
    public bool FinishFirst
    {
        get => options.Press.FinishBeforeNavigation;
        set
        {
            options.Press.FinishBeforeNavigation = value;
            OnPropertyChanged();
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task Open() => navigation.NavigateToAsync<HeavyPage>();
}
