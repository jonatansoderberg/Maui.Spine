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

## Decisions

- Removed outright, without `[Obsolete]`: no app uses any of the names, and an obsolete member that never did anything only keeps the question alive. An app that did set `Android.UseSafeArea` gets a compile error on a line that had no effect.
- `NavigationRegion`, `SpineHostPage` and `SpineTabbedHostPage` stay public. Their XML comments invite apps to inspect them, so hiding them is a decision of its own (noted in the plan's open questions).
- `BottomSheetBuilder` stays: the platform sheet code still builds its detents with it.
- Built for iOS and Android. The Windows branch of `HeaderBarConstants` lost one constant that nothing reads; it was not built here (no Windows machine).
