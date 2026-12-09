# Issue #1021 — Review fix-ups: no sheet colour setting, icon buttons at the platform's touch size and round, plain entry rows under Material 3

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1021
**Branch:** issue/1021-review-fixups
**Status:** Completed

Corrections to steps B4 (#1015), C9 (#1019) and C4 (#1017) of `docs/plans/out-of-the-box.md`, all merged and none
released.

## Plan

1. Withdraw `SheetDefaults.BackgroundColor` / `DarkBackgroundColor`: the owner decided that sheets have no
   background of their own.
2. `RowIconButton` at the platform's touch size (44 points on iOS, 48 dp on Android), glyph unchanged: Spine's
   default follows the platform, not what two apps had drawn.
3. One shape for a filled icon button on every platform: the header bar's.
4. `SpineEntryRow` under Material 3 on Android: the field inside the row is plain.

## Changes

- **Sheet colour withdrawn.** `SheetDefaultsConfig.BackgroundColor` and `DarkBackgroundColor` are gone, with the
  surface colour they carried through `NavigableSheetAttribute`, `ShowBottomSheetMessage`, the sheet builder and
  the three platform sheets. The Showcase's "With its own background" sample (`TintedSheetPage`) is deleted.
  `docs/wiki/sheets.md` says a sheet keeps the platform's surface and advises against a `BackgroundColor` on a
  sheet page; `upgrading.md`, the plan and `issues/1015-sheet-content.md` no longer offer the setting.
  `SheetDefaults.AllowedDetents`, `InitialDetent` and `SheetDetent.FitContent` are unchanged.
- **`RowIconButton` is 44 points on iOS and 48 dp on Android** (was 40 on both), with the 22-point glyph it had.
  The Mac idiom (28) and Windows (32) are unchanged. XML docs, `buttons.md`, the controls skill, the plan and the
  Showcase's summary say so.
- **A filled icon button has the header bar's shape everywhere.** The three styles set `CornerRadius` to half the
  side on iOS, the Mac and Android (it was set on Android only, so a `BackgroundColor` gave a square on iOS and a
  circle on Android) and to 4 on Windows.
- **`SpineEntryRow` gives its field the plain entry handler when Material 3 is on** (Android). The row's
  `OnHandlerChanging` sets `Microsoft.Maui.Handlers.EntryHandler` on its `Entry` before the row's content is
  created, and only when the app's handler for `Entry` has a `TextInputLayout` as its platform view (MAUI 11's
  `EntryHandler2`, which `UseMaterial3` registers).

## Decisions

- **Windows keeps a rounded rectangle.** "The same shape on every platform" is the header bar's shape on that
  platform: a circle on iOS, the Mac and Android, WinUI's 4-point corner on Windows, where the header bar's own
  buttons are rounded rectangles (`PageActionView`).
- **The plain handler, not a patched Material field.** MAUI 11's Material entry is a `TextInputLayout` whose
  outline, floating hint and end icon are set again by its mappers whenever the placeholder, the text or
  `IsPassword` change (the row flips `IsPassword` each time its eye is pressed), so undoing them after the fact
  would have to follow every mapper. The row's field is the row's own child, so it can be given the handler the
  app would have had without Material 3. MAUI keeps a handler a view already has when it is for the same context,
  which is what makes this hold; if that ever changes, the row falls back to the Material field, as before this
  fix. An app without `UseMaterial3` takes the other branch and nothing changes for it.
- **Only the entry row.** Other fields Spine draws inside a frame of its own were not looked at under Material 3.

## Seen

iPhone 17 Pro simulator (iOS 26.4) and Pixel 10 Pro emulator, the Showcase:

- **Icon buttons, filled:** round on both, all three sizes. `RowIconButton`'s circle is 44 points on iOS and 48 dp
  on Android, the size of `IconButton`'s, around the smaller glyph.
- **Rows with `RowIconButton`s.** Three sit beside a title and a detail with room to spare on both. On iOS the
  row is 60 points high (the button and the row's 8-point padding above and below): a plain row with a title and a
  detail is 54 and a one-line row 52, so it is 6 to 8 points taller than a plain row. At 40 it was 56. On Android
  the row is 72 dp, the two-line row's own height: no change.
- **`SpineEntryRow` on Android with `UseMaterial3`:** before, an outlined Material box with a floating label in
  each row and Material's password eye beside the row's; after, a plain field in the row, the placeholder in the
  row's own colour, one eye. Typing, the password dots and the eye work. The same page built with
  `-p:UseMaterial3=false` looks the same as the fixed one.
- The Showcase's Bottom sheets page no longer has "With its own background".

Not seen: Windows (not built: the sheet brush and the 4-point corner), the Mac (not run), a sheet in a running
app after the removal beyond the page opening, and other fields Spine frames itself under Material 3.

Pictures: `fixups.png` (before and after).
