# Issue #1006 — Push installs itself, and takes its APNs environment from the signing

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1006
**Branch:** issue/1006-push-installs-itself
**Status:** Completed

## Plan

Step A8 of `docs/plans/out-of-the-box.md`, decided 2026-12-09: both halves automatic.

1. **Install.** `SpinePushNotifications.Install()` has to run before `UIApplication.Main`, so every app carried the
   line in `Program.cs`. The module initializer Spine already generates in the app (`SpineModules.g.cs`) runs before
   `Main`; it makes the call. A package asks for such a call with an item of its own kind, so the main package's
   targets know nothing about push.
2. **Environment.** `aps-environment` was `development` for Debug and `production` otherwise. One of the apps is
   built in Release and signed with a development profile, where that stops the build (MT7137) until the property
   is set by hand, and a wrong value at runtime makes every push fail. The provisioning profile is what decides,
   so both the build and the app read it there. A property set by the app still wins.

## Changes

- **`SpineModuleStartup` items** (`Include` = assembly, `Call` = static method, `Arguments` = its arguments as C#):
  `Plugin.Maui.Spine.targets` writes one call per item into the generated module initializer, after the
  registrations, for referenced assemblies only.
- **`Plugin.Maui.Spine.PushNotifications.props`** declares one for `SpinePushNotifications.InstallAtStartup`, on iOS
  and Mac Catalyst, when the build has remote push. `SpinePushNotificationsInstall=false` turns it off;
  `SpinePushNotificationsAppDelegate` (default `AppDelegate`) names the delegate class.
- **`SpinePushNotifications.Install()`** does nothing the second time. `InstallAtStartup` is the same call for the
  initializer: a missing class writes a `[Spine] Push:` line to the console instead of throwing. `Install()` by hand
  throws as before.
- **The build's environment** (`Plugin.Maui.Spine.Common.targets`): a first value (`_SpinePushEnvironment`: the
  app's property, else Debug → `development`, else `production`) goes into the entitlements file, which has to exist
  before the SDK detects the signing. `_SpinePushEnvironmentFromSigning` then runs after `_DetectSigningIdentity`
  and before `_CompileEntitlements`, reads `aps-environment` from the profile the SDK picked and corrects Spine's
  entitlements file. An entitlements file the app owns is never touched. The build says which value it chose.
- **The widget extension** (`Plugin.Maui.Spine.Widgets.targets`) takes the same first value and corrects its own
  entitlements file after the same target, also for the merged Mac Catalyst bundle. The notification service
  extension does not carry the key.
- **The app's environment** (`ApplePushPlatform`): the build writes `signing` into `Info.plist` when the app has not
  chosen, and the app then reads its embedded provisioning profile (`ProvisioningProfile.ApsEnvironment`, a pure
  function). No embedded profile on an iOS device is TestFlight or the App Store, so production; the simulator is
  the sandbox. `development` and `production` in the plist work as before.
- **Tests:** `tests/Plugin.Maui.Spine.PushNotifications.Tests`, eight cases on made-up profiles.
- **The Showcase** no longer calls `Install()`.
- **Docs:** `push-notifications.md` (setup, Apple), `widgets.md`, `packages.md`, `upgrading.md`, the package README,
  the setup and notifications skills, the plan.

## Decisions

- **The profile is read, not `_DistributionType`.** The design was to map the SDK's `_DistributionType`. In a
  Release device build signed with a development profile it is `Any`: it only says something when the project
  names a distribution. `_ProvisioningProfile` is the UUID of the profile the SDK picked, so an inline task finds
  that file in the two folders profiles are kept in and reads the key. The build runs it on the machine MSBuild
  runs on; from Windows, signing on a paired Mac, the profile is not there, the first value stands and the build
  says so.
- **Installed only when the build has remote push.** With `SpinePushNotificationsRemote=false`, or on the Mac
  without a provisioning profile, there is nothing for the delegate methods to receive, and UIKit warns about a
  delegate that implements the background method without the background mode.
- **Neither package assigns `SpinePushNotificationsEnvironment` any more.** "The app set it" is then the same as
  "it is not empty", whatever the import order.
- **A missing delegate class does not stop the app** when the initializer makes the call: an app may have none by
  that name on purpose. It is said on the console with the two properties that fix it.
- **The simulator's Release build** keeps `production` in the widget extension's embedded entitlements, as before:
  there is no profile to read there.

## Verified

- Unit tests pass (8).
- iPhone 17 Pro simulator, Debug, the Showcase without the `Install()` line: the methods are added before `Main`
  runs, the delegate responds to the registration selector, the environment is reported as the sandbox, no
  `[Spine] Push` line. With a delegate name that does not exist the app starts and the console says so. No device
  token arrived in that session, with the `Install()` line or without it: the simulator's push daemon was not
  connected to APNs (`Connected on 0 interfaces`), so the round trip to a token is not shown here.
- Release `ios-arm64` build of the Showcase (not installed), without the environment property, signed with a
  development profile: no MT7137; the app is signed with `aps-environment` = `development`; `Info.plist` carries
  `signing`. With `SpineWidgetsPush=true` the widget extension's signature carries the same value.
- The Showcase builds for Mac Catalyst and Android. Not run on a device, on the Mac or on Windows.
