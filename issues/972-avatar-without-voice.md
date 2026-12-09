# Issue #972 — Avatar without Voice: VoiceAvatarDriver in a package of its own

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/972
**Branch:** issue/972-avatar-without-voice
**Status:** Completed

Step F6 of the out-of-the-box plan (#924, `docs/plans/out-of-the-box.md`).

## Plan

`Plugin.Maui.Spine.Controls.Avatar` references `Plugin.Maui.Spine.Voice` for one class, `VoiceAvatarDriver`, so an app that only draws an avatar gets the realtime session, the audio engine, Microsoft.Extensions.AI and, on Mac Catalyst, the sandbox's audio-input entitlement. One of the apps strips that entitlement by hand.

- Move `VoiceAvatarDriver` to `Plugin.Maui.Spine.Controls.Avatar.Voice`, which references `Controls.Avatar` and `Voice`. The name is the one the package had before #630 merged it into the avatar package.
- `Controls.Avatar` stops referencing `Voice`.
- A type forward cannot point from the avatar package to a package that references it, so the app adds one reference. The build says which.

## Changes

- **New package `Plugin.Maui.Spine.Controls.Avatar.Voice`** (`net10.0` and the MAUI frameworks, as the two packages it joins): `VoiceAvatarDriver`, unchanged in behaviour and still in the namespace `Plugin.Maui.Spine.Controls`. Its `build/…props` declares the XAML namespace; there is nothing to register.
- **`Plugin.Maui.Spine.Controls.Avatar`** no longer references `Plugin.Maui.Spine.Voice`; its description and tags no longer promise a voice conversation.
- **`build/Plugin.Maui.Spine.Controls.Avatar.targets`** (new, packed to `build` and `buildTransitive`): a project that names `VoiceAvatarDriver` in its source without referencing the new assembly gets the warning `SPINEAVATAR002`, on the file, naming the package to add. `SpineAvatarVoiceDriverCheck=false` turns it off.
- `VoiceAvatarDriver`'s four overrides are `protected` instead of `protected internal`: the driver is now outside the assemblies the avatar core shows its internals to, and writes them as any driver of an app does.
- `Plugin.Maui.Spine.Voice` shows its internals (`IVoiceAudioOwner`, for the playback clock) to `Plugin.Maui.Spine.Controls.Avatar.Voice` instead of `Plugin.Maui.Spine.Controls.Avatar`.
- The Showcase and the avatar tests reference the new project. `Spine.slnx` and `Spine.Packages.slnf` list it.
- Docs: `docs/wiki/avatars.md`, `voice.md`, `packages.md` (rows, tree, registration, frameworks), `upgrading.md`, the README's package table, the two packages' READMEs, the `spine-setup` and `spine-controls` skills, `docs/plans/spine-avatar.md` (the package is back) and `docs/plans/out-of-the-box.md` (F6 done).

## Decisions

- **The package id is `Plugin.Maui.Spine.Controls.Avatar.Voice`**, the earlier name. To review: an id is hard to change after a release.
- **The namespace stays `Plugin.Maui.Spine.Controls`**, so an app's code and XAML compile unchanged once the reference is added.
- **This is the one step of the plan where an app must change something:** an app that uses `VoiceAvatarDriver` adds the package reference. An app that reached `IVoiceSession`, `IVoiceAudio` or `ServerSpeech` only through the avatar package references `Plugin.Maui.Spine.Voice` itself (or the new package, which brings it).
- **The helpful build error is a warning beside the compiler's error**, not an error of its own: the compiler already fails the build with "type not found", and a second error on a file that merely mentions the name in a comment would be wrong. The check reads the project's C# files when the new assembly is not referenced; it does not read XAML.
- **`Controls.Avatar` still references `Plugin.Maui.Spine.Speech`** for `SpeechAvatarDriver`. Speech has no microphone and no server; the plan asks only for Voice to leave.
- **No `UseSpine…` method** for the new package: both packages it brings register themselves.

## Checked

- `Controls.Avatar.Voice` builds for `net10.0`, `net10.0-ios`, `net10.0-android` and `net10.0-maccatalyst` (which builds `Controls.Avatar`, `Voice`, `Speech` and the core for each); the `spine-avatar` tool builds; the Showcase builds for `net11.0-ios`.
- Resolved packages (project assets, three device targets): `Controls.Avatar` has the core, Base, Common, Avatar.Core, Speech and Svg, and no longer Voice or AI.Functions. A local pack of both packages gives the same in the nuspec, and the avatar package carries the new `.targets` under `build` and `buildTransitive`.
- Public surface against the released 0.261209.1716 for iOS, Android and Mac Catalyst: 13 public types still defined with all their member names; the one type gone is `VoiceAvatarDriver`, which the new assembly defines.
- The warning, in a throwaway project importing the `.targets`: a file that names `VoiceAvatarDriver` gets `SPINEAVATAR002` on that file; a project that does not name it gets nothing.
- `Plugin.Maui.Spine.Controls.Avatar.Core.Tests`: 328 passed (the voice driver's tests among them).
- On the iPhone simulator: the Showcase's Avatars page draws its avatars; an avatar's page opens (it creates a `VoiceAvatarDriver` on the audio engine), and its Listen mode attaches the driver (the view reports `lip sync AudioReactive`).

## Not checked

- **Windows**: not buildable here and CI is off. The new project has no platform code and no Windows-conditioned items; `VoiceAvatarDriver.cs` has no `#if`. The avatar project's Windows paths were not touched. The release workflow is the first Windows build.
- The warning from a real package in an app (it was run from the file, not from a restored package).
- Android and Mac Catalyst were built, not run. A realtime conversation with a server was not run.
