using MyApp.Services;
using Plugin.Maui.Spine.Common;

namespace MyApp.Pages;

public partial class NotePageViewModel(INavigationService _navigation, NoteStore _store, ISpineStrings _strings)
    : ViewModelBase, IReceivesNavigationParameter<Note>
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Changed))]
    public partial Note? Note { get; set; }

    public string Changed => Note?.Changed.ToLocalTime().ToString("f", _strings.Culture) ?? "";

    // Before the page appears, with what the list handed over.
    public Task OnNavigationParameterAsync(Note note)
    {
        Note = note;
        Title = note.Title;
        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task Edit()
    {
        var result = await _navigation.NavigateToWithResultAsync<EditNoteSheet, Note, Note>(Note!);

        if (result is { IsSuccess: true, Value: { } saved })
            await OnNavigationParameterAsync(saved);
    }

    [RelayCommand]
    private async Task Delete()
    {
        var confirmed = await _navigation.ShowConfirmAsync(
            _strings["Note.Delete.Title"], _strings["Note.Delete.Message"],
            confirmText: _strings["Note.Delete"], isDestructive: true);

        if (!confirmed)
            return;

        await _store.DeleteAsync(Note!.Id);
        await _navigation.BackAsync();
    }
}
