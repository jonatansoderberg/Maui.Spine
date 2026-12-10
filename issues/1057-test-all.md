# Issue #1057 — Every test project runs before a release (F9)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1057
**Branch:** issue/1057-test-all
**Status:** Completed

## Plan

Step F9 of `docs/plans/out-of-the-box.md`. The release workflow ran one of 22 test projects and the CI workflow (which
is off) listed six by hand. Decided: tests only, tools stay on the same release train.

- One script, `ci/test-all.sh`, finds the test projects by their folder, runs each, names the ones that fail and prints
  a table. Both workflows call it; builders run it before merging.
- The release runner is Windows and shared, so tests that assume a Mac or a quiet machine are found before they stop
  a release: a clone checked out with CRLF line endings and run under UTC and `en-US`, and every project run again
  with three busy loops per core.

## Changes

- **`ci/test-all.sh`**: every `tests/*/*.csproj` but `Plugin.Maui.Spine.Voice.LiveTests` (real keys), one after the
  other, each with its own log and `.trx` under `artifacts/test-results/`. Prints one line per project (result,
  passed, failed, skipped, time) and the totals, and for a project that did not pass its failed tests and the end of
  its log. `passed`, `FAILED` (tests failed) and `BROKEN` (the build or the test host) are told apart. On GitHub it
  also writes an `::error` per failing project and the table to the run's summary. `--no-build`, `-c`, `--list`, and
  names to run a few (`ci/test-all.sh Voice Core`). `DOTNET` picks the dotnet. It stops before running anything when a
  test project is missing from `Spine.Packages.slnf`, since a release builds that filter and tests without building.
- **`release.yml`**: `bash ci/test-all.sh --no-build` in place of the one `dotnet test` line, before pack and push, and
  the logs kept as an artifact when the step fails. **`ci.yml`**: the same two steps in place of its six lines (the
  workflow stays disabled).
- **`Spine.Packages.slnf`**: `Plugin.Maui.Spine.Registration.Tests` added; it was the one test project outside it.
- **A bug in `Plugin.Maui.Spine.Images`**, found by the busy-machine run: a download that ended before the cache had
  stored its task could not remove itself, and stayed as the answer to every later load of that picture, a failure
  included (two tests then saw one request where two were expected). `ImageFileCache.GetAsync` now removes a
  finished entry it finds, and a load that did not start it asks again.
- **Tests made robust** (six failed in the busy-machine run, three busy loops per core; after the changes Voice passed twelve such runs in a row, Images six and Server.Authentication four):
  - Voice: `ScriptedSocket.Handled()` waits until the session has handled every pushed event (its loop asks for the
    next event only after the one before, so one more receive than pushes means none is left). Three tests moved the
    clock, rendered audio or ended the session while events were still queued: `The_answer_plays_per_item…`,
    `A_goodbye_said_with_the_hang_up…` and `What_the_provider_reported_goes_to_the_server…` (which waited 100 ms).
    `A_conversation_kept_warm_parks_the_link…` read what the session had sent before its send loop had sent it,
    and now waits for the event.
  - Server.Authentication: the test host's `Email` waits for the emails the server is still sending in the
    background, so a test reads the code of the answer it just got (`A_new_email_with_the_password…` read the one
    before and got 400).
  - Avatar.Core: the classifier's cost per frame is the fastest of up to five passes, not one pass.
  - Polling helpers that gave up after two or three seconds wait ten (Voice, Core, AI, Server.AI): they return as soon
    as the condition holds, so a passing run is no slower.
- `docs/wiki/releasing.md`: the release's test step and the script; the plan's F9 row and decision.

## Decisions

- **A script, not a solution filter.** `dotnet test` on a filter runs everything in one go and a failure is one
  line among two thousand; the script gives one row per project and the log of the one that failed, and it is the
  same command on a Mac and on the runner. The exclusion list is one array at its top.
- **No test is skipped in the release run.** Every flaky test found could be made robust, so there is no
  release-only filter. If one turns up, the place for it is a trait the script filters out with `--no-build`, with
  the reason beside the trait.
- **The image cache fix is in this pull request** because it is what made two "flaky" tests fail: the test was
  right.
- **Not judged for Windows** (nothing here can run it): open file handles when three test classes delete their
  temporary folder (`ImageFileCacheTests`, `PictureTests`, `AvatarToolTests`), which Windows refuses and macOS
  allows; text the libraries build with `Environment.NewLine`; the native SkiaSharp and font fallback behind the
  rendering tests; IANA time zone ids, which need ICU on the runner (they passed there in September for Core and
  Controls). What was checked: all 22 projects pass from a clone checked out with CRLF line endings, under
  `TZ=UTC` and `LC_ALL=en_US.UTF-8`; six of them ran on the Windows runner until September and the server tests in
  every release since.

## Verification

`DOTNET=/usr/local/share/dotnet/dotnet ci/test-all.sh` on the Mac (Release):

```
Project                      Result   Passed  Failed  Skipped   Time
AI.Tests                     passed       53       0        0     4s
Authentication.Tests         passed       77       0        0     6s
BackgroundTasks.Tests        passed       20       0        0     1s
Barcodes.Tests               passed       35       0        0     2s
Biometrics.Tests             passed       19       0        0     1s
Controls.Avatar.Core.Tests   passed      328       0        0    25s
Controls.Tests               passed      187       0        0     2s
Core.Tests                   passed      296       0        0     1s
Images.Tests                 passed       33       0        0     2s
Layouts.Tests                passed       69       0        0     4s
Purchases.Tests              passed       32       0        0     1s
PushNotifications.Tests      passed       21       0        0     1s
Registration.Tests           passed        3       0        0     1s
Server.AI.Assets.Tests       passed       29       0        3     2s
Server.AI.Tests              passed      175       0        5     8s
Server.Authentication.Tests  passed      137       0       13    10s
Server.Messaging.Tests       passed       45       0       15     2s
Server.Purchases.Tests       passed       14       0        0     3s
Server.Tests                 passed      318       0       12     1s
Speech.Tests                 passed       10       0        0     2s
Svg.Tests                    passed       38       0        0     1s
Voice.Tests                  passed      126       0        0     3s
22 projects                             2065       0       48
```

A test made to fail on purpose gave `Speech.Tests  FAILED  9  1`, the failed test's name and message above the table,
`error: 1 of 2 test projects did not pass: Plugin.Maui.Spine.Speech.Tests` and exit code 1. With a dotnet that lacks the
workloads seven projects were `BROKEN` and named the same way. The workflows themselves were not run: `ci.yml` is
disabled and the release workflow publishes, so its first run of this step is the next release.
