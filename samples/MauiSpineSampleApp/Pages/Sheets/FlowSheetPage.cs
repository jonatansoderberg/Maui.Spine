namespace MauiSpineSampleApp.Pages.Sheets;

[NavigableSheet(Title = "Step 1", AllowedDetents = [SheetDetent.FitContent])]
public partial class FlowSheetPage { public FlowSheetPage() => InitializeComponent(); }

[NavigableSheet(Title = "Step 2", AllowedDetents = [SheetDetent.FitContent])]
public partial class FlowStepSheetPage { public FlowStepSheetPage() => InitializeComponent(); }

/// <summary>What the flow's pages were told, for the Sheets page to show after the sheet has gone.</summary>
public static class FlowSheetLog
{
    public static string Text { get; private set; } = "Not opened yet";

    public static event Action? Changed;

    private static readonly List<string> _lines = [];

    public static void Clear() => _lines.Clear();

    public static void Add(string line)
    {
        _lines.Add(line);
        Text = string.Join(", ", _lines);
        Console.WriteLine($"[Showcase] flow sheet: {line}");
        Changed?.Invoke();
    }
}
