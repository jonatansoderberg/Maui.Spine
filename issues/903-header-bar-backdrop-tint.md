# Issue #903 — Header bar: tint the action buttons from the image behind them

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/903
**Branch:** issue/903-header-bar-backdrop-tint
**Status:** Completed

## Plan

`HeroCollectionView` samples its header image and tints the buttons and labels in its own header content
(`EnableAdaptiveOverlay`). The header bar Spine draws itself did not: on an `Overlay` page that opens on a photo its
buttons follow the theme, so Orientera's settings button was black on a dark forest in the light theme.

1. Move the sampling out of `HeroCollectionView` into a shared type, in the one project both it and
   `Plugin.Maui.Spine` reference and that already carries SkiaSharp: `Plugin.Maui.Spine.Svg`.
2. Let a page name the image behind its bar, and tint each of the bar's buttons from it.

## Changes

- `Plugin.Maui.Spine.Svg/ImageBackdrop.cs`: `ImageBackdrop.LoadAsync(ImageSource)`, `ToneBehind(Image, Rect, BackdropTone?)`
  and `Cover(Image, Rect)`, with `BackdropTone` (`Dark`, `Light`). The bitmap loading (package file, Android drawable,
  stream, URI), the aspect mapping and the two luminance thresholds are the hero's, moved unchanged.
- `HeroCollectionView.AdaptiveOverlay.cs` uses it; its own `AdaptiveLightColor` and `AdaptiveDarkColor` stay.
- `HeaderBar.Backdrop` (attached, an `Image`), `ViewModelBase.HeaderBarBackdrop` (internal) and
  `HeaderBarBackdropMoved`, raised by the collapse tracker on every scroll update.
- `Presentation/HeaderBackdropTint.cs`: follows the header's page, samples behind each `PageActionView` and sets its new
  `BackdropForeground`; `PageActionView` draws with `BackdropForeground ?? Foreground`.
- `docs/wiki/regions.md` and `hero-collection-view.md`.

## Decisions

- **Per button, not per bar.** A back button over a dark forest and a settings button over a white flag need different
  colours; `HeaderBarForeground` is one colour for the bar, so the backdrop colour is set on each button instead.
- **Places are compared in the window** (`SpineTargets.TryGetFrame`). The bar and the image have no common ancestor
  that knows how far the page has scrolled; the hero measures inside itself and can add up `Bounds`.
- **A button counts as over the image while half of it is.** Past that it follows the theme, which is what the bar's
  own background, fading in at the same time, is drawn for.
- **A scrim over the photo is not counted.** The sampler reads the image's pixels, not the screen. A page with a
  dark gradient over a light photo should keep a fixed `HeaderBarForeground` for now.
- **The title is left alone.** Over a photo the bar's title is hidden until the bar's background is in.

## Verified

- iOS 26.4 simulator, Orientera's Hem (an `Overlay` page, a photo in a `ScrollView`, one settings button), local
  package `0.261130.1700-dev.1`: the button is white over the dark photo and black again once the photo has
  scrolled away.
- Not run: Android, Mac Catalyst, Windows, and the Showcase's hero page after the move.
