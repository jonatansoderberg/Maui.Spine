# Issue #959 — Row icons are grey glyphs by default; a badge only for a row with a colour of its own

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/959
**Branch:** issue/959-grey-row-icons
**Status:** Completed

Step C3 of `docs/plans/out-of-the-box.md` (#924).

## Plan

The owner's decision (2026-12-09): rows are grey in the apps; a row can still name a colour, which then shows as
a badge as today; the colours rows carry now go.

1. Make the block that `settings-pages.md` recommended the default of `SpineRowStyleOptions`, except
   `ShowIconBadges`, which stays on so a row's own colour draws.
2. Take the colours off Spine's own rows (purchases), the Showcase and the examples in the docs.
3. Replace "colours by kind of setting" in the convention with "a colour is the exception".
4. One option that gives a whole app badges.

## Changes

- `SpineRowStyleOptions` defaults, on iOS, the Mac and Android (Windows keeps its own, as before):
  `IconColor` and `ChevronColor` the system grey `#8E8E93` (were the accent and the tertiary grey), `IconSize` 32
  (25 on the Mac; were 28, 22 and 24 on Android), `IconLineWidthScale` 1.5 (was as drawn),
  `GlyphLineWidthScale` 2 (was 1.6), `MenuGlyphLineWidthScale` 1.2 (was a quarter over the chevron's).
- New `SpineRowStyleOptions.IconBadgeColor`: a badge colour for every row with an icon and no colour of its own.
  `null` by default.
- `SpineRow`: a badge smaller than the glyph's square is centred in that square, so the titles and separators of a
  section with both line up.
- `PurchasesSection` and the paywall's feature rows name no colour.
- Showcase: no row colours on the Rows and Purchases pages, but for one row on the Rows page (Health), on
  purpose. The "Icon badges" option of the Rows page is gone with the colours it switched.
- `settings-pages.md`: "Icons and their colours" rewritten; the table of six colours by kind is gone.
  `rows.md`: the `Icon` row, the examples, and a new "Icons and badges" section with a table for badges app-wide
  and the values of the look before. `pickers.md`, the Rows package's README and the `spine-controls` skill follow.

## Decisions

- **`ShowIconBadges` stays on by default** and keeps its meaning. The block the apps pasted has it off, so in
  those apps nothing changes: their rows still name colours, still not drawn. An app that deletes the block and
  keeps the colours on its rows gets badges; it deletes both.
- **The block's sizes on Android too**, since the wiki did not limit it and the apps use it there: 32 dp rather
  than Material's 24. **On the Mac 25 rather than 32**: the Mac idiom draws 1:1 with 38-point rows, and 25 is to
  its old 22 what 32 is to 28. An app with the block has 32 on the Mac and keeps it.
- **Way back to badges: `IconBadgeColor`**, one colour for all rows. Not a switch that restores the six kind
  colours: those are no longer in any markup. Named after `IconBadgeSize` and `IconBadgeGlyphColor`.
- **A badge is centred in the glyph's square** rather than left at its own width: a mixed section is now the
  normal place for a badge, and the titles were 2 points apart. A section of only badges moves its text 2 points
  in (3 on the Mac). On Android the 40 dp badge is wider than the glyph's 32, so a mixed section's titles still
  differ by 8 dp there; not changed.
- **The paywall's feature rows lose the accent badge** with the rest: in an app with the block they were grey
  already.
- **Delete rows have no red badge**: the red title says it. `Delete.svg` stays the icon.

## Left to the other open PRs

**Done in #981** (`issues/981-merged-pr-followups.md`), after the other PRs merged. The list is kept as it was written.

These lines are rewritten by other open PRs of #924, so this PR leaves them alone, and they are wrong or carry
colours until someone edits them after those merge:

- `samples/MauiSpineSampleApp/Pages/Settings/SettingsPage.View.xaml` (#930's and #955's branches rewrite the
  page): its five rows, six on #955's branch, still name an `IconBackground`, so the Showcase's Settings page
  shows badges. Remove the attributes.
- `docs/wiki/rows.md` (#925's branch, and #930's for the example):
  - the `IconBackground` row of the table ends "A settings page's recommended style turns the badges off
    everywhere and draws grey icons"; it should say that `null`, the default, is no badge, and that a colour is
    for the few rows with one of their own;
  - the paragraph under "Styling" says "24 dp icons" and "chevron in the tertiary one, icon in the accent"; it
    should say icon and chevron in the system grey, as the section above it;
  - the page example under "The page around the sections" has two `IconBackground` attributes to remove.
- `CLAUDE.md` (#939's branch edits the line above): "the icon colours by kind of setting" should read "grey
  icons without a colour of their own".

## Changes look on upgrade

- An app with the block in its resources: nothing.
- An app without it: icons without a colour go from the accent to grey, a size up and heavier; chevrons take the
  icons' grey and a heavier stroke, the check mark and the status mark's glyph the heavier stroke; the purchases
  section and paywall feature rows lose their badges; rows that name a colour keep their badges, 2 points further
  in. `rows.md#icons-and-badges` lists the old values.

## Verification

- Rows and Purchases built for `net10.0-ios` and `net10.0-android`; the Showcase for `net11.0-ios`.
- iPhone 17 Pro simulator (iOS 26.4): the Settings page in dark and light (the app's own Appearance menu), with
  its row colours removed, which this PR then left to #955 (above); the Rows page in dark: grey glyphs and chevrons, the Health row with its badge and its title in line with the rows
  around it, status marks, the red delete row, rows from a list.
- **Not run:** Android, the Mac (the 25-point size is by proportion, not by eye), Windows (no value of its own
  changed), the Purchases page and the paywall, an app with `IconBadgeColor` set.
