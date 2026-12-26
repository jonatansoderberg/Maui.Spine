namespace MauiSpineSampleApp.Pages.State;

/// <summary>A list page whose buttons force each state of its load: the list, empty, a first load that fails, and a refresh that fails.</summary>
public partial class StateListPageViewModel : SampleViewModel
{
    private static readonly PersonLine[] All =
    [
        .. Enumerable.Range(1, 24).Select(i => new PersonLine($"Competitor {i}", i % 3 == 0 ? "Not started" : $"Starts at 10:{i:00}")),
    ];

    private bool _fail;
    private bool _failRefresh;
    private bool _empty;

    /// <summary>The page on screen, for the Showcase's scripted steps.</summary>
    internal static StateListPageViewModel? Current { get; private set; }

    public StateListPageViewModel()
    {
        WhileVisible(() => Current = this, () => Current = null);

        People = Load(async ct =>
        {
            await Task.Delay(1500, ct);

            // One failure: the pull to refresh after it succeeds and takes the line away.
            if (_failRefresh)
            {
                _failRefresh = false;
                throw new HttpRequestException("The connection was lost");
            }

            if (_fail)
                throw new HttpRequestException("The connection was lost");

            return _empty ? [] : (IReadOnlyList<PersonLine>)All;
        }, isEmpty: list => list.Count == 0,
           // Eight empty rows until the real ones arrive: each draws itself as a skeleton.
           placeholder: () => [.. Enumerable.Repeat(new PersonLine("", ""), 8)]);

        ShowFullEmpty();

        // In the header bar, so the buttons stay when a state takes the list's place and the list fills the page.
        PageActions.Add(new PageAction("States",
        [
            new MenuAction("The list", null, ShowCommand) { CommandParameter = "List" },
            new MenuAction("Empty", null, ShowCommand) { CommandParameter = "Empty" },
            new MenuAction("Empty, text only", null, ShowCommand) { CommandParameter = "EmptyText" },
            new MenuAction("A first load that fails", null, ShowCommand) { CommandParameter = "Error" },
            new MenuAction("A refresh that fails", null, ShowCommand) { CommandParameter = "RefreshError" },
        ]) { Icon = "more.svg", Description = "Force a state" });
    }

    public TaskState<IReadOnlyList<PersonLine>> People { get; }

    [ObservableProperty]
    public partial string? EmptyIcon { get; set; }

    [ObservableProperty]
    public partial string? EmptyTitle { get; set; }

    [ObservableProperty]
    public partial string? EmptyText { get; set; }

    [ObservableProperty]
    public partial string? EmptyActionText { get; set; }

    /// <summary>List, Empty, EmptyText, Error or RefreshError.</summary>
    [RelayCommand]
    internal async Task Show(string what)
    {
        // For a check from a script: the next load fails, whoever starts it (a pull to refresh).
        if (what == "FailNext")
        {
            _failRefresh = true;
            return;
        }

        if (what == "RefreshError")
        {
            // A refresh fails only over a result: load the list first when the page shows something else.
            if (!People.HasResult || People.Status != TaskStateStatus.Success)
                await LoadFromScratch(fail: false, empty: false);

            _failRefresh = true;
            await People.LoadAsync();
            return;
        }

        if (what == "EmptyText")
            (EmptyIcon, EmptyTitle, EmptyText, EmptyActionText) = (null, null, "No competitors today", null);
        else
            ShowFullEmpty();

        await LoadFromScratch(fail: what == "Error", empty: what is "Empty" or "EmptyText");
    }

    [RelayCommand]
    private Task AddCompetitors() => LoadFromScratch(fail: false, empty: false);

    private void ShowFullEmpty() =>
        (EmptyIcon, EmptyTitle, EmptyText, EmptyActionText) =
            ("search.svg", "No competitors", "Nobody has entered this class yet.", "Add competitors");

    private Task LoadFromScratch(bool fail, bool empty)
    {
        (_fail, _empty) = (fail, empty);
        People.Reset();
        return People.LoadAsync();
    }
}

public sealed record PersonLine(string Name, string Detail);
