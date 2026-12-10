# Issue #1033 — HeroCollectionView on the page's real header bar, with a public collapse progress (D5)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1033
**Branch:** issue/1033-hero-on-real-header-bar
**Status:** Completed

## Plan

Step D5 of `docs/plans/out-of-the-box.md`, decided as "the real header bar": no header buttons drawn by the
control, the hero sets itself up against the bar the page already has.

1. A contract both sides can see without the hero package taking the navigation package: `IHeaderBarHero` in
   `Plugin.Maui.Spine.Core` (what Spine's controls share). `HeroCollectionView` implements it; Spine's header
   bar follows a scroll source that does.
2. `HeroCollectionView`: a read-only bindable `CollapseProgress` (0 to 1); a compact height that follows the bar
   when the page has not set `HeaderMinHeight`; the header fades out as the bar's own background fades in; the
   built-in title is out before the bar's title arrives; `HeaderBackgroundColor` for a hero without a photo.
3. Spine's header bar (`HeaderBar.CollapseTracker`): with a hero as the scroll source on an `Overlay` page, the
   title and the background follow the hero's collapse (not the scroll offset: the hero comes back on a scroll
   up in the middle of the list), the background starts so that it is in when the hero has closed, and the
   hero's image is the bar's backdrop unless the page named one.
4. The general case the facts pointed at: an `Overlay` page with a large title and a `HeaderBar.Backdrop` gets
   the background with the title when it has not set `HeaderBar.ScrollEdgeStart`.
5. The Showcase's HeroCollectionView page on the real bar, with a photo hero and a plain one. The start page
   keeps its hand-built header.
6. Wiki (`hero-collection-view.md`, `regions.md`), `upgrading.md`, the plan.

## Changes

- `src/Plugin.Maui.Spine.Core/Core/IHeaderBarHero.cs`: the contract (`CollapseDistance`, `CollapseOffset`,
  `CollapseChanged`, `Backdrop`, `BackdropColor`, `HeaderBarHeight`, `HeaderBarBackgroundProgress`).
- `HeroCollectionView`: `CollapseProgress` (read-only, bindable), `HeaderBackgroundColor`, the `IHeaderBarHero`
  implementation; the package now references `Plugin.Maui.Spine.Core`. The debug output written on every
  scroll and layout pass is gone.
- `HeaderBar.cs`: the tracker hands the bar's height and background progress to a hero and reads its collapse;
  `HeaderBarCollapse.ScrollEdgeStart` holds the default start (a hero, or a large title over a backdrop).
- `HeaderBackdropTint` and `ViewModelBase.HeaderBarBackdropColor` (internal): the bar's buttons take one tone
  from a plain hero's colour, as they take one each from a photo.
- The list's spacer under the hero's header is a plain `Grid`, not a `BoxView`.
- `ViewModelBase.HeaderBarTitleCollapses` (internal): the bar's title follows the collapse on a hero page as on
  a large-title page.
- Showcase: `Pages/Hero` on the real bar, with *Hero* (photo, plain) and *Bar* (the platform's, or the photo
  kept behind it) choices; the status bar's clock follows `CollapseProgress`.
- Tests: `HeroCollapseTests` (Controls tests: compact height, progress, the title's fade) and
  `HeaderBarCollapseTests` (Core tests: where the bar's background starts).
- Docs: `docs/wiki/hero-collection-view.md` (section *On the page's header bar* with a full sample, property
  tables), `docs/wiki/regions.md`, `docs/wiki/upgrading.md`, `docs/plans/out-of-the-box.md`.

## Verification

- iPhone 17 Pro simulator (iOS 26) and the Pixel 10 Pro emulator, light mode, the Showcase's HeroCollectionView
  page: open, half closed (frames from a screen recording) and closed, before and after, with a photo and with a
  plain hero; the hero coming back on a scroll up in the middle of the list; the hero kept behind a transparent
  bar (iPhone only).
- Built for iOS, Android and Mac Catalyst; the Core and Controls tests pass.
- Not run: Mac Catalyst and Windows on screen, dark mode, Reduce Motion, a page that sets `HeaderMinHeight` or
  `HeaderBar.CollapseDistance` itself, and an `Overlay` page with a large title and a `Backdrop` but no hero (the
  new default start is covered by the unit test only).

## Decisions

- **The contract lives in `Plugin.Maui.Spine.Core`.** The hero package works without the navigation package and
  keeps doing so; Core is what the other control packages already reference. Any list with a collapsing header
  of its own can implement the interface.
- **The bar follows the hero's collapse, not the scroll offset.** The hero's header comes back as soon as the
  list scrolls up, wherever it is; a bar that followed the offset would keep its title and background over a
  photo that has returned.
- **The hero's header fades out under a bar that draws a background.** UIKit draws the scroll edge effect inside
  the scroll view, and the hero's pinned header lies over the list; kept, it would cover the effect. Under a
  `Transparent` bar nothing fades, and the compact photo stays behind the bar as before.
- **The spacer under the header became a plain layout.** It had never been seen: the header covered it. Once
  the header fades out under the bar its last points are on screen, and a transparent `BoxView` came out as a
  black band under UIKit's scroll edge effect on iOS 26 (seen in the recorded frames, gone with a `Grid`).
- **The pure arithmetic sits in `HeroCollapse` and `HeaderBarCollapse`**, files without views that the Controls
  and Core test projects link.
- **`HeaderMinHeight` set by the page wins**, so pages that bound it to the bar's height keep working.
- **The status bar's clock is the page's.** A photo wants a light clock and the closed bar the theme's; the page
  switches `StatusBarStyle` on `CollapseProgress` (two lines, in the wiki's sample). Spine does not guess it.
- **The Showcase's start page is untouched** (decided with D5: its riding filter button stays as a demonstration).
