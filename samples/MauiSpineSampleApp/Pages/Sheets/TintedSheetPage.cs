namespace MauiSpineSampleApp.Pages.Sheets;

[NavigableSheet(Title = "Its own background", AllowedDetents = [SheetDetent.FitContent])]
public partial class TintedSheetPage { public TintedSheetPage() => InitializeComponent(); }

public partial class TintedSheetPageViewModel : ViewModelBase;
