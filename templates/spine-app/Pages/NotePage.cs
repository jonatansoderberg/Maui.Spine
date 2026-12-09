using MyApp.Services;

namespace MyApp.Pages;

// No title here: it is the note's, set by the view model.
[NavigableRegion]
public partial class NotePage : INavigableWithParameter<Note> { public NotePage() => InitializeComponent(); }
