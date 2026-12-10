# Issue #1041 — Sheets: the page's disappearing call when a sheet closes, a control behind a sheet after a theme change, closing a sheet from any of its pages (D11)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1041
**Branch:** issue/1041-sheets-disappearing-theme-close
**Status:** Completed

## Plan

Step D11 of `docs/plans/out-of-the-box.md`. Prove each fault, then fix it; add a way to close a sheet from any page of a flow in it.

- A sample that shows what a sheet's pages are told: a two-page flow in a sheet whose pages log their appearing and disappearing to the page under the sheet and to the console.
- Run it before any fix: closed by a call, by the X; a theme change with the sheet open.
- Fix what it shows, run it again, on the iPhone simulator and the Mac.

## Seen before the fixes (iPhone 17 Pro simulator, iOS 26.4)

- **No disappearing call, for any way of closing.** The flow's first page logged "step 1 appeared" and nothing more, closed by `CloseAsync`. The code has no call at all: a region page is told by the navigation that covers or pops it, a tab page by the tab host, and a sheet's page by nobody. Its lifetime ended only when the next sheet replaced it in the sheet's region (`ForgetAppearance`), so a `Poll` of a closed sheet went on until then.
- **The segmented control behind the sheet.** Light theme, sheet open, theme to dark, sheet closed: the control kept a white thumb and near-black labels on the dark page. A theme change with no sheet open was right. The control's trait collection said `Light`, and so did every view up to the page's view controller, whose `OverrideUserInterfaceStyle` was `Light`: MAUI gives a new `UserAppTheme` to the topmost view controller only, and with a sheet up that is the sheet.

## Changes

- `Presentation/BottomSheetCoordinator.cs`: when the presented sheet's task completes, the sheet's region is told (`SendSheetClosed`). The search of the sheet's page ended there before; the disappearing call does that now.
- `Presentation/NavigationRegionViewModel.cs`: `SendSheetClosed()` sends the showing page its disappearing (`NavigationDirection.Back`) and gives a page under it that still waits for a result the cancelled outcome and its `OnDismissedAsync`.
- `Core/ViewModelBase.cs`: a page that is not showing ignores a second disappearing call, and `ForgetAppearance` does nothing for a page that has been told already, so unsubscribes run once.
- `Services/ThemeService.cs` (iOS, Mac Catalyst): at every `RequestedThemeChanged` each window's root view controller gets the theme's `UIUserInterfaceStyle`.
- `Core/INavigationService.cs`, `Services/NavigationService.cs`: `CloseSheetAsync()`.
- Sample app: "A flow in a sheet" on the Bottom sheets page (`FlowSheetPage`, `FlowStepSheetPage`, a log line under the button); script steps `sheet:Flow`, `sheet:FlowStep`, `closesheet` and `styles`.
- Docs: `sheets.md` (closing a flow, the table of the three calls, the lifecycle), `theming.md`, `upgrading.md`, the plan, the `spine-page` skill.

## Seen after the fixes

- iPhone simulator: closed by `CloseAsync`: "step 1 appeared, step 1 disappeared". Closed by a tap on the X: the same. Two pages, then `CloseSheetAsync` from the second: "step 1 appeared, step 2 appeared, step 1 disappeared, step 2 disappeared", the sheet gone and the page under it showing the line. Theme to dark with the sheet open: the segmented control behind it is dark at once and after the sheet has closed; its trait collection says `Dark`.
- Mac Catalyst (the app's log; the display was asleep, so there are no pictures): the same lines for `CloseAsync` and for `CloseSheetAsync` from the second page. The new script step `styles` prints the UIKit style of the window's root view controller, the sheet's view controller and the segmented control under the sheet: all three `Light`, then all three `Dark` after a theme change with the sheet open, `Dark` after it closed, and all three `Light` again after a change back under a second sheet. So an open sheet follows a theme change on the Mac, as #1027 left it, and the page under it does now.

## Decisions

- **`CloseSheetAsync`, not `CloseAllSheetsAsync`.** The plan's working name assumed sheets over sheets. Spine has one sheet with a stack of pages (a sheet page opened from a sheet is pushed into it, #148), so there is one sheet to close, and the name says which thing goes: `CloseAsync` closes the page, `CloseSheetAsync` the sheet.
- **It returns when the sheet has gone**, unlike `CloseAsync`, which returns when the sheet is on its way out. The call is for "done, now go on", and a page opened into a sheet that is still closing was a known trap (the navigation service waits the same way before it shows a region page from a sheet).
- **The disappearing call comes when the sheet has gone, not before.** A swipe and a tap outside have no "before", and one moment for every way of closing is worth more than an early call for two of them. The wiki said "just before the sheet closes"; it now says what happens.
- **The first page's pending result is left to the one who opened the sheet**, which already watches for the dismissal on another thread; sweeping it here too would race with that. Pages pushed into the sheet had no watcher, so a flow closed from a later page left an earlier page's caller waiting for ever.
- **The style goes on each window's root view controller, not on the window.** MAUI's stale override sits on the root view controller, and a view controller's own override wins over its window's.
- **No unit tests.** The navigation service, the region view model and `ViewModelBase` need MAUI, which the test projects (plain .NET) cannot reference; there are no navigation tests to extend. The sample's log line and its console lines are the check.
- **Not checked:** Windows (not built here), a tab host (the sample app has none), Android beyond the build at the time of the pull request.
