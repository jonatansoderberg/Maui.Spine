namespace MyApp.Pages;

#if (Tabs)
[NavigableTab(Title = "Notes.Title", Icon = "List.svg", Order = 0)]
#else
[NavigableRegion(Title = "Notes.Title")]
#endif
public partial class NotesPage { public NotesPage() => InitializeComponent(); }
