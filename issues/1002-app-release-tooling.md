# Issue #1002 — Release tooling for apps: one script and a reusable workflow

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1002
**Branch:** issue/1002-app-release-tooling
**Status:** Shipped; not proven by an upload

Step A10 of `docs/plans/out-of-the-box.md` (#924).

## Plan

- Read one app's `ci/release.sh`, its workflow and the names of the settings in its `ci/release.conf` (not the values). The script is the same file in the app repositories that have it.
- Put the script in this repository as `ci/app-release.sh`, with everything that belongs to one developer moved to settings, and add a dry run.
- A reusable workflow, `.github/workflows/app-release.yml`, that an app's own workflow calls at a tag.
- A wiki page: what it does, the settings, what an app keeps and deletes.
- Upload nothing. Say in the plan and on the page that no app has switched.

## Changes

- `ci/app-release.sh`: the apps' script. Same build, export and upload commands. Changed: the app is the repository it is run in (`ci/release.conf` there), the Mac's settings come from `~/.config/spine/release.conf` (`TEAM_ID`, `ASC_KEY_ID`, `ASC_ISSUER`, `ASC_KEY`, `APP_KEYS`, `PLAY_PUBLISHER_KEY`, `RELEASE_XCODE`, `DOTNET_DIR`), the framework is a setting (`FRAMEWORK`, `net11.0` when left out), a missing setting is named in the error, and `--dry-run` checks settings, tools, key files and the keychain item and prints what would run.
- `ci/release.conf.example`: an app's settings with placeholder values, and the Mac's as a comment.
- `.github/workflows/app-release.yml`: `workflow_call` with `platform`, `runs-on`, `timeout-minutes`, `dry-run`, `script-ref`; one job per platform on the app's self-hosted runner; fetches the script from this repository at the commit of the workflow file (`job.workflow_sha`) and runs it under the lock the apps use today.
- `docs/wiki/app-release.md`, linked from the README and `releasing.md`; a row in `upgrading.md`.
- Plan: A10's status, and the whole plan brought in line with what is merged: the rows that still said "In review" are "Done", the header lists what is done, partly done, parked and still a proposal, and the verification backlog says what was never built or run (Windows, Android, the Mac).

## Decisions

Decisions to review:

- **A reusable workflow and a script in the repository, not a tool package.** The script is zsh that drives `dotnet publish`, `xcodebuild`, `altool`, `gcloud` and `curl` on a Mac, and it is the form real uploads have gone through. A .NET tool would be a rewrite that nothing has proven, and it would not replace the apps' `release.yml`, which is the other half of what they copy. A workflow called at a tag gives one version for both halves.
- **The script travels with the workflow, by commit.** The workflow fetches `ci/app-release.sh` from this repository at `job.workflow_sha`, so `@v<version>` on the `uses:` line pins both. Not tried on a runner; `script-ref` is the way out if a runner does not give the commit.
- **No defaults for anything that identifies a developer.** The app's copy had the Apple team, the App Store Connect key id and issuer, key file locations, an Xcode path and a dotnet path as defaults. Here they are settings on the Mac, in one file for all apps (`~/.config/spine/release.conf`), which each app's `release.conf` may override. An app's `release.conf` needs no change. The price: moving an app means writing that file once.
- **`--dry-run` reads no key.** It checks that the key files exist and that the keychain has the item (attributes, not the password), and it does not call Apple or Google.
- **Not in the `spine-app` template.** A new app gets no `ci/release.conf` or workflow until an upload has proven the shared ones.
- **A10 stays "In progress".** It is done when one app has released through it.

## Checked

- `zsh -n ci/app-release.sh`, and `ci/release.conf.example` sourced by zsh.
- The workflow parses as YAML with the expected inputs and jobs. No `actionlint` on this Mac, and the workflow has not run.
- Dry runs against a placeholder app (the example settings, empty stand-in files for the keys, a placeholder team and key id): iOS reports nothing missing and prints the publish command, with and without the push property; Android reports the one thing that is missing there (no such keychain item) and prints the publish command; `--upload-only` reports the missing AAB; a missing Mac setting, a missing app setting, a platform the app is not released for, a folder without `ci/release.conf` and an unknown argument each end with a message that names the problem.
- The commands of a real run were compared line by line with the app's script: the differences are the settings above, `$FRAMEWORK` in place of `net11.0`, and the dry-run branches.

Not checked, and owed before an app relies on it: a real run of either platform, the reusable workflow on a runner (`job.workflow_sha`, the fetch, the lock), an upload to TestFlight, an upload to Google Play.
