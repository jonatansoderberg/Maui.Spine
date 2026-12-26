namespace MauiSpineSampleApp.Pages.Fading;

public partial class FadingPageViewModel : SampleViewModel
{
    public IReadOnlyList<string> Rows { get; } = [.. Enumerable.Range(1, 28).Select(i => $"Course {i}")];

    public IReadOnlyList<string> Tags { get; } = ["All", "Short", "Medium", "Long", "Night", "Relay", "Open", "Family", "New this week"];

    [ObservableProperty]
    public partial double Length { get; set; } = 34;
}
