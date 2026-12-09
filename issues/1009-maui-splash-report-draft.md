# Draft reports for dotnet/maui: adding `DarkColor` to a splash screen breaks incremental builds

**Status:** Draft. Not posted. The owner reads it first (plan step A11, issue #1009).
**Where they would go:** two new issues in `dotnet/maui`, type "Bug", one per platform: the causes differ, and each can
be fixed and closed on its own.
**Searched first:** not yet. Before posting, search dotnet/maui for `MauiInfo.plist`, `DarkColor` and
`MauiSplashScreen` with "incremental", and link anything found.

Both faults were met once, in one app, when it added `DarkColor` to a `MauiSplashScreen` item that had been built
without it. Deleting `bin` and `obj` once cures both, and a build from clean output never shows either.

---

## Report 1 (iOS)

### Title

[iOS] After adding `DarkColor` to `MauiSplashScreen`, every incremental build fails: "Error loading partial Info.plist template file …/resizetizer/sp/MauiInfo.plist: Could not find file"

### Description

An app has a splash screen without a dark colour and has been built:

```xml
<MauiSplashScreen Include="Resources\Splash\splash.png" Color="#FFFFFF" BaseSize="160,160" />
```

`DarkColor` is added:

```xml
<MauiSplashScreen Include="Resources\Splash\splash.png" Color="#FFFFFF" DarkColor="#1F1F1F" BaseSize="160,160" />
```

The first build after the change succeeds. The second build, and every build after it, fails with:

```
Error loading partial Info.plist template file '…/obj/…/resizetizer/sp/MauiInfo.plist': Could not find file
```

What seems to happen: the earlier build (a launch storyboard) listed `resizetizer/sp/MauiInfo.plist` among its
outputs, and the build with `DarkColor` (a `UILaunchScreen` entry with an asset catalog) does not. The incremental
clean therefore deletes the file as an orphan, and the splash target, whose inputs have not changed, is up to date and
does not write it again. The partial plist is still passed on, and loading it fails.

### Expected

Adding `DarkColor` to an existing splash item builds, the first time and every time after it, without deleting `obj`.

### Steps to reproduce

1. `dotnet new maui`, build for `net11.0-ios`.
2. Add `DarkColor="#1F1F1F"` to the `MauiSplashScreen` item.
3. Build for `net11.0-ios`: succeeds.
4. Build again without changing anything: fails with the message above.
5. Delete `bin` and `obj`, build three times in a row: all succeed.

### Versions

- .NET MAUI 11.0.10, .NET SDK 11.0.100
- Target `net11.0-ios`, iOS simulator
- macOS and Xcode: fill in from the machine before posting

### Workaround

Delete `bin` and `obj` once after adding `DarkColor`.

---

## Report 2 (Android)

### Title

[Android] First build after adding `DarkColor` to `MauiSplashScreen` packages no night resources: the splash stays light in dark mode

### Description

Same change as above, on `net11.0-android`. The first build after `DarkColor` is added generates the night resources
(`maui_splash_color` in `values-night` and the splash image in `drawable-night`) under `obj`, but the package it
produces has `maui_splash_color` without its night value and no `drawable-night` image. The app then starts with the
light splash screen in dark mode. The build reports nothing.

A build from clean output (`bin` and `obj` deleted) packages both.

### Expected

The package of the first build after the change contains the night colour and the night image.

### Steps to reproduce

1. `dotnet new maui`, build for `net11.0-android` and install.
2. Add `DarkColor="#1F1F1F"` to the `MauiSplashScreen` item.
3. Build for `net11.0-android`, install, set the device to dark mode and start the app: the splash is light.
4. Check the package: `aapt2 dump resources <apk> | grep maui_splash_color` lists one configuration, and there is no
   `drawable-night*/` entry for the splash image.
5. Delete `bin` and `obj`, build and install again: the splash is dark, and the package has both.

### Versions

- .NET MAUI 11.0.10, .NET SDK 11.0.100
- Target `net11.0-android`, Android emulator (API level: fill in before posting)

### Workaround

Delete `bin` and `obj` once after adding `DarkColor`.

---

## Notes for the owner (not part of the reports)

- **Seen, not yet reproduced in a new project.** Both faults were seen in the sample app while A11 was built
  (issue #1009, `issues/1009-…md`, "Two traps in MAUI 11.0.10"). The steps above are written from that, starting
  from `dotnet new maui`; nobody has run them on a fresh template yet. Run them before posting, and attach the
  two small projects or a binlog of the failing build: a report without a repro tends to wait.
- **The explanation in report 1 is a reading of the build output**, not of MAUI's targets. If the repro holds, a
  binlog will show which target lists `MauiInfo.plist` as an output and which removes it; replace "what seems to
  happen" with that.
- **Step 4 of report 2** names a way to check the package that was not the one used during A11 (the splash was
  looked at on the emulator and the package's resources were listed). Confirm the command when reproducing.
- Spine does not work around either fault (a target would lean on MAUI's private property names for something an
  app meets once); `docs/wiki/theming.md`, "The launch screen", tells an app to delete `bin` and `obj` once.
- Nothing here names an app or a person; keep it so when posting.
