# Issue #930 — SpineForm: the grouped page as one element

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/930
**Branch:** issue/930-spine-form
**Status:** In Progress

## Plan

Step B2 of `docs/plans/out-of-the-box.md`. `settings-pages.md` tells every app to paste a page background binding
and a `ScrollView` + `VerticalStackLayout` with four attributes. Ship that as one element in the Rows package, where
`SpineSection` and the grouped background colours already live.

## Changes

- `SpineForm` (`Plugin.Maui.Spine.Controls.Rows`): a `ScrollView` whose content is a stack with the page padding,
  12 points above and 24 below, 28 between sections and a 640-point maximum width; the grouped background in light
  and dark on Apple platforms. `Sections` is the content property; `Spacing` and `MaximumContentWidth` are bindable.
- A Mac window with a backdrop (`options.MacOS.Backdrop` or `options.Desktop.Backdrop`) gets no background, so the
  backdrop stays visible.
- Showcase: the Settings page uses it.
- Wiki: `rows.md` (new section, the `SpineSection` snippet), `settings-pages.md` ("The page"); the Rows README.

## Decisions

- **A `ScrollView` subclass**, not a `ContentView` that holds one: the header bar, scroll-under-bottom-bar,
  `ScrollFit` and the "scroll source leaves the sides uncovered" check all look for a `ScrollView`, and the page
  margin rule (inside the scroll source, never on it) is then met by construction.
- **The form paints its own background** instead of reaching up to the page. It fills the page, so the result is the
  same, and nothing is set on a view the app owns.
- **The content property is `Sections`**, as `SpineSection`'s is `Rows`. `Children` is taken by `ScrollView`.
- **Top and bottom space are constants, not properties.** AI:Dash had four variants of them by accident; the point
  is that pages agree.
- **In the Rows package**, not the core: it exists for `SpineSection`.

## Verification

- Built for `net10.0-ios`; the Showcase builds for `net11.0-ios` with its Settings page on `SpineForm`.
- Not run on a device.
