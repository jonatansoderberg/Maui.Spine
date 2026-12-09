# Issue #1017 — Row conveniences: a rolling detail by default, a switch row in one attribute, quiet entry rows (C4)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1017
**Branch:** issue/1017-row-conveniences
**Status:** Completed

Step C4 of `docs/plans/out-of-the-box.md`.

## Plan

Decided 2026-12-09: a rolling detail is the default, not a style option an app turns on.

1. `SpineRow.DetailMarquee` in three levels: the row's own value, else `SpineRowStyleOptions.DetailMarquee`, else
   on. It still rolls only when the text does not fit, and Reduce Motion still stops it.
2. A switch row in one two-way attribute, named by `docs/wiki/control-conventions.md`, that is the same row as one
   with a `Switch` accessory.
3. `SpineEntryRow` with the email or URL keyboard, or as a password, turns spell check and text prediction off
   unless the app set them.
4. The Showcase's rows page, a look on the iPhone simulator and the Android emulator, docs.

## Changes

- `SpineRow.DetailMarquee` is a `bool?` (it was a `bool`, `false` by default): `null`, the default, takes
  `SpineRowStyleOptions.DetailMarquee`, which is new and `true`. `DetailMarquee="False"` on a row cuts that row's
  detail; the option on `DefaultSpineRowStyleOptions` cuts every row's.
- The row asks `ReducedMotion.IsOn` itself and follows `ReducedMotion.Changed`: with Reduce Motion on the detail is
  the plain label, cut with an ellipsis, and it becomes the rolling label again when the setting goes off. A change
  of the row's value or of the style options swaps the two views the same way.
- `AnimatedLabel`'s marquee did not ask about Reduce Motion (its rolling number and its sheen did). It stands still
  now while the setting is on and starts again when it goes off.
- `SpineRow.IsToggled` (`bool?`, two-way, `null` = not a switch row): the row makes its own `Switch` in the
  accessory's place. Everything that looked at the accessory (the chevron rule, the row's tap, "On"/"Off" on
  Windows, the merged screen-reader toggle) looks at "the accessory, else the row's switch", so the two forms are
  one code path. An `Accessory` wins when both are set.
- `SpineEntryRow.IsSpellCheckEnabled` and `IsTextPredictionEnabled`: the stored value is `null` until the app sets
  one; the properties stay `bool` and return what is in effect. Unset, they are off for `Keyboard.Email`,
  `Keyboard.Url` and `IsPassword`, and on otherwise.
- `SpineRowDefaults` (internal, no MAUI types) holds the two rules; `SpineRowDefaultsTests` in
  `Plugin.Maui.Spine.Controls.Tests` covers each level.
- Showcase: the Wi-Fi row of the rows page uses `IsToggled`, the Notifications row keeps the accessory form as the
  sample of it; a "Long details" example with three details that roll, one that fits and one with
  `DetailMarquee="False"`; `DetailMarquee="True"` is gone from the rows page and the settings page; the email entry
  row lost its two attributes.
- Docs: "Switch rows" and "Long details" in `docs/wiki/rows.md`, the property and style-option tables, the entry
  row's defaults; `settings-pages.md`, `packages.md`, `animated-label.md`, `motion.md`, the package README, the
  controls skill; two lines and a table row in `control-conventions.md`; three lines in `upgrading.md`; the plan.

## Seen

iPhone 17 Pro simulator (iOS 26.4) and the Pixel 10 Pro emulator, light mode, the Showcase's rows page:

- **Rolling.** Three long details roll at once, the one that fits is still, the one with `DetailMarquee="False"`
  is cut. On iOS the three move in step and rest together at each end. On Android they were not quite in step. It
  is the liveliest thing on the page: quiet in the pauses, and plainly three things moving while they travel.
- **Reduce Motion** turned on while the page was open (the simulator's `ReduceMotionEnabled` default; on Android
  `animator_duration_scale 0`): every detail became a cut label, and two screenshots 2.5 s apart were the same
  pixel for pixel below the status bar. Turned off again, the rows rolled again without leaving the page.
- **Switch row.** A tap on the row's title flipped the switch and the bound value ("Connected" / "Off"); a tap on
  the switch did the same. Beside the accessory form on the next row the two look the same.
- **Email row.** iOS: "helo" typed with the on-screen keyboard got no suggestions and no underline; the bar above
  the keys held only the system's Passwords key. Android: the field's input type had the no-suggestions flag
  (`0x280021`) and the strip showed only the typed letters.
- The Showcase builds for iOS, Android and Mac Catalyst. The Mac was built, not run.

Not seen: Windows at all. Each rolling detail is a Skia canvas that redraws while it rolls, and what a long list of
them costs there could not be measured on a Mac; the wiki says so and names the switch. A screen reader was not run
over the switch row.

Found on the way, not changed here: with `UseMaterial3` (the Showcase has it) MAUI 11's entry on Android is the
Material outlined text field, so an entry row draws that field's box, its floating label and, for a password, its
own eye beside Spine's. `SpineEntryRow` removes the frame of a plain `EditText` only.

## Decisions

- **`IsToggled`, not `IsOn`.** The conventions take MAUI's name where MAUI has a control for the same thing, and
  the row's switch is a `Switch`.
- **No `Toggled` event or command on the row.** The two-way binding carries the change. The conventions give a
  changed event with `IsUserInitiated` to selections only; a switch row that needs the event keeps the accessory
  form.
- **`bool?` for `DetailMarquee`, `bool` kept for the entry row's two.** A row's `null` says "ask the options",
  which a reader of the property should see, as with `IsSelected` and `ShowChevron`. The entry row's properties are
  MAUI's names with MAUI's type, and what they return is what the field does. Their stored value is nullable
  because `True` written on an email row is the bindable property's old default and would not have raised a change.
- **Reduce Motion is the row's question too.** A marquee that only stands still shows a clipped text without an
  ellipsis; the row swaps to the label, which says there is more.
- **The other Showcase pages keep their `Switch` accessories.** The step named the rows page; several of the others
  have switches with handlers of their own.
