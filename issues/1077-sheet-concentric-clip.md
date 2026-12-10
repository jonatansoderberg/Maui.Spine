# Issue #1077 — iOS 26: sheet content is not clipped to the sheet's rounded corners

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1077
**Branch:** issue/1077-sheet-concentric-clip
**Status:** Completed

## Plan
An iOS 26 sheet below full height floats inset 8 pt from the screen edges with rounded bottom corners (drawn by `_UIRoundedRectShadowView`), but UIKit clips the presented content to a plain rectangle: the clipping `UIView` under `UIDropShadowView` has `cornerRadius` 0. A list that reaches the bottom of the sheet is drawn square over the rounded corners (Orientera's class and club pickers).

Give the sheet view controller's view container-concentric corners and clip to them, so the content follows the sheet's own shape at every detent.

## Changes
- `SpineSheetViewController.ViewDidLoad` (`src/Plugin.Maui.Spine/Presentation/BottomSheetPageExtensions.Apple.cs`): on iOS 26+ (not Mac Catalyst) the view gets `CornerConfiguration = UICornerConfiguration.CreateUniformCorners(UICornerRadius.CreateContainerConcentric())` and `ClipsToBounds = true`.
- Verified in Orientera on the iPhone 17 Pro simulator (iOS 26.4): the list is clipped to the sheet's rounded corners.

## Decisions
- Container-concentric corners rather than a fixed corner radius: the sheet's corners differ between detents (inset and rounded below full height, flush at the top at full height), and a concentric radius follows the container at each of them without Spine knowing the system's numbers.
- Mac Catalyst is left out: its sheets are not the floating iOS 26 sheet and already draw with an opaque system background.
