# Issue #929 — Alerts, confirmations and prompts on INavigationService

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/929
**Branch:** issue/929-dialogs
**Status:** In Progress

## Plan

Step D1 of `docs/plans/out-of-the-box.md`. Six apps and Spine itself show alerts through
`Application.Current.Windows[0].Page.DisplayAlertAsync(...)`, each with its own OK and Cancel strings and without a
destructive button. Add the three dialogs to `INavigationService`, next to `ShowActionsAsync`, so a view model asks
through the service it already has.

## Changes

- `INavigationService.ShowAlertAsync(title, message, closeText)`, `ShowConfirmAsync(title, message, confirmText,
  cancelText, isDestructive)` and `ShowPromptAsync(Prompt)`; callable from any thread.
- `Prompt` (`Core/Menu/Prompt.cs`): title, message, `Text`, `Placeholder`, `MaxLength`, `Keyboard`, `ConfirmText`,
  `CancelText`.
- `DialogPresenter`: a `UIAlertController` in the alert style on iOS and Mac Catalyst (destructive confirming button,
  the app's Light or Dark, presented from the top-most view controller, and from the page below once a closing sheet is
  gone); MAUI's `DisplayAlertAsync` / `DisplayPromptAsync` on Android and Windows.
- `Spine.Dialog.Ok` in the core's strings (en, sv); Cancel is the existing `Spine.Header.Cancel`.
- `ActionSheetPresenter` (Apple): `AppStyle` and `GoneWatcher` shared with the dialogs.
- `Lightbox` shows its "not saved" alert through the presenter, with the localised OK instead of a literal.
- Showcase: three examples on the page now named **Action sheets and alerts**.
- Wiki: `menus.md`, "Alerts, confirmations and prompts" and a platform table.

## Decisions

- **On `INavigationService`, named `Show…Async`**, as `ShowActionsAsync` is: one service a view model already has, one
  naming pattern for everything it can ask the user.
- **Plain parameters for alert and confirm, a `Prompt` object for the prompt.** The first two have at most five
  values; the prompt has eight, and an object initialiser reads better than eight optional parameters.
- **Native on Apple, MAUI's dialogs elsewhere.** Only UIKit has a destructive button style, and the MAUI alert does not
  follow `UserAppTheme`. Android's and Windows' MAUI dialogs already do what is needed.
- **Biometrics and the purchases test store keep their own alerts.** They have no `INavigationService` at hand and
  their own strings; moving them is a follow-up.

## Verification

- Built for `net10.0-ios`, `net10.0-android` and `net10.0-maccatalyst`; the Showcase builds for `net11.0-ios`. Core
  unit tests pass.
- Not run on a device: the alerts' look, the destructive style, the prompt's field and the "sheet on its way out" path.
