namespace MauiSpineSampleApp.Pages.Reference;

public partial class ReferencePageViewModel(INavigationService _navigation) : ViewModelBase
{
    public bool UseFade
    {
        get => SwitchableTransitions.UseFade;
        set => SwitchableTransitions.UseFade = value;
    }

    [RelayCommand]
    private Task OpenNotes() => _navigation.NavigateToAsync<MyApp.Pages.NotesPage>();
}
