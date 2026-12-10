# Navigation Results

A page can return a typed result to its caller. The caller `await`s the navigation and inspects the `NavigationResult<TResult>` when the page closes — whether via an explicit confirmation or by being dismissed.

<p align="center">
  <img src="images/sheet-fullscreen.png" width="210" alt="The sheet that returns a result">
  <img src="images/navigation-result.png" width="210" alt="The caller showing "Result: Confirmed!" after the sheet closed">
</p>
<p align="center"><sub>A full-screen sheet returns a result; the caller awaits it and shows it</sub></p>

Getting a result requires changes on both sides:

1. The target page declares it produces a result by implementing `INavigableWithResult<TResult>`.
2. The target ViewModel calls `INavigationService.ReturnAsync(result)` to deliver the result.
3. The caller uses `NavigateToWithResultAsync<TPage, TResult>()` and checks the returned `NavigationResult<TResult>`.

## Platforms

iOS, Android, Mac Catalyst and Windows.

## Step 1 — Define the result type

```csharp
public sealed record ConfirmPageResult(string Message);
```

## Step 2 — Declare the page as returning a result

Implement `INavigableWithResult<TResult>` on the page code-behind:

```csharp
namespace MyApp.Pages;

[NavigableSheet(
    Title = "Confirm Action",
    BackgroundPageOverlay = BackgroundPageOverlay.Dimmed,
    AllowedDetents = [SheetDetent.FullScreen])]
public partial class ConfirmPage : INavigableWithResult<ConfirmPageResult>
{
    public ConfirmPage() => InitializeComponent();
}
```

## Step 3 — Return the result from the ViewModel

Call `ReturnAsync` to deliver the result and close the page. A `null` result is still a result: the caller gets `IsSuccess = true` with a `null` value. Call `CloseAsync` (or `BackAsync`, or let the user dismiss) for a "canceled" outcome:

```csharp
namespace MyApp.Pages;

public partial class ConfirmPageViewModel(INavigationService _navigation) : ViewModelBase
{
    [RelayCommand]
    private async Task Confirm() =>
        await _navigation.ReturnAsync(new ConfirmPageResult("Confirmed!"));

    [RelayCommand]
    private async Task Cancel() =>
        await _navigation.BackAsync();
}
```

## Step 4 — Await the result in the caller

```csharp
[RelayCommand]
private async Task ShowConfirmWithResult()
{
    var result = await _navigation.NavigateToWithResultAsync<ConfirmPage, ConfirmPageResult>();

    if (result is { IsSuccess: true, Value: not null and var value })
    {
        // Page returned an explicit result
        StatusText = $"Result: {value.Message}";
    }
    else
    {
        // Page was dismissed without calling ReturnAsync
        StatusText = "Canceled";
    }
}
```

## Combining parameters and results

A page can accept both a navigation parameter and return a result by implementing both interfaces:

```csharp
[NavigableSheet(Title = "Edit Item")]
public partial class EditItemSheet :
    INavigableWithParameter<Item>,
    INavigableWithResult<Item>
{
    public EditItemSheet() => InitializeComponent();
}
```

```csharp
public partial class EditItemSheetViewModel(INavigationService _navigation) : ViewModelBase,
    IReceivesNavigationParameter<Item>
{
    [ObservableProperty] public partial string? Name { get; set; }

    public Task OnNavigationParameterAsync(Item param)
    {
        Name = param.Name;
        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task Save() =>
        await _navigation.ReturnAsync(new Item(Name!));
}
```

Navigate with both in a single call, using the three-type-argument overload:

```csharp
var result = await _navigation
    .NavigateToWithResultAsync<EditItemSheet, Item, Item>(item);
```

The type arguments are the page, the parameter type, and the result type. The parameter reaches
the ViewModel through `IReceivesNavigationParameter<TParam>` before `OnAppearingAsync`, exactly
as with `NavigateToAsync<TPage, TParam>`.

This is the shape most picker sheets need: "here is the context, tell me what the user chose".

```csharp
public sealed record ComparisonRequest(CompetitionId Competition, string Class, PersonId Exclude);

[NavigableSheet(Title = "Compare runner")]
public partial class CompareRunnerSheet :
    INavigableWithParameter<ComparisonRequest>,
    INavigableWithResult<PersonId>
{
    public CompareRunnerSheet() => InitializeComponent();
}
```

```csharp
var result = await _navigation
    .NavigateToWithResultAsync<CompareRunnerSheet, ComparisonRequest, PersonId>(
        new ComparisonRequest(competition, myClass, me));

if (result is { IsSuccess: true, Value: { } target })
    Compare(target);
```

## Reference

### `NavigationResult<TResult>` properties

| Property | Type | Description |
|---|---|---|
| `IsSuccess` | `bool` | `true` when `ReturnAsync` was called (even with `null`); `false` when the page was dismissed, or closed with `CloseAsync` or `BackAsync` |
| `Value` | `TResult?` | The result value when `IsSuccess` is `true`; `default` otherwise |
