namespace MyApp.Pages;

#if (Tabs)
[NavigableTab(Title = "Settings.Title", Icon = "Settings.svg", Order = 1)]
#else
[NavigableRegion(Title = "Settings.Title")]
#endif
public partial class SettingsPage { public SettingsPage() => InitializeComponent(); }
