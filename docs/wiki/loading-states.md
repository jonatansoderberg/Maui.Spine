# Loading states: TaskState and StateView

Part of the main package, `Plugin.Maui.Spine`.

Almost every page loads something, and each one needs the same four states: loading, the content, an error with a way to retry, and "nothing here". `TaskState<T>` is one async load and where it is. `StateView` shows the page's content, or one of the other states in its place.

```csharp
public partial class CompetitionsPageViewModel : ViewModelBase
{
    public TaskState<IReadOnlyList<Competition>> Competitions { get; }

    public CompetitionsPageViewModel(ICompetitionsApi api)
    {
        // Runs when the page appears, cancelled when it is left.
        Competitions = Load(ct => api.GetCompetitionsAsync(ct), isEmpty: list => list.Count == 0);
    }
}
```

```xml
<StateView State="{Binding Competitions}">
    <CollectionView ItemsSource="{Binding Competitions.Value}" />
</StateView>
```

That is the whole page: a spinner while it loads, the list when it arrives, "Couldn't load" with the error's message and a **Try again** button if it fails, and "Nothing here yet" for an empty list. An empty state can have an icon, a title and a button, and a refresh that fails later keeps the list and says so in a line above it.

<p align="center">
  <img src="images/loading-states-light.png" width="220" alt="StateView showing the error state with the message and a Try again button, in the light theme">
  <img src="images/loading-states-dark.png" width="220" alt="A skeleton list driven by TaskState.IsLoading, in the dark theme">
</p>
<p align="center"><sub>The default error state; a skeleton from a placeholder in the dark theme</sub></p>

The Spine Showcase has a **Loading states** page with each case.

---

## Platforms

| Platform | Status |
|---|---|
| iOS | ✅ Supported |
| Android | ✅ Supported |
| Mac Catalyst | ✅ Supported, built but exercised less than iOS |
| Windows (WinUI 3) | ✅ Compiles in CI; not run on a device yet |

Plain MAUI views, no native code.

---

## The load and the page

`ViewModelBase.Load(load, isEmpty, placeholder)` makes a `TaskState<T>` that lives with the page:

| When | What happens |
|---|---|
| The page appears for the first time | The load runs, with a token from `PageLifetime`. |
| The page disappears (navigated away, sheet closed, tab left) | The running load is cancelled; the status goes back to where it was. |
| The page appears again | It loads again if it has nothing to show: never loaded, cancelled before its first result, or failed. A page that already shows a result is left as it is. |
| `LoadCommand` / `LoadAsync()` | Loads again with the page's lifetime: the retry button, pull to refresh, a refresh button. |

To refresh a page that already has a result each time it comes back, call it yourself:

```csharp
public override Task OnResumedAsync() => Competitions.LoadAsync();
```

A `TaskState<T>` made with `new` has no page. Call `LoadAsync(ct)` with your own token.

### Status

| `Status` | Meaning | `StateView` shows |
|---|---|---|
| `NotStarted` | Nothing loaded yet, nothing running | the loading state |
| `Loading` | The first load is running | the loading state, or the content under a skeleton when there is a placeholder |
| `Refreshing` | A load is running while the last result stays | the content |
| `Success` | The last load gave a result | the content |
| `Empty` | The result is empty by `isEmpty`, or the load failed with an `IEmptyResultException` and there is no earlier result | the empty state |
| `Error` | The load failed and there is no earlier result | the error state |

Rules:

- **The last load wins.** Starting a load cancels the one that is running, and a load that was replaced changes nothing.
- **A refresh keeps the result.** With a result on screen, a new load is `Refreshing`. If it fails, `Error` is set but the status stays `Success` or `Empty`, so the list does not disappear. `HasRefreshError` is then true until a load succeeds, and `StateView` draws a line above the content for it ([A refresh that fails](#a-refresh-that-fails)).
- **A cancellation is not an error.** It puts the status back where it was.
- **"Nothing to show" is not an error either.** An exception that implements `IEmptyResultException` (in `Plugin.Maui.Spine.Common`) gives `Empty`, not `Error`. `Error` still holds it, so the empty state can show the reason: `EmptyText="{Binding Story.ErrorMessage}"`. Spine.AI's `AIFeatureOffException` is one; a feature that is off or out of budget shows as empty, not with a retry.
- **When what is loaded changes** (a filter, a search term), call `Reset()` and then `LoadAsync()`. The old result is dropped and the page shows the loading state instead of refreshing stale content.
- The load runs on the thread that started it. From the page lifecycle and from commands that is the UI thread, so the properties are set there.

### Properties to bind

| Property | Use |
|---|---|
| `Value` | The content: the result, or the placeholder until there is one. |
| `Result` | The last successful result only. |
| `IsLoading` | Nothing to show yet (`NotStarted` or `Loading`). Drives a skeleton. |
| `IsRefreshing` | A load is running over a result. For `RefreshView.IsRefreshing`; setting it does nothing. |
| `HasRefreshError` | The last load failed over a result that stays on screen. True through the next load and until one succeeds. |
| `HasResult`, `HasError`, `Error`, `ErrorMessage` | The rest of the state, for pages that draw it themselves. |
| `LoadCommand` | Retry, refresh, pull to refresh. Runs alongside a running load and replaces it, so a `RefreshView` is never disabled by it. |

---

## StateView

The content is an ordinary child. It keeps the page's binding context, so it binds to `Competitions.Value` and reaches the page's commands directly. It is created once and hidden or shown, never rebuilt.

The loading, error and empty states are drawn from templates. Their binding context is the `TaskState`:

```xml
<StateView State="{Binding Forecast}">
    <StateView.ErrorTemplate>
        <DataTemplate x:DataType="TaskState">
            <VerticalStackLayout>
                <Label Text="{Binding ErrorMessage}" />
                <Button Text="Try once more" Command="{Binding LoadCommand}" />
            </VerticalStackLayout>
        </DataTemplate>
    </StateView.ErrorTemplate>
    <Label Text="{Binding Forecast.Value}" />
</StateView>
```

| Property | Default |
|---|---|
| `LoadingTemplate` | An `ActivityIndicator` in the app's accent, centred |
| `ErrorTemplate` | "Couldn't load", the error's message, a **Try again** button |
| `EmptyTemplate` | Spine's empty state, made of the five properties below |
| `EmptyIcon` | No icon. The file name of an SVG among the app's embedded SVG files (`"search.svg"`), drawn in the secondary text colour |
| `EmptyTitle` | No title. The main line, in the platform's title style |
| `EmptyText` | The line under the title, or the one line of the state when there is no title. With neither set: `Spine.State.Empty.Title` from the strings |
| `EmptyActionText`, `EmptyActionCommand`, `EmptyActionCommandParameter` | No button. One button under the text |
| `RefreshErrorText` | The line above the content when a refresh failed; `Spine.State.RefreshError` from the strings when unset |
| `ShowRefreshError` | `True`: a refresh that failed draws that line |

### The empty state

An empty state says what is missing and, when the user can do something about it, offers the one thing to do:

```xml
<StateView State="{Binding Competitors}"
           EmptyIcon="search.svg"
           EmptyTitle="No competitors"
           EmptyText="Nobody has entered this class yet."
           EmptyActionText="Add competitors"
           EmptyActionCommand="{Binding AddCompetitorsCommand}">
    <CollectionView ItemsSource="{Binding Competitors.Value}" />
</StateView>
```

Every part is optional. `EmptyText` alone is the one centred line the state always was, and with nothing set it reads "Nothing here yet". The parts are stacked and centred as the platform does it: the icon, the title in the platform's title size (bold on iOS, regular on Android), the text in the secondary tone, and a quiet button (text in the accent on iOS and the Mac, a tonal button on Android and Windows). The button's command is bound on the `StateView`, so it has the page's binding context, not the `TaskState`. The error state's **Try again** has the same button style.

A state that needs more than this (two buttons, a picture) is an `EmptyTemplate`.

<p align="center">
  <img src="images/loading-states-empty.png" width="640" alt="The empty state with icon, title, text and a button, the empty state with a text only, the error state, and a list with the line Couldn't refresh above it, on iOS (light) and Android (dark)">
</p>
<p align="center"><sub>Empty with every part, empty with a text only, a first load that failed, and a refresh that failed over the list</sub></p>

### A refresh that fails

A refresh that fails keeps the list. `StateView` then draws one line above its content, a small warning symbol and "Couldn't refresh" in the secondary text colour, and it stays, through the next attempt too, until a load succeeds. It has no button: the way to try again is the page's own, a pull to refresh. Nothing covers the list, and nothing is dismissed.

```xml
<!-- Other words, or the exception's message -->
<StateView State="{Binding People}" RefreshErrorText="Offline. Showing what was loaded earlier." />
<StateView State="{Binding People}" RefreshErrorText="{Binding People.ErrorMessage}" />

<!-- No line: the page shows People.HasRefreshError in its own way -->
<StateView State="{Binding People}" ShowRefreshError="False" />
```

- On a page whose list scrolls under the header bar, the line sits under the bar and the list starts below the line. While the line shows, the list does not scroll under the bar.
- When the `StateView` reaches the page's sides, the line starts at the page margin, as the rows of a list with `SafeArea.PageMargin` do. Inside a card or a padded layout it starts where the view does.
- The line also shows over the empty state, when the refresh of an empty list failed.
- The line comes and goes a moment after the load has ended (0.6 s on iOS and the Mac after a refresh), once the refresh control has let go of the list.

A template that is not set on the view comes from the application resources, keyed `DefaultStateViewLoadingTemplate`, `DefaultStateViewErrorTemplate` and `DefaultStateViewEmptyTemplate`. That gives one look across the app:

```xml
<!-- App.xaml -->
<DataTemplate x:Key="DefaultStateViewErrorTemplate" x:DataType="TaskState">
    …
</DataTemplate>
```

The default text uses these keys, in English and Swedish. An app overrides them in its own strings (see [Strings](strings.md)):

| Key | English |
|---|---|
| `Spine.State.Loading` | Loading (the spinner's screen-reader description) |
| `Spine.State.Error.Title` | Couldn't load |
| `Spine.State.Error.Retry` | Try again |
| `Spine.State.Empty.Title` | Nothing here yet |
| `Spine.State.RefreshError` | Couldn't refresh |

The default error state shows the exception's message. A failure the user cannot see is a failure no one reports, so write messages your services throw with that in mind.

---

## Skeletons

With a `placeholder`, the content is shown from the start and the loading state is not. Bind [`Skeleton.IsActive`](shimmer.md) to `IsLoading` and the placeholder rows are drawn as a skeleton with the height the loaded list will have. When the result arrives, the same view shows it, so nothing jumps:

```csharp
People = Load(ct => api.GetPeopleAsync(ct),
    placeholder: () => [.. Enumerable.Repeat(Person.Empty, 4)]);
```

```xml
<StateView State="{Binding People}">
    <VerticalStackLayout Skeleton.IsActive="{Binding People.IsLoading}"
                         BindableLayout.ItemsSource="{Binding People.Value}">
        …
    </VerticalStackLayout>
</StateView>
```

In a `CollectionView` each row draws its own skeleton, since the list makes its rows as it needs them. Put `Skeleton.IsActive` on the root of the item template and bind it to the page's state with `{PageBinding}`:

```xml
<StateView State="{Binding People}">
    <CollectionView ItemsSource="{Binding People.Value}" SafeArea.PageMargin="True">
        <CollectionView.ItemTemplate>
            <DataTemplate x:DataType="Person">
                <VerticalStackLayout Padding="0,10" Spacing="2"
                                     Skeleton.IsActive="{PageBinding People.IsLoading}">
                    <Label Text="{Binding Name}" />
                    <Label Text="{Binding Role}" Skeleton.Width="0.4" />
                </VerticalStackLayout>
            </DataTemplate>
        </CollectionView.ItemTemplate>
    </CollectionView>
</StateView>
```

The placeholder rows are the row template with empty items, so the skeleton has the row's own heights and there is no second template to keep in step. Spine has no ready-made skeleton rows for that reason.

`StateView` does not set `Skeleton.IsActive` itself. The skeleton is in `Plugin.Maui.Spine.Controls.Shimmer`, which depends on the main package and not the other way round. `IsLoading` is false while `Refreshing`, so a refresh keeps the real content on screen.

## Pull to refresh

```xml
<StateView State="{Binding People}">
    <RefreshView IsRefreshing="{Binding People.IsRefreshing}" Command="{Binding People.LoadCommand}">
        <CollectionView ItemsSource="{Binding People.Value}" />
    </RefreshView>
</StateView>
```

The spinner of the `RefreshView` follows `IsRefreshing`. A pull before there is any result is an ordinary load, and `StateView` shows its loading state. A pull that fails leaves the list and the line of [A refresh that fails](#a-refresh-that-fails); the next pull that succeeds takes the line away.

---

## Implementation notes

- `TaskState` has no MAUI types; `tests/Plugin.Maui.Spine.Core.Tests` compiles it in and tests the rules above on `net10.0`.
- `StateView` is a `ContentView` with its own `ControlTemplate`: a `Grid` with a `ContentPresenter` for the content and a host for the state view. It listens to the state between `Loaded` and `Unloaded`, so a page that is gone is not kept alive by a view model that outlives it.
- The state views are created the first time they are needed and kept.
- The refresh error line is a row of the `StateView`'s own above the content, not an overlay. When the content holds the page's scroll view with a top scroll inset (a list under a floating header bar), the line takes that inset as its top padding and the scroll view gives it up while the line shows (`SafeArea.TopTaken`, internal), so the line is not behind the bar and there is no gap of the bar's height between it and the first row.
- On iOS a `UIRefreshControl` adds its height to the list's content inset while it refreshes and takes it away when it ends, then animates the list back to its top. An inset changed in between is left wrong, so the line waits for the refresh to be over.
