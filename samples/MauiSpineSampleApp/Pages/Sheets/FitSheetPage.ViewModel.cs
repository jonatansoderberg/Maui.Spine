using System.Collections.ObjectModel;

namespace MauiSpineSampleApp.Pages.Sheets;

public partial class FitSheetPageViewModel : ViewModelBase
{
    public ObservableCollection<string> Lines { get; } = ["Line 1", "Line 2"];

    [RelayCommand]
    private void AddLine() => Lines.Add($"Line {Lines.Count + 1}");

    [RelayCommand]
    private void RemoveLine()
    {
        if (Lines.Count > 0)
            Lines.RemoveAt(Lines.Count - 1);
    }
}
