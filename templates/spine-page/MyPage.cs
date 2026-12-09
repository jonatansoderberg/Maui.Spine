namespace MyApp.Pages;

// The title is a text or a key in the app's strings document.
#if (Kind == "sheet")
[NavigableSheet(Title = "MyPage")]
#elif (Kind == "tab")
[NavigableTab(Title = "MyPage", Icon = "Star.svg", Order = 10)]
#else
[NavigableRegion(Title = "MyPage")]
#endif
public partial class MyPage { public MyPage() => InitializeComponent(); }
