using MyApp.Services;

namespace MyApp.Pages;

// Opened with a note to edit it, without one to write a new one. Either way the saved note is the result.
[NavigableSheet(AllowedDetents = [SheetDetent.Expanded])]
public partial class EditNoteSheet : INavigableWithParameter<Note>, INavigableWithResult<Note>
{
    public EditNoteSheet() => InitializeComponent();
}
