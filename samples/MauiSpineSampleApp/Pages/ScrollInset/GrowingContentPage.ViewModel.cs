using System.Collections.ObjectModel;

namespace MauiSpineSampleApp.Pages.ScrollInset;

/// <summary>
/// A ScrollView page whose sections come one at a time, as a settings page's sections appear once its data has
/// loaded. Whatever the count, the page scrolls far enough to show its last section clear of the header bar (#911).
/// </summary>
public partial class GrowingContentPageViewModel : SampleViewModel
{
    public ObservableCollection<string> Sections { get; } = ["Section 1"];

    public string Count => Sections.Count == 1 ? "1 section" : $"{Sections.Count} sections";

    [PageAction("Add a section", Icon = "plus.svg", Order = 0)]
    [RelayCommand]
    private void Add()
    {
        Sections.Add($"Section {Sections.Count + 1}");
        OnPropertyChanged(nameof(Count));
    }

    [PageAction("Remove a section", Icon = "minus.svg", Order = 1)]
    [RelayCommand]
    private void Remove()
    {
        if (Sections.Count <= 1) return;
        Sections.RemoveAt(Sections.Count - 1);
        OnPropertyChanged(nameof(Count));
    }
}
