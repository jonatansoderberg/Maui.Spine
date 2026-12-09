# Plugin.Maui.Spine.Controls.Avatar.Voice

> **Experimental.** The API is still settling and may change between releases. The compiler does not mark this package; see [Experimental](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/packages.md#experimental).

`VoiceAvatarDriver`: an [`AvatarView`](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/avatars.md) that follows a realtime voice conversation from [Plugin.Maui.Spine.Voice](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/voice.md). The package brings `Plugin.Maui.Spine.Controls.Avatar` and `Plugin.Maui.Spine.Voice`, so it is the one reference for an assistant with a face. An app that only draws avatars references `Plugin.Maui.Spine.Controls.Avatar` alone and gets no voice package and no microphone entitlement.

## What it does

- **The state**, one to one: the session's seven states are the avatar's.
- **The sound in and out**: the microphone's and the answer's levels and 24 bands reach the avatar every tick, which the built-in `bars` and `ring` draw.
- **The mouth**: timed visemes on the answer's playback clock when the session reports them (`SpineVoiceOptions.VisemeSource`), otherwise the answer's level.
- **The voice**: an avatar that names an `openai` voice sets the session's `Voice` from its next connection (`UsesAvatarVoice`, on by default).
- **Interrupting**: the view's `Interrupt()` interrupts the session, or flushes a bare engine's playback.

## Using it

```xml
<AvatarView Source="bars" Driver="{Binding Driver}" HeightRequest="200" />
```

```csharp
Driver = new VoiceAvatarDriver(voiceSession);   // or new VoiceAvatarDriver(audioEngine) for a bare IVoiceAudio
```

Nothing to register: `UseSpine()` registers the avatar and the voice package. `VoiceAvatarDriver` is in the namespace `Plugin.Maui.Spine.Controls`, as the view is.

## Coming from an earlier release

`VoiceAvatarDriver` was part of `Plugin.Maui.Spine.Controls.Avatar`, which brought `Plugin.Maui.Spine.Voice` with it. Add this package to an app that uses the driver; nothing else changes.

## Documentation

- [Avatars: with a voice conversation](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/avatars.md#with-a-voice-conversation)
- [Voice](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/voice.md)
- [All packages](https://github.com/jonatansoderberg/Maui.Spine#packages)
