# Issue #974 — Mark Server.Messaging and the light-grid reader experimental

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/974
**Branch:** issue/974-experimental-marking
**Status:** Completed (AI, Chat and Voice wait for the owner, see Decisions)

Step F8 of the out-of-the-box plan (#924, `docs/plans/out-of-the-box.md`).

## Plan

`Plugin.Maui.Spine.Server.Messaging` with its two transports, and the light-grid reader in `Plugin.Maui.Spine.Barcodes`, have no user among the apps built on Spine. Decided 2026-12-09: nothing moves out of the repository or leaves the release; they are marked experimental, in the text and with `[Experimental]`.

- One diagnostic id for messaging and one for the light-grid reader.
- "Experimental" in the package descriptions, the READMEs and `docs/wiki/packages.md`, with a section that lists the ids.
- The Showcase, the samples and the tests that use them suppress the diagnostic in their project files.

## Changes

- **`SPINEMESSAGING001`**: `[assembly: Experimental(…)]` in `Plugin.Maui.Spine.Server.Messaging`, `.Server.Messaging.AzureStorage`, `.Server.Messaging.ServiceBus` and `Plugin.Maui.Spine.Server.AI.Assets` (one `Experimental.cs` each). Every public type of the four is experimental.
- **`SPINELIGHTGRID001`**: `[Experimental]` on `LightGridReader`, `LightGridOptions` and `LightGridResult` in `Plugin.Maui.Spine.Barcodes`, and on the members that turn the reader on: `BarcodeScannerView.LightGrid` and `LightGridProperty` (`.Scanner.Core`) and `BarcodeScanOptions.LightGrid` (`.Scanner`). `LightGridReader.DiagnosticId` holds the id, as `AvatarRenderer.DiagnosticId` does.
- Both diagnostics link to `docs/wiki/packages.md#experimental`.
- Package descriptions of the seven packages say "experimental" and name the id.
- **Suppressed in the project file** (`NoWarn`, with a comment naming the wiki section): `Server.AI.Assets`, the three `SpineMessagingSample` projects, `Server.Messaging.Tests`, `Server.AI.Assets.Tests` and `AI.Tests` for messaging; `Scanner.Core`, `Scanner`, `Barcodes.Tests` and the Showcase for the light grid.
- **Docs**: a new "Experimental" section in `docs/wiki/packages.md` with the three ids (the avatar's renderer door, `SPINEAVATAR001`, was not listed anywhere) and how to accept one; the package rows there and in the README; a note at the top of `messaging.md`, `ai-assets.md` and under "Light grids" in `barcodes.md`; the READMEs of the seven packages; the `spine-setup` and `spine-controls` skills; `upgrading.md`; the plan.

## Decisions

- **Messaging is marked on the assembly, not type by type.** One line covers every public type, including the ones added later, and the compiler treats it the same for a project that uses the package. To review: the issue's wording was "on public types".
- **`Plugin.Maui.Spine.Server.AI.Assets` is marked too, with the messaging id.** It cannot be used without `AddSpineMessaging`, so its user gets `SPINEMESSAGING001` anyway, and the plan's decision names it. A second id would only be a second line in the same `NoWarn`.
- **AI, Chat and Voice are not marked.** The plan's decision line names them as well, but apps use all three: with `[Experimental]` each of those apps stops building at the next release until it adds a `NoWarn`. That is a different trade than marking parts nobody uses, so it is left for the owner; the plan row says "Done in part".
- **Only the light-grid reader is experimental in the barcode and scanner packages**, not the packages. `BarcodeScanResult.IsLightGrid`, `Grid` and `Cells` are not marked: they are read on a result every scan returns, and marking them would put the diagnostic on apps that never turned the reader on.
- **The ids are `SPINEMESSAGING001` and `SPINELIGHTGRID001`**, after `SPINEAVATAR001`.
- **An experimental diagnostic is an error, not a warning**, so the marking is the one thing here an app would notice: a project that uses messaging or the light grid adds the `NoWarn` (`upgrading.md` says so). None of the apps uses either today (checked with `git grep` in their repositories).

## Checked

- Diagnostics fire before the suppression: the messaging tests failed with `SPINEMESSAGING001`, the barcode tests and the scanner with `SPINELIGHTGRID001`, on types and on the marked members. The transports build without a suppression of their own (they carry the same mark).
- After the suppression: the three messaging packages, `Server.AI.Assets`, and the `SpineMessagingSample` Api and Functions projects build; `Scanner` (with `Scanner.Core` and `Barcodes`) builds for `net10.0-ios`, `net10.0-android` and `net10.0-maccatalyst`; the Showcase builds for `net11.0-ios`.
- Tests: `Server.Messaging.Tests` 45 passed (15 skipped, as before: they need Azurite or Service Bus), `Server.AI.Assets.Tests` 29 passed (3 skipped), `AI.Tests` 53 passed, `Barcodes.Tests` 35 passed.

## Not checked

- **Windows**: not buildable here and CI is off. No `#if WINDOWS` path or Windows-conditioned item was touched: the attributes are on platform-neutral files (`LightGridReader.cs`, `BarcodeScannerView.cs`, `BarcodeScanOptions.cs`, the four `Experimental.cs`), and the `NoWarn` lines are unconditional. The scanner's Windows build compiles the same marked members under the same suppression.
- The link in the diagnostic was not opened from an IDE. The packed packages were not consumed from a feed.
