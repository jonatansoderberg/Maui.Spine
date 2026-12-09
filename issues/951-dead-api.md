# Issue #951 — Dead API: template classes, an option and constants that nothing reads

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/951
**Branch:** issue/951-dead-api
**Status:** Completed

Step E6 of `docs/plans/out-of-the-box.md` (roadmap #924).

## Plan

Remove what nothing reads, after checking Spine, the Showcase, the docs and the apps (AI:Dash Connect, HOME:Dash Connect, Glukos, Orientera, Hockeymatch, Almanacka, Home, TV:Dash, Spine.FileManager) for each name.

## Changes

- AnimatedLabel: the four empty public `PlatformClass1` classes (one per platform, from the class-library template) are gone.
- `SpineOptions.Android.UseSafeArea` is gone. Nothing read it; safe areas are per page (`SafeAreaEdges`, `NavigableMeta.ScrollUnderBottomBar`).
- `HeaderBarConstants.FadeInDuration`, `FadeOutDuration` and `LargeTitleSideMargin` are gone. The large title's margin is `LargeTitleMargin`.
- The empty `Presentation/PageActionButtonConstants.cs` is gone.
- The internal `BottomSheetViewModel` and `BottomSheetViewModel<T>` are gone; `AwaitUserInteraction` in the same file stays (the Windows sheet uses it).
- `NavigationRegion`, `SpineHostPage`, `SpineTabbedHostPage` and `SpineTabPage` are internal. Their comments no longer invite an app to inspect them.

## Decisions

- Removed outright, without `[Obsolete]`: no app uses any of the names, and an obsolete member that never did anything only keeps the question alive. An app that did set `Android.UseSafeArea` gets a compile error on a line that had no effect.
- The host types are internal at once, without an obsolete step (decided by the owner, 2026-12-09). Nothing public exposed them: the interface they implement, the region's view model, the sheet coordinator and the host provider were already internal, and their only public members were on the types themselves. No app, package, test or Showcase file names them.
- `SpineTabPage` went with them. It was public with no public member, and it exists only to hold a `NavigationRegion` for the tab host.
- The wiki still names `NavigationRegion` (regions.md) and the tab host's types (tab-host.md, "How it works") as a description of what happens inside. Those lines are left to the docs PR (#925), which edits both pages.
- `BottomSheetBuilder` stays: the platform sheet code still builds its detents with it.
- Built for iOS and Android, the Showcase for iOS, and the core tests run (112 pass). The Windows partial files of the host types changed their modifier only. The Windows branch of `HeaderBarConstants` lost one constant that nothing reads; it was not built here (no Windows machine).
