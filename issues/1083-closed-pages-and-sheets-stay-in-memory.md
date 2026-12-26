# Issue #1083 — Closed pages and sheets stay in memory

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1083
**Branch:** issue/1083-closed-pages-and-sheets-stay-in-memory
**Status:** Completed

## Plan

1. A check that shows the leak: open and close every page of the Showcase, collect, and say which pages are left and
   what holds them, by a walk from the static fields and, on Apple, from the objects native code holds.
2. Mend the causes in Spine one at a time, the check after each.
3. Mend the Showcase's own pages where they subscribe to something that lives as long as the app.

Nothing in the public API changes. A page with `Lifetime` other than transient, and the root of a tab, is left alone.

## Changes

What held the pages, and what was done:

- **The title row's `MultiBinding`** (`PagePresenter`), set anew for each page; MAUI never lets go of the one replaced.
  The presenter follows the region's action slots itself, in `ApplyTitleSlots`.
- **The handlers of a popped page.** New `ClosedPage.LetGo`: once the page has left the window its handlers are
  disconnected, after a pop, `PopToAsync`, `ResetAsync` and a closed sheet or lightbox.
- **The sheets' region** lives as long as the app and kept the last sheet's page. `NavigationRegionViewModel.Empty` takes
  it out when the sheet has closed and no other is on its way in.
- **The region of a lightbox over a sheet** is made for each one, and `SoftKeyboard.Changed`, the insets and, on the Mac,
  `ViewModelBase.WindowFitter` held it. `NavigationRegion.Close` unsubscribes.
- **The header row's and the footer's hosts** kept the last page's binding context: `RemoveBinding` leaves the value.
- **The header bar** kept every button it had shown in a dictionary, and a further trailing action that had left the bar
  kept its native menu. The table is weak and the button is disconnected. A header button's hidden face kept the last
  command it had (`PageActionView`).
- **Circles through native code**, which no garbage collection sees (Apple): a button's `UIMenu` and its actions, a
  sheet's detent blocks, the data grid's swipe gate, MAUI's own long press in a list with reorder, and the list of a
  sheet that closed with a search field in it (UIKit keeps that list; it is left without its layout, source and
  delegate).
- **`Semantic`** followed a border's shape that came from the app's style, which is one object for every border.
- **`ChatView`** listened to its conversation with a strong handler; a voice session's transcript outlives the page.
- **Android**: a sheet's subscription to `CurrentPageChanged` of the region that all sheets share ends with the sheet.
- **The Showcase**: `LeakCheck` (`SPINE_SHOWCASE_LEAKS`); the pages Sign in, Layout preview, Loading states list, Voice
  chat and Assistant unsubscribe.
- **Docs**: "When a page is closed" in `regions.md`, a line in `upgrading.md` and in `voice.md`.

## Decisions

- **Disconnected after `Unloaded`, not at the pop**: the page's views clean up in `Unloaded`, and need their handlers.
- **Singletons are not touched**, and MAUI's `HandlerProperties.DisconnectPolicy="Manual"` is the way out for one view.
- **No automatic test in `ci/test-all.sh`**: it needs a platform. The check in the Showcase is run by hand.

## Checked

`SPINE_SHOWCASE_LEAKS=all` opens and closes 83 pages, the sheets among them, and a lightbox over a sheet, twice. Still in
memory afterwards:

| | Before | After | Managed memory after round 1 |
|---|---|---|---|
| Mac Catalyst | 87 of 87 | the 4 meant to stay | 294 → 36 MB at most (run in three parts) |
| iPhone simulator (iOS 26) | 88 of 88 | the 4 meant to stay | 349 → 120 MB |
| Android emulator | not measured | the 4 meant to stay, and one page until the next sheet (mended after the run) | 19 MB |

The four are the host's region, the region of the sheets, and two pages registered as singletons.

- Sixteen pictures of the Showcase in the simulator with master's code and with this: thirteen the same to the pixel (header bar,
  header row, search, menus, page actions, scroll inset, reorder, a sheet opened twice, one after another, loading states,
  the main page after a back); two were taken in the middle of a movement and one differs in the version number.
- By hand in the simulator: a back swipe that is let go, and the page's buttons after it; a whole swipe; a page opened
  again, with its header menu and pop-up button; a fit sheet opened twice that grows with its content; a sheet whose page is
  a singleton, opened three times.
- Mac by pictures: a sheet opened twice, the main page after a back, the header bar with two actions.
- Android by pictures: header bar, header row, search, page actions, reorder, a back, a fit sheet opened twice.
- `ci/test-all.sh` on the Mac. Windows is built by the release workflow and has not been run.
