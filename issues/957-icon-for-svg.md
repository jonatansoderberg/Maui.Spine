# Issue #957 — Icon instead of Svg on page actions, menu items, segments and top tabs

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/957
**Branch:** issue/957-icon-for-svg
**Status:** Completed

Step E3, first part, of `docs/plans/out-of-the-box.md` (roadmap #924).

## Plan

An icon given as an SVG file name is `Icon` on new API (`SpineRow.Icon`, `FormRowAttribute.Icon`, `ViewModelBase.TitleIcon`). Six older types call it `Svg`. Add `Icon` there as the real property and keep `Svg` for one release as an obsolete name for the same value, so an app builds as before and gets a warning that names the new property.

## Changes

- `PageActionAttribute.Icon` (init). `Svg` forwards to it.
- `PageAction.Icon`, `MenuAction.Icon` and `SubMenu.Icon` are the observable properties. `Svg` is a plain property over `Icon`.
- `Segment.IconProperty` / `Icon` and `TopTab.IconProperty` / `Icon` are the bindable properties. `SvgProperty` is an obsolete static field holding the same `BindableProperty`, and `Svg` a property over `Icon`.
- Every `Svg` member above carries `[Obsolete("Use Icon.")]` (`"Use IconProperty."` on the two fields).
- The constructor parameter `svg` of `MenuAction` (both constructors) and `SubMenu` is now `icon`.
- Spine's own code reads and sets `Icon`: the header bar (`PageActionView`, which listens for `nameof(PageAction.Icon)`), the menus and action sheets on iOS, Android and Windows, the segmented control on the three platforms, top tabs (binds `Segment.IconProperty` to `TopTab.Icon`), the lightbox, back and close actions, the search field's cancel action, the scanner page's torch action and the tour's error texts.
- XML comment examples, the Showcase, the wiki pages `menus.md`, `segmented-control.md`, `biometrics.md`, `guards.md`, `lightbox.md`, the Biometrics README, `.github/copilot-instructions.md` and the three `.claude/skills` that show page actions, menus and segments say `Icon`.
- New test `MenuIconAliasTests`: `Svg` on `MenuAction` and `SubMenu` reads and writes `Icon`, and a change is announced once, as `Icon`.

## For an app

Replace `Svg =` with `Icon =` on `[PageAction]`, `PageAction`, `MenuAction` and `SubMenu`, and `Svg="…"` with `Icon="…"` on `Segment` and `TopTab`. Until then the build warns with CS0618 and the app works as before.

Two things differ for code that goes by the name:

- A change made through `Svg` raises `PropertyChanged` for `Icon`, not `Svg`. Code that listens for `nameof(PageAction.Svg)` (or the same on `MenuAction`, `SubMenu`, `Segment`, `TopTab`) must listen for `Icon`. None of the apps does.
- A call that names the argument, `new MenuAction("Share", svg: "share.svg")`, must say `icon:`. None of the apps does.

## Decisions

- `Svg` is a second name for one value, not a second property. A second observable or bindable property would need syncing both ways and would announce every change twice.
- `SvgProperty` is the same object as `IconProperty`, so `Svg="…"` in XAML, `SetBinding(Segment.SvgProperty, …)` and `SetValue` keep working. XAML that says `Svg="…"` warns too: the compiled XAML refers to `SvgProperty` (seen with the XAML source generator in the Showcase build).
- The `svg` parameters were renamed without an alias. A parameter cannot have two names, and no app, sample or doc passes it by name (checked with `git grep` in AI:Dash Connect, HOME:Dash Connect, Glukos, Orientera, Hockeymatch, Almanacka, Home, TV:Dash, Spine.FileManager and one prototype).
- `PageActionDiscovery` keeps its two lines `Svg = attribute.Svg` inside a scoped `#pragma warning disable CS0618`. #919 rewrites the same two lines, and changing them here would make the two PRs conflict. They move to `Icon`, and the pragma goes, when #919 has merged.
- `docs/wiki/page-actions.md` stays on `Svg` in this PR: #933 and #954 rewrite the same lines. Migrate it after they merge, together with the "Today" list of exceptions on the conventions page (#954) and the E3 row of the plan (#928).
- `docs/proposals/` keeps `Svg`. Those pages record what was proposed at the time.
- Left alone: `DataGridSwipeAction.IconSvg` / `IconGlyph`, `SvgImageSource.Svg`, `SvgImageSourceBehavior.Svg` and the Svg package. There the name says what the value is, next to a glyph or on a type that only draws SVG.
- The Showcase's own `SampleCategory.Svg` is sample code, not Spine API, and stays.

## Checked

- `Plugin.Maui.Spine` builds for `net10.0-ios` and `net10.0-android` with the same warnings as before (one CS0618, SkiaSharp's `DrawBitmap` in `SearchIndex`). Scanner, Biometrics and Controls.Highlight build without warnings.
- Core tests: 116 pass.
- The Showcase builds for `net11.0-ios` with no CS0618 from its own code. The twelve CS0618 warnings in a full build are SkiaSharp and `ViewCell` members in AnimatedLabel, Avatar, Rows and `SearchIndex`, as on master.
- Old name, on purpose: one `Segment` and the `TopTab` of the Showcase were built once with `Svg="…"`. The build gave two CS0618 warnings (`Segment.SvgProperty`, `TopTab.SvgProperty`) and both icons showed. They were then moved to `Icon`.
- On the iPhone 17 Pro simulator (iOS 26.4): the start page's header icons and its category menu with an icon per row and on the submenu; Segmented control with icons on both rows of segments and the theme menu from the header action; Top tabs with the icon on "Me"; Page actions with the bell from `[PageAction(Icon = …)]`, the star from a hand-made action, and the status glyph changing from a tick to a cross when `Icon` is set while it shows.
- Merges without conflict with each of the 17 open branches of the plan, and with all of them merged together.
- Not built: Windows (three files changed there, each a rename of a read) and Mac Catalyst (shares the iOS code). Android was built, not run.
