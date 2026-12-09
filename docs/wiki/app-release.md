# Releasing an app to its testers

One script and one workflow, kept in this repository, build a .NET MAUI app in Release and upload it: iOS to TestFlight, Android to Google Play's testing tracks. An app's repository holds a settings file and a workflow of a dozen lines that calls the shared one at a tag.

> **Not proven by an upload yet.** The script is the one the apps release with today, with the developer's own ids moved out into settings and a dry run added. Its syntax and its dry run are checked; no app has switched to it and nothing has been uploaded through it. Switch one app first, and treat its first TestFlight and Google Play upload as the test.

This is for apps. How the Spine packages themselves are published is in [Releasing](releasing.md).

## What it does

| Platform | Steps |
|---|---|
| iOS | `dotnet publish -f <framework>-ios -c Release -r ios-arm64 -p:ArchiveOnBuild=true`, export the archive for App Store Connect with automatic signing (`xcodebuild -exportArchive -allowProvisioningUpdates`, signed in with the App Store Connect API key), upload the `.ipa` with `altool` |
| Android | `dotnet publish -f <framework>-android -c Release` as a signed AAB (the upload keystore from the keys folder, its password from the macOS keychain), then one Google Play edit that uploads the bundle and releases it on every track in `PLAY_TRACKS` |

Nothing is sent to App Review and nothing reaches production: the tracks are testing tracks, and a Play service account that may not release to production cannot be made to.

It runs on a Mac that has the toolchain and the keys: a self-hosted GitHub Actions runner, or a terminal. The keys never leave that Mac and are in neither repository.

## In the app's repository

Two files.

**`ci/release.conf`**, the app's settings. Copy [`ci/release.conf.example`](../../ci/release.conf.example) and fill in:

| Setting | |
|---|---|
| `APP` | The name in the log |
| `PROJECT` | The app's project file, from the repository root |
| `BUNDLE_ID` | The bundle id on iOS, the package name on Android |
| `PLATFORMS` | `"ios android"`, `"ios"` or `"android"` |
| `FRAMEWORK` | `net11.0` when left out |
| `PUSH` | `none`; with [push notifications](push-notifications.md) `property` (the environment is set at build time) or `plist` (set in the archive before the export, for a profile that only allows a development archive) |
| `KEYSTORE`, `KEY_ALIAS` | Android: the upload keystore, as a path under the keys folder, and its alias |
| `KEYCHAIN_SERVICE`, `KEYCHAIN_ACCOUNT` | Android: the keychain item that holds the keystore's password |
| `PLAY_TRACKS` | The tracks a build is released on, separated by spaces: `"internal"`, `"internal alpha"` |
| `APP_FILES` | Files the build needs that git does not have, each `"path in the repository=file under the keys folder"` |

**`.github/workflows/release.yml`**, which calls the shared workflow. `v<version>` is the tag of a Spine release, the one the app's packages are from (`v` and the package version); the workflow is in every release after `v0.261209.1716`:

```yaml
name: Release

on:
  push:
    branches: ['release/**']
  workflow_dispatch:
    inputs:
      platform:
        description: Which platform to build
        type: choice
        options: [both, ios, android]
        default: both

permissions:
  contents: read

concurrency:
  group: release-${{ github.ref }}
  cancel-in-progress: false

jobs:
  release:
    uses: jonatansoderberg/Maui.Spine/.github/workflows/app-release.yml@v<version>
    with:
      platform: ${{ inputs.platform || 'both' }}
```

An app released for one platform passes `platform: ios` (or `android`) and drops the input.

| Input | Default | |
|---|---|---|
| `platform` | `both` | `both`, `ios` or `android` |
| `runs-on` | `["self-hosted", "macOS", "ARM64", "app-release"]` | The runner's labels, as a JSON array |
| `timeout-minutes` | `120` | Per platform |
| `dry-run` | `false` | Check and say what would run; build and upload nothing |
| `script-ref` | the commit of the workflow | Where `ci/app-release.sh` is taken from; only for a runner too old to say which commit the workflow is from |

The workflow checks the app out with its whole history (the version's revision is the commit count, [Versioning](versioning.md)), fetches `ci/app-release.sh` from this repository at the commit of the workflow file, so the script and the workflow are always the same version, and runs it under a lock (`~/Library/Caches/app-release.lock`), so one app builds at a time when several are released together.

## On the Mac

One file for every app released from that Mac, `~/.config/spine/release.conf`:

```bash
TEAM_ID=ABCDE12345                                  # the Apple developer team
ASC_KEY_ID=XXXXXXXXXX                               # the App Store Connect API key
ASC_ISSUER=00000000-0000-0000-0000-000000000000
ASC_KEY=$HOME/keys/AuthKey_XXXXXXXXXX.p8            # default: AuthKey_<id>.p8 in the keys folder
APP_KEYS=$HOME/keys                                 # the keys folder; default ~/Documents/AppKeys
PLAY_PUBLISHER_KEY=$HOME/keys/play-publisher.json   # the Play service account's key file
RELEASE_XCODE=/Applications/Xcode.app/Contents/Developer   # default: the selected Xcode
DOTNET_DIR=/usr/local/share/dotnet                  # default: the dotnet on the PATH
```

It names files and ids; it holds no key. An app's `ci/release.conf` is read after it and may set any of these for itself. `SPINE_RELEASE_CONF` names another file.

Also on the Mac: the .NET SDK with the `maui` workload, the Xcode that SDK asks for, `gcloud` (for the Play service account's token), `python3` and `curl`.

## By hand

From the app's repository, with a checkout of this one beside it:

```bash
../Maui.Spine/ci/app-release.sh ios --dry-run
```

```bash
../Maui.Spine/ci/app-release.sh android
```

| Argument | |
|---|---|
| `ios` or `android` | The platform |
| `--dry-run` | Checks the settings, the tools, the key files and the keychain item, prints the build command and what would be uploaded where, and lists everything a real run would stop at. Builds nothing, uploads nothing, reads no key |
| `--upload-only` | Android: uploads the AAB that is already built |

Run the dry run after writing `ci/release.conf` and after changing a key.

## Moving an app that has its own copy

| Delete or change in the app | |
|---|---|
| `ci/release.sh` | Delete: the script is `ci/app-release.sh` here |
| The `ios` and `android` jobs of `.github/workflows/release.yml` | Replace with the one `release` job above |
| `ci/release.conf` | Keep as it is. Add `FRAMEWORK` if the app is not on .NET 11 |
| The app's release notes for developers (the runner, the keys) | Keep what is the app's own; link here for the rest |

And once on the Mac: write `~/.config/spine/release.conf` with the team, the App Store Connect key id, issuer and file, the Play key file, the Xcode and the dotnet folder. The app's own copy of the script had these as defaults; the shared one has none, so that nothing of one developer's setup is in a public file.

Then run `--dry-run` for both platforms, and release one build to the internal testers before relying on it.

## What must hold

- The runner runs as the user whose login keychain has the keystore's password, in that user's session: a runner with a session of its own cannot read it.
- MSBuild's node reuse and build server are off for the build (`MSBUILDDISABLENODEREUSE=1`, `DOTNET_CLI_USE_MSBUILD_SERVER=0`): with several apps' runners on one Mac, a job that ended took the next job's MSBuild processes with it.
- The app's repository is private or its release workflow starts only from pushes by its owner: the job runs on a Mac that holds signing keys.
- The reusable workflow reads its own commit from `job.workflow_sha` and `job.workflow_repository`. A runner that does not know them fails at "Fetch the release script" with a message; pass `script-ref` there.

## See also

- [Versioning](versioning.md): the version a release gets
- [Push notifications](push-notifications.md): the push environment of a store build
- [Releasing](releasing.md): how the Spine packages are published
