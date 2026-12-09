using MyApp.Services;
using Plugin.Maui.Spine.Common;

namespace MyApp.Pages;

public partial class EditNoteSheetViewModel : ViewModelBase, IReceivesNavigationParameter<Note>
{
    private readonly INavigationService _navigation;
    private readonly NoteStore _store;
    private readonly ISpineStrings _strings;
    private Note? _note;

    public EditNoteSheetViewModel(INavigationService navigation, NoteStore store, ISpineStrings strings)
    {
        _navigation = navigation;
        _store = store;
        _strings = strings;
        Title = strings["EditNote.New"];
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string NoteTitle { get; set; } = "";

    [ObservableProperty]
    public partial string Text { get; set; } = "";

    [ObservableProperty]
    public partial bool IsPinned { get; set; }

    public Task OnNavigationParameterAsync(Note note)
    {
        _note = note;
        Title = _strings["EditNote.Edit"];
        (NoteTitle, Text, IsPinned) = (note.Title, note.Text, note.IsPinned);
        return Task.CompletedTask;
    }

    private bool CanSave => !string.IsNullOrWhiteSpace(NoteTitle);

    private bool IsChanged =>
        (NoteTitle, Text, IsPinned) != (_note?.Title ?? "", _note?.Text ?? "", _note?.IsPinned ?? false);

    // A checkmark at the trailing end of the sheet's header; dimmed until there is a title.
    [PageAction("Common.Save", Role = PageActionRole.Confirm)]
    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        _note = new Note(_note?.Id ?? Guid.NewGuid(), NoteTitle.Trim(), Text.Trim(), IsPinned, DateTimeOffset.Now);
        (NoteTitle, Text) = (_note.Title, _note.Text);

        await _store.SaveAsync(_note);
        await _navigation.ReturnAsync(_note);
    }

    // An X at the leading end.
    [PageAction("Common.Cancel", Role = PageActionRole.Cancel)]
    [RelayCommand]
    private Task Cancel() => _navigation.BackAsync();

    // Asked before the sheet closes, by Cancel or by a swipe down: something typed is not thrown away unasked.
    public override async Task<bool> OnCloseRequestedAsync() =>
        !IsChanged || await _navigation.ShowConfirmAsync(
            _strings["EditNote.Discard.Title"], confirmText: _strings["EditNote.Discard"], isDestructive: true);
}
