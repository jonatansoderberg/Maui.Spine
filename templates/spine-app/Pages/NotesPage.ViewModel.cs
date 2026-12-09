using MyApp.Services;

namespace MyApp.Pages;

public partial class NotesPageViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;

    public NotesPageViewModel(INavigationService navigation, NoteStore store)
    {
        _navigation = navigation;

        // Runs when the page appears and is cancelled when the page is left. StateView shows where it is.
        Notes = Load(store.GetAllAsync, isEmpty: notes => notes.Count == 0);
    }

    public TaskState<IReadOnlyList<Note>> Notes { get; }

    // Back from a note: it may have been changed or deleted.
    public override Task OnAppearingAsync(NavigationDirection navigationDirection) =>
        navigationDirection == NavigationDirection.Back ? Notes.LoadAsync() : Task.CompletedTask;

    [RelayCommand]
    private Task Open(Note note) => _navigation.NavigateToAsync<NotePage, Note>(note);

    [PageAction("Notes.Add", Icon = "Plus.svg")]
    [RelayCommand]
    private async Task Add()
    {
        var result = await _navigation.NavigateToWithResultAsync<EditNoteSheet, Note>();

        if (result.IsSuccess)
            await Notes.LoadAsync();
    }

#if (!Tabs)
    [PageAction("Settings.Title", Icon = "Settings.svg", Order = -1)]
    [RelayCommand]
    private Task OpenSettings() => _navigation.NavigateToAsync<SettingsPage>();
#endif
}
