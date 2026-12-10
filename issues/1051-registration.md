# Issue #1051 — Registration: one shape, order-independent, Spine in every name (E4)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1051
**Branch:** issue/1051-registration
**Status:** Completed

## Plan

Step E4 of `docs/plans/out-of-the-box.md`, in seven commits:

1. A failing test for `UseSpineScanner()` before `UseSpine()`, then the fix.
2. `UseSpine()` twice is guarded.
3. `UseSpinePurchases` works before or after `UseSpine()`; a second call still throws, and says why.
4. The seven calls without `Spine` in the name get `UseSpine…` names; the old names forward, marked obsolete.
5. The three extension classes in `.Extensions` namespaces move to the package's root namespace, if a consumer
   with the old `using`, one with none and one with `ImplicitUsings` off all compile without an ambiguous call.
6. The server's `SpineAIOptions` and `SpinePushNotificationsOptions` become `…ServerOptions`.
7. `packages.md`, the wiki, READMEs, samples, the template and the skill files follow.

## Changes

- `tests/Plugin.Maui.Spine.Registration.Tests`: a new test project that compiles the packages' registration files
  against MAUI's `net10.0` hosting and a few stand-in types (the packages build for the app platforms only). Its
  first test failed: `UseSpineScanner()` before `UseSpine()` left the scan sheet and `IBarcodeScanner` unregistered.
- `SpinePackagePages.AddSpinePages(builder, assembly, register)` in the main package: adds a package's pages once
  `UseSpine()` has run, and does nothing before. Scanner, Authentication, Purchases and Settings use it in place of
  four copies of the same lines. Scanner's flag, which blocked the second call, is gone.
- `UseSpine()` a second time returns at once with one `[Spine]` console line.
- `UseSpinePurchases` and `UseSpineSettings` no longer throw before `UseSpine()`. Purchases has a `SpineModule`
  entry (`AddPaywall`) so `UseSpine()` adds the paywall of an app that registered purchases first. The message of
  the second-call exception says why the call is once only.
- `UseSpineAnimatedLabel`, `UseSpineDataGrid`, `UseSpineHighlights`, `UseSpineMeshBackground`, `UseSpineSvgIcon`,
  `UseSpineEmbeddedSvgImages`; the old names are `[Obsolete]` forwards. `UseHeroCollectionView` is `[Obsolete]`.
- `UseSpine` is in `Plugin.Maui.Spine.SpineAppBuilderExtensions`; `SpinePushNotificationsExtensions` and
  `SpineWidgetsExtensions` are in their packages' root namespaces. The three packages' build props add the class
  to the consuming project's global usings (`<Using Include="…" Static="true" />`), with `SpineGlobalUsings=false`
  as the switch. `Plugin.Maui.Spine.PushNotifications.Extensions` and `Plugin.Maui.Spine.Widgets.Extensions` keep
  one obsolete marker type each, so an old `using` compiles.
- `SpineAIServerOptions` and `SpinePushNotificationsServerOptions`; the old names are obsolete derived types and
  the registered instance is of the old type for one release.
- `packages.md` (the order claim, a Usings section, the build assets table), `getting-started.md`, `purchases.md`,
  `settings-package.md`, `ai-server.md`, `authentication.md`, the control pages, READMEs, the template, the
  Showcase and the skill files; a row in `upgrading.md`.

## Verification

- `Spine.Packages.slnf` builds for Android, iOS and Mac Catalyst with no errors; all 22 test projects pass (the
  live voice tests are not run).
- The Showcase builds and starts on Mac Catalyst, the iOS simulator and the Android emulator.
- On the Mac, with a second `UseSpine(o => …)` added for one run, the console had
  `[Spine] UseSpine() is called twice. The second call and its options are ignored: set them in the first call.`
  and the app started as usual.
- Not checked: Windows (built on a Mac), the template built against packed packages, and a backend of an app
  against the renamed server options (the server tests and the sample server build).

## Decisions

- **A second `UseSpine()` is ignored, its options too.** Applying the second lambda to the first call's options
  is not safe: `UseSpine()` reads them while it runs (platform setup, page discovery over `Assemblies`, shortcuts,
  strings, the SVG scan), so an assembly or a shortcut added by a second call would be half applied.
- **`global using static`, not a global using of the namespace.** The push package's namespace has 22 public
  types (`PushMessage`, `LocalNotification`, `Forward`, …). A namespace-wide global using would bring them into
  every file of the app, where a type of the app's own with one of those names, imported from another namespace,
  becomes ambiguous (CS0104). The static form brings the registration class's members only.
- **Proof of the move.** A test package with the same shape (class in the root namespace, an obsolete marker in
  `.Extensions`, the `Using` item in `build/` and `buildTransitive/`), packed and consumed from a local feed by
  four projects with warnings as errors: one with only the old `using`, one with none, one with
  `ImplicitUsings` disabled (the SDK writes the global usings file whenever `Using` items exist), one with both
  usings. All four build. The Showcase was built once with its old usings left in, then without them.
- **`UseSpine` moved to a new class, not the old one.** `Plugin.Maui.Spine.Extensions.SpineExtensions` is a
  partial class over 21 files with the handler set-up; only `UseSpine` was public. The call is now in
  `Plugin.Maui.Spine.SpineAppBuilderExtensions` and forwards to it; the old class keeps its name and has no public
  member. No forward under the old name: two `UseSpine` extension methods would be ambiguous.
- **`UseHeroCollectionView` got no new name.** It does nothing; a renamed do-nothing call would be a new thing to
  delete later.
- **The samples turn the global usings off by default.** `samples/Directory.Build.props` imports every package's
  props into every sample, also one that does not reference the package, and a global using of a missing class
  does not compile. The Showcase turns them on. A project that takes the packages from NuGet has the props only
  with the package.
- **Dated changelogs in `issues/` and the plan's own description of the old state keep the old names.**
- **Not done here:** the same global using for the other packages' calls (`UseSpineScanner`, `UseSpineAI`, …),
  which would take the last Spine `using` out of `MauiProgram`. It is one line per package.
