# Issue #1063 — Release: a package nuget.org refuses does not stop the ones after it

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1063
**Branch:** issue/1063-release-push-continues
**Status:** Completed

## Plan

The release workflow's steps run in `bash -eo pipefail`, so the first `dotnet nuget push` that fails ends the push loop: the packages after it in the alphabet stay unpublished and the log names one package. The release after 0.261209.1836 is the first with two new package ids (`Plugin.Maui.Spine.Settings`, `Plugin.Maui.Spine.Server.AzureFunctions`), which is where a refusal is most likely.

- Collect the failures in the loop, push every package, fail at the end with the list.
- Say so in `docs/wiki/releasing.md`.

## Changes

- `.github/workflows/release.yml`: the push loop keeps going after a failed push and collects the file names; with any, the step writes them to the run's summary, prints one `::error::` line and exits 1.
- `docs/wiki/releasing.md`: step 6 says what a refused package does and how to finish the version.

## Decisions

- The step still fails, so the GitHub release and the tag are not made for a version that is not whole on nuget.org. A rerun of the job the same UTC day gets the same version (the date is read at run time) and `--skip-duplicate` passes over what is there.
- Checked with a stand-in `dotnet` that refuses one of three packages, under `bash --noprofile --norc -eo pipefail` as Actions runs it: the other two are pushed, the step names the refused one and exits 1; with none refused it exits 0.
- Checked before the release, nothing to change: all 53 projects under `src/` are in `Spine.Packages.slnf`, the 52 packable ones each have a README and a description, and the two new packages are in the package tables (`ci/package-tables.py --check` passes).
