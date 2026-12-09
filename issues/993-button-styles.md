# Issue #993 — Button styles by role, and Tap.Command as the documented way to make a view tappable

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/993
**Branch:** issue/993-button-styles
**Status:** Completed

Step D3 of `docs/plans/out-of-the-box.md` (#924).

## Plan

- `SpineButtonRole` and `SpineStyles.Button(role)` in `Plugin.Maui.Spine.Core`, beside the text styles of #991, published as application resources by the same code in the theme service: keys `PrimaryButton`, `SecondaryButton`, `TonalButton`, `DestructiveButton`, `PlainButton`.
- The colours the roles need as tokens: `PrimaryText`, `ControlFill`, `AccentSubtle`. The sizes in `SpineMetrics`: `ButtonCornerRadius`, `ButtonFontSize`.
- Check that `Tap.Command` has a pressed state on every platform, and make it the documented way to make a view tappable.
- A Buttons page in the Showcase; a wiki page.

## Changes

- `SpineButtonRole` (new) and `SpineStyles.Button(role)`: text colour, font size, weight, corners, padding, least height and width from `SpineMetrics.ControlHeight`, and a `CommonStates` group (pressed at 60 % except on Android, disabled at 40 %). Colours are dynamic resources.
- `SpineColors.PrimaryText`, `ControlFill`, `AccentSubtle` with their keys; `SpineMetrics.ButtonCornerRadius` and `ButtonFontSize`.
- `ThemeService`: publishes the button styles with the text styles; writes the colours after the accent, since `AccentSubtle` follows it; with no accent of the app's, `Accent` and `OnAccent` hold the system blue and the text colour on it when the app does not define the keys.
- Showcase: a Buttons page (roles, side by side, disabled, a card with `Tap.Command`). The launch hook waits for the first page's arrival before it opens the asked-for page.
- Docs: `docs/wiki/buttons.md` (new), README, `design-tokens.md`, `theming.md`, `control-conventions.md`, `packages.md`, `upgrading.md`, the Core README, the `spine-controls` skill, the plan.

## Visible changes

None to an existing control. An app with no accent now has the resources `Accent` and `OnAccent` (system blue, and the text colour on it); before, the keys did not exist in such an app.

## Decisions

- **Five roles: primary, secondary, tonal, destructive, plain.** The apps have a filled, a neutral and a tinted button; the plan names "tinted or outlined" for the secondary one, and no app has an outlined button.
- **Destructive is the neutral fill with red text**, not a red fill: it is how the platforms mark a destructive choice beside others, and a filled red button competes with the primary one.
- **The primary button's text is bold on Apple's platforms** (the platform's prominent button), regular elsewhere.
- **A capsule on iOS 26, macOS 26 and Android**, 12 and 6 points on earlier Apple systems, 4 on Windows.
- **48 points high on Android**, the least tap target, not Material's 40-point button with an invisible 48-point target: MAUI's `Button` has no touch area outside its bounds.
- **`ControlFill` is one translucent grey on every platform** (`#767680` at 12 % and 24 %), so it reads on the page and on a card.
- **Pressed is the whole button at 60 %** except on Android, where the ripple answers. A plain button on iOS also gets UIKit's own dimmed title, so it dims more than the others.
- **No compact size.** One of the apps has a 28-point tonal button in heading lines; the wiki says how to make one and keep the tap target. A size parameter can come when a second app needs it.
- **No icon-only or image buttons**: the header bar and rows cover those.
- **The wiki had no `TapGestureRecognizer` example to replace**; the two mentions name it as what `Tap.Command` replaces. The new page and the conventions page say which to use.
- **The Showcase's own implicit `Button` style stays**; the other sample pages use it and were not moved to the roles.

## Checked

- **Built:** Core and the main package for `net10.0-ios`, `net10.0-android` and `net10.0-maccatalyst`; the Showcase for `net11.0-ios` and `net11.0-maccatalyst`. Core and Controls tests pass.
- **iPhone 17 Pro simulator, iOS 26.4, light and dark:** the Buttons page: five roles, buttons side by side, disabled buttons, the card. A tap runs the command. Held, the primary button dims (frames of a screen recording: `#0A84FF` to about 60 % and back), so does the tonal one, and the card with `Tap.Command` shows its highlight and runs its command.
- **Mac (Mac idiom), light and dark:** the same page; buttons about 32 points high, on the app's own accent.
- **Read, not run:** `Tap`'s press feedback on Android (a ripple as the view's foreground) and on Windows (hover and pressed fills). Android was built, not run. Windows cannot be built on a Mac; the style has no Windows-only code beyond its numbers.
- **Not checked:** the pressed state on the Mac, a change of accent while the page is open, an app with no accent.
