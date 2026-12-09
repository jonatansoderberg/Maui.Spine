# Issue #983 — SafeAreaEdges becomes PageEdges

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/983
**Branch:** issue/983-page-edges
**Status:** Completed

Step E3 of the out-of-the-box plan (#924, `docs/plans/out-of-the-box.md`), decided: "Spine's `SafeAreaEdges` type
becomes `PageEdges`. The properties that take it keep their names."

## Plan

Spine's flags enum `Plugin.Maui.Spine.Core.SafeAreaEdges` shares its name with `Microsoft.Maui.SafeAreaEdges`, so a
file that imports both namespaces has to qualify it or alias it. Rename the enum; keep the old name compiling for one
release.

An enum cannot be aliased: an attribute argument must be a constant of the property's type, and there is no
conversion between two enums that an attribute would accept. So the old name becomes a static class of constants
of the new type, which is what `SpinePage<T>` already had for the same clash inside a page.

## Changes

- `Core/SafeAreaEdges.cs` → `Core/PageEdges.cs` (`git mv`): `public enum PageEdges`, same members and values.
- New `Core/SafeAreaEdges.cs`: `[Obsolete] public static class SafeAreaEdges` with `None`, `Top`, `Bottom`, `Left`,
  `Right` and `All` as constants of type `PageEdges`. Hidden from IntelliSense.
- `SpinePage<T>.SafeAreaEdges` (the nested class that lets a page write `SafeAreaEdges = SafeAreaEdges.None` in its
  attribute, where MAUI's `ContentView.SafeAreaEdges` is in scope) has constants of the new type and is obsolete too.
- Every use of the type in the main package and in Scanner says `PageEdges`; the four alias `using` lines are gone.
  Property names are unchanged: `SafeAreaEdges` and `ScrollInset` on the three attributes and the three defaults,
  `ViewModelBase.SafeAreaEdges` / `ScrollInset`, `SafeArea.ScrollInset`.
- Showcase: the five pages that set edges, and the Scroll inset page's code example.
- Docs: `regions.md`, `sheets.md`, `tab-host.md`, `macos-options.md`, `mesh-background.md`, `tv-apps.md`, the
  `spine-controls` skill; a row in `upgrading.md`; the plan's E3 row.

## What an app sees on upgrade

| The app wrote | After the upgrade |
|---|---|
| `[NavigableRegion(SafeAreaEdges = SafeAreaEdges.None)]` on a page | Compiles; warning CS0618 "Renamed PageEdges…" |
| `Plugin.Maui.Spine.Core.SafeAreaEdges.Top \| …Bottom`, in an attribute or in code | Compiles; the same warning |
| `using SafeAreaEdges = Plugin.Maui.Spine.Core.SafeAreaEdges;` | Compiles; the same warning on the uses |
| `SafeArea.ScrollInset="Bottom"` in XAML | Unchanged, no warning: XAML names the property, not the type |
| `vm.SafeAreaEdges`, `options.RegionDefaults.ScrollInset = …` | Unchanged |
| A field, property, parameter or local **declared** with the old type (`SafeAreaEdges edges = …`) | **Error**: a static class cannot be a type. Write `PageEdges` (or `var`) |

## Decisions

- **A static class of constants, not a second enum.** A second enum would keep declarations compiling but break
  every assignment to the renamed properties (no implicit conversion between enums), which is the common case.
  Constants keep the common case and break the rare one, with an error that names the type.
- **`SafeAreaEdges`'s own name for the properties stays,** as decided. The docs say "`SafeAreaEdges = PageEdges.Top`".
- **The obsolete message says "the release after next".** The plan's row says old names stay one release.
- **A build with warnings as errors** stops on CS0618 until the app renames; that is what obsolete means there.

## Checked

- Main package, Scanner and Highlight build for `net10.0-ios`, `net10.0-android`, `net10.0-maccatalyst`;
  HeroCollectionView and Widgets for iOS; the Showcase for `net11.0-ios`. No CS0618 for the old name inside Spine.
- A temporary page in the Showcase with the old name in every form of the table's first three rows built with five
  CS0618 warnings and no error (the file is not committed).
- `Core.Tests` 142 and `Controls.Tests` 157 pass.
- iPhone 17 Pro simulator: the start page (edges `None`, scroll inset `Bottom`) has its photo under the status bar
  and scrolls to its last row; the Scroll inset page (`Top | Left | Right`) runs its list behind the home indicator.
- Not built: Windows. No Windows-only file names the type (`git grep` under `Platforms/Windows`: none).
- Not run: Android, the Mac.
