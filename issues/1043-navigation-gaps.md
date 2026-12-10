# Issue #1043 — Navigation gaps: search behind a header-bar button, a tab switch with a parameter and a way back, a view-side appearing hook (D12)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1043
**Branch:** issue/1043-navigation-gaps
**Status:** Completed

## Plan

Step D12 of `docs/plans/out-of-the-box.md`, all three parts as decided.

1. **Search behind a button.** A `[PageSearch]` option. The mechanism is already there: a hidden field whose search is started from code shows until the search ends (`PageSearch.ShownForSearch`), and on iPad and the Mac it opens from the trailing end of the bar. What a page writes today is the button, the hiding of the field and the hiding of the button while the field shows. Make that a placement, `SearchPlacement.Button`, and let Spine keep the button.
2. **A tab switch with a parameter and a way back.** `NavigateToAsync<TPage, TParam>` to a tab page already switches and delivers the parameter; give it the name that says so, `SwitchToTabAsync<TPage, TParam>`, and remember the tab every switch made in code leaves, so the page switched to can go back without being handed the tab.
3. **A view-side hook.** `OnAppearing` and `OnDisappearing` on `SpinePage<TViewModel>`, raised where the view model's own calls are, so they share the once-per-appearance rule.

## Changes

- `SearchPlacement.Button`. `ViewModelBase.SyncSearchButton` keeps a page action for a search with that placement: a magnifier (`search.svg`, a new built-in glyph), described as `Spine.Header.Search` (*Search* / *Sök*), whose command sets `Search.IsActive = true` and whose `IsVisible` follows `!Search.IsVisible`. The field is hidden at rest. `PageActionDiscovery.Populate` moves the button after the page's declared actions, so it is the innermost trailing button and the field on iPad and the Mac opens where it was. Changing `Placement` at run time adds or removes the button. Not on Windows, where the field is in the title bar.
- `SearchLayoutRules.Resolve`: `Button` goes where `Automatic` does once the field shows.
- `INavigationService.SwitchToTabAsync<TPage, TParam>(param)`, `CanReturnToTab` and `ReturnToTabAsync()`. `TabReturn` (internal) holds the tab a switch in code left and the tab it went to; `SwitchToTabCoreAsync` records every switch made in code.
- `SpinePage<TViewModel>.OnAppearing` / `OnDisappearing(NavigationDirection)`, through two internal events of `ViewModelBase` raised in `SendAppearingAsync` and `SendDisappearingAsync` right before the view model's own calls.
- Showcase: *Search › Behind a button* (a page of its own, `SearchButtonPage`), *Page lifetime › The view's own hook*, and the script steps `searchbutton` and `search` / `search:end`.
- Tests: `TabReturnTests` (6), one more case in `SearchLayoutRulesTests`.
- Wiki: `search.md` (Behind a button), `tab-host.md` (Opening another tab with something to show), `page-pattern.md` (The view's own appearing and disappearing), `upgrading.md`; the page skill; the plan.

## Decisions

- **A placement, not a boolean.** `Placement = SearchPlacement.Button` reads as the third answer to "where is the search", beside `Automatic` and `Top`, and cannot be combined with `Top` into something that means nothing.
- **Spine's button is a page action**, so it gets the header bar's look, glass and menu overflow like any other, and a page can find and move it in `PageActions` if it has to. It is added last: the page's own actions keep their places.
- **Every switch made in code is remembered, not only the one with a parameter.** A page that switches with the plain `SwitchToTabAsync<TPage>()` gets the same way back. A switch the user makes in the tab bar is not remembered and does not erase what is: the way back is offered only while the tab that was switched to is shown.
- **`ReturnToTabAsync`, used once.** After going back there is no "forward"; a second switch in code replaces the first.
- **The view's hooks are synchronous and run before the view model's.** A view that wants to wait for data binds to it; the hook is for the moment the page is shown.
- **No unit tests for the search button or the hooks**: both need MAUI types the test projects do not load. The button was checked on the iPhone simulator and the Android emulator, the hook on the simulator. The Showcase has no tab host, so the tab part is covered by `TabReturnTests` and by reading the code path, which is the one `NavigateToAsync<TPage, TParam>` already used for a tab page.
