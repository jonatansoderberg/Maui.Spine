# Issue #1035 — StateView: an empty state with icon, title and action; a line when a refresh fails (D6)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1035
**Branch:** issue/1035-stateview-empty-and-refresh-error
**Status:** Completed

## Plan

Step D6 of `docs/plans/out-of-the-box.md`. Decided: the empty state gets an icon, a title, a text and one action; a refresh that fails with a result on screen draws a discreet line above the list (not a banner over it, no button) that stays until a load succeeds; no row-skeleton presets, a `CollectionView` skeleton sample in the wiki.

- `TaskState.HasRefreshError`: the last load failed and an earlier result stays. Tests for when it turns on and off.
- `StateView`: `EmptyIcon`, `EmptyTitle`, `EmptyText` (exists), `EmptyActionText`, `EmptyActionCommand`, `EmptyActionCommandParameter`; `RefreshErrorText`, `ShowRefreshError`. The line is a row of the view's own above the content.
- Strings: `Spine.State.RefreshError` in English and Swedish.
- Showcase: a list page that fills the page, with a menu that forces each state.
- Wiki, `upgrading.md`, the plan, the page skill.

## Changes

- `Core/TaskState.cs`: `HasRefreshError` (`Error is not null && HasResult`), notified with `Error` and `HasResult`.
- `Presentation/StateView.cs`: the default empty state is a centred stack of icon (48, 36 on the Mac, secondary text colour), title (`SpineTextStyle.Title`), text and a button; each part shows when its property is set. The control template is a two-row grid, the refresh error line in the first row. The retry button of the error state and the empty state's button share one role style (`Plain` on iOS and the Mac, `Tonal` on Android and Windows).
- `Extensions/SafeArea.cs`: internal `TopTaken` and `PageTopInset`. While the line shows above the page's scroll view, the scroll view gives up its top inset and the line takes it as top padding, so the line is below a floating header bar and the list starts right under the line.
- `Resources/Strings`: `Spine.State.RefreshError` ("Couldn't refresh", "Det gick inte att uppdatera").
- Tests: five in `TaskStateTests` (a first failure is not a refresh error; a failed refresh is one through the next attempt and until a success; over an empty result; a cancelled refresh is not; `Reset` clears it).
- Showcase: `Pages/State/StateListPage` (a `CollectionView` in a `RefreshView` in a `StateView`, skeleton rows from a placeholder, a header menu that forces the list, empty, empty with a text only, a first load that fails and a refresh that fails); the Loading states page's first example has the full empty state and a link to the list page, and its hand-made "Could not refresh" label is gone. Scripted steps `statelist`, `state:<name>` and `statetour`; a Debug build on Android takes the script as launch extras (`--es page`, `--es do`, `--es theme`), since adb cannot set an app's environment.
- Docs: `loading-states.md` (the empty state, a refresh that fails, the `CollectionView` skeleton, a picture), `shimmer.md`, `upgrading.md`, `control-conventions.md`, the plan, the `spine-page` skill.

## Decisions

- **`EmptyText` keeps its name** and is the line under `EmptyTitle` when there is one. The conventions would call that line `Detail`, but `EmptyText` exists, and alone it is the whole state's text.
- **The line waits for the refresh to end.** On iOS a `UIRefreshControl` adds its height to the list's content inset while refreshing and subtracts it when it ends, then animates the list to its top. Handing the top inset over in the same turn left the inset 60 points short and the list scrolled under the bar (seen on the simulator). The line comes and goes in a later turn, 0.6 s after a refresh on iOS and the Mac.
- **Side margin by geometry.** The line starts at the page margin when the `StateView` reaches the page's sides, and at the view's edge otherwise (a card). No property for it.
- **No button on the line**, as decided: the retry is the page's pull to refresh. `ShowRefreshError="False"` for a page that shows the failure in its own way.
- **The buttons of the sample are a header menu**, not buttons on the page: the list has to fill the page for the header bar to float over it, which is the case the line has to get right, and the menu stays when a state takes the list's place.
- **The retry button got a role style** with the new action button, so the two states look alike; the conventions page asks for it. An app's implicit `Button` style still applies under it.
- **Found, not changed:** MAUI's `RefreshView` runs its command when `IsRefreshing` turns true, so a load started in code over a list (`LoadAsync()`) is started a second time through `IsRefreshing="{Binding X.IsRefreshing}" Command="{Binding X.LoadCommand}"`, and the second replaces the first. One request is wasted per programmatic refresh.
- **Not done:** `StateView` still replaces its whole content, so a header inside the list goes away with the list in the empty and error states. Not run on the Mac (it builds) or on Windows.
