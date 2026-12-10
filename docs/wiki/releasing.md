# Releasing

Releases are built and published by GitHub Actions. Nothing is packed or pushed by hand, and no version is typed: the workflow takes it from the commit ([Versioning](versioning.md)). This page is about the Spine packages; an app's own builds for its testers are in [Releasing an app](app-release.md).

## Making a release

Run the `Release` workflow on `master`: Actions → Release → Run workflow, or

```bash
gh workflow run release.yml --ref master
```

The version is `VersionMajor.yyMMdd.revision`: the major from `src/Directory.Build.props`, the day of the run in UTC and the commit count of `master`, `0.261031.812`. The workflow tags the commit `v0.261031.812` when it creates the GitHub release.

A pushed tag still releases the version it names, which is how a prerelease is made: a tag with a suffix, `v0.261031.812-preview.1`, is published to nuget.org as a prerelease and marked as one on GitHub. Keep to the scheme in a tag, too, so the versions keep increasing.

The `Release` workflow (`.github/workflows/release.yml`) then:

1. Checks out the whole history (the revision is the commit count) and works out the version.
2. Builds every package project and the tests on `windows-latest` with the newest .NET 10 SDK at or above the one in `global.json` (`rollForward: latestFeature`) and that SDK's newest workload set.
3. Checks the package tables in `docs/wiki/packages.md` and the README against the project files (`python ci/package-tables.py --check`, before the build), and runs every test project under `tests/` with `ci/test-all.sh --no-build`: all but the live voice tests, which need real keys. The step's output and the run's summary have one line per project, and a project that fails is named with its failed tests; nothing is packed or published then, and the logs are kept as the `test-results` artifact.
4. Packs with `-p:Version=<version>` into `artifacts/packages/`, symbols as `.snupkg`.
5. Prints the `lib/`, `build/`, `buildTransitive/` and `native/` entries of every package, so the log shows that each MAUI package carries all four target frameworks and its build assets.
6. Signs in to nuget.org with Trusted Publishing (the `NuGet/login` action trades the job's OpenID Connect token for a short-lived API key) and pushes every `.nupkg` (and its symbols) with `--skip-duplicate`, so a rerun does not fail on packages already published. A package nuget.org refuses does not stop the ones after it: the step pushes them all, then fails with the names of those that did not go (in the log and the run's summary), and the GitHub release and the tag are not made. Rerun the failed job the same day (UTC) once the cause is gone: it publishes what is missing under the same version.
7. Creates the GitHub release and its tag, `v<version>`, with auto-generated notes from the merged pull requests and the packages attached.

The `CI` workflow runs the same build, tests and pack on every pull request and on pushes to `master`, and uploads the packages as a workflow artifact without publishing them. It is switched off at present, so run the tests before merging:

```bash
ci/test-all.sh                 # every test project, Release, one line each
ci/test-all.sh Voice Core      # only the projects whose name contains one of these
```

`ci/test-all.sh` also checks the package tables; after adding a package or changing a reference, `python3 ci/package-tables.py` rewrites them ([Packages](packages.md)). A test project is found by its folder, so a new one needs no edit to the script or to a workflow; it must be in `Spine.Packages.slnf`, which is what a release builds, and the script says so when it is not. On a machine whose first `dotnet` has no MAUI workloads, `DOTNET=/usr/local/share/dotnet/dotnet ci/test-all.sh` picks another. A test that waits for something another thread does waits for that thing (a counter, a task), with a limit of ten seconds, never for a number of milliseconds: the release runner is slower and busier than a desk.

## Why a Windows runner

It is the one runner that produces every target framework in one build. `net10.0-windows` needs Windows, while the iOS and Mac Catalyst *class libraries* compile on Windows without a paired Mac; only app bundling needs one. A pack on macOS gives a package without the Windows framework, which is right for a local check and wrong for a release.

## Accounts and trust

There is no stored key. nuget.org's **Trusted Publishing** ties the nuget.org account to this repository's release workflow: the workflow presents its OpenID Connect token, nuget.org checks it against the registered policy and answers with an API key that lives for the job. The workflow therefore asks for `id-token: write`.

| What | Where |
|---|---|
| Trusted publisher policy | nuget.org → the account's *Trusted Publishing* page. Owner `jonatansoderberg`, repository `Maui.Spine`, workflow file `release.yml`. The nuget.org user the policy belongs to is named in the workflow's `NuGet/login` step (`user: CosmoMedia`). |
| Package ownership | The first push of a package id makes that account its owner; later pushes must come from an owner. |
| GitHub release | Created with the workflow's own `GITHUB_TOKEN`; the workflow asks for `contents: write`. |

An API key from nuget.org still works for a push from the command line, but nuget.org discourages keys for automated publishing and the workflow does not use one.

## Versioning rules

- One version for all packages, `VersionMajor.yyMMdd.revision` from the release run (or the tag). `src/Directory.Build.props` sets `0.0.0-local` for builds without one, so a local package can never be mistaken for a published one.
- `0.x` while the API is moving; any release may break. From `1`, a breaking change bumps `VersionMajor` in `src/Directory.Build.props`.
- `src/Directory.Build.targets` keeps `AssemblyVersion` at `major.0.0.0` and splits the date in `FileVersion` (`0.26.1031.812`): an assembly version part stops at 65535.
- A package to try in an app before a release is a prerelease of the next version, `-p:Version=0.261031.812-dev.1`.
- Release notes are the merged pull request titles since the previous tag. Write PR titles as the line you want in the notes.
- What a release lets an app delete is in [Upgrading](upgrading.md): before the release run, give its **Next release** heading the version and add an empty one above it.

## Checking a package locally

```bash
dotnet pack Spine.Packages.slnf -c Release
python3 .github/workflows/list-packages.py artifacts/packages
```

On macOS this gives the Android, iOS and Mac Catalyst frameworks (no Windows), which is enough to check the layout: `build/`, `buildTransitive/` and `native/` next to `lib/`.

To try the packages in an app before a release, point a `nuget.config` in that app at the folder:

```xml
<configuration>
  <packageSources>
    <add key="spine-local" value="../Maui.Spine/artifacts/packages" />
  </packageSources>
</configuration>
```

and reference version `0.0.0-local`. NuGet caches that version in `~/.nuget/packages`, so after every repack clear it:

```bash
rm -rf ~/.nuget/packages/plugin.maui.spine*
```

## Trying the templates

`Plugin.Maui.Spine.Templates` is packed with the rest, and the app it creates references the other packages at the same version, so the whole set is tried together. Pack with a version of its own (a pre-release one cannot be mistaken for a release), install the template from the file, and create an app beside a `nuget.config` that names the folder:

```bash
dotnet pack Spine.Packages.slnf -c Release -p:Version=0.0.1-try -p:PackageOutputPath=/tmp/spine-try/packages/
```

```bash
dotnet new install /tmp/spine-try/packages/Plugin.Maui.Spine.Templates.0.0.1-try.nupkg
```

```bash
cd /tmp/spine-try && dotnet new spine-app -n TryApp && dotnet build TryApp -f net10.0-ios
```

with this `nuget.config` in `/tmp/spine-try`:

```xml
<configuration>
  <packageSources>
    <add key="spine-try" value="/tmp/spine-try/packages" />
  </packageSources>
</configuration>
```

Try `--tabs` and `--framework net11.0` as well, add a page with `dotnet new spine-page -n TryPage` in `TryApp/Pages`, and run the app. Afterwards `dotnet new uninstall Plugin.Maui.Spine.Templates` and remove the version from `~/.nuget/packages/plugin.maui.spine*`.

What the template package must keep true:

- `templates/spine-app/MyApp.csproj` names Spine as `SPINE_VERSION` and .NET MAUI as `MAUI_VERSION`. The pack writes a copy with the version being packed and the `Microsoft.Maui.Controls` version of `Directory.Packages.props`, and packs the copy. A workload older than that MAUI version would otherwise fail the app's restore with NU1605.
- No C# `#if` in the template's sources other than `#if (Tabs)`: the template engine reads every `#if` as its own.
- A file added under `templates/spine-app/Pages` is compiled by the Showcase and must be listed in [The reference app](reference-app.md); the test `ReferenceAppDocsTests` says so when it is not.

## What must hold for the packages to work

Three things differ between a `ProjectReference` and a package, and each is covered in the repository:

- NuGet imports only `build/<PackageId>.targets`, so each targets file is named after its package.
- A `.nupkg` carries no Unix permissions, so the targets run the build scripts through `bash` rather than executing them directly.
- `.gitattributes` forces LF on `.sh` and `.swift` files; a CRLF checkout on the Windows runner would otherwise be packed and break `bash` on the consumer's Mac.

Each package's icon is a 256×256 PNG in `assets/icons/`, named in the project's `SpineIcon` property and packed by `src/Directory.Build.targets`; `assets/spine-logo.png` is the project logo for the README.

## Troubleshooting

| Symptom | Cause |
|---|---|
| Release workflow fails at `NuGet login` | No trusted publisher policy on nuget.org matches this repository and workflow file, or the nuget.org user in the step is wrong. |
| Release workflow fails at `dotnet nuget push` with 403 | The package id is owned by another nuget.org account. |
| A package on nuget.org lacks `net10.0-windows` | It was packed on a Mac. Only the workflow publishes. |
| An app cannot restore the new version for a while after the release (`NU1102`, nearest version the previous one) | nuget.org validates and indexes each package on its own: in 0.1.40 most were listed within minutes of the push, `Plugin.Maui.Spine.Widgets` and `.Controls.Rows` about 20 minutes later. Wait until `https://api.nuget.org/v3-flatcontainer/<id>/index.json` lists the version for every package the app uses, then `dotnet restore --no-http-cache`, since NuGet keeps the old version list in its HTTP cache for a while. |
| The consumer's iOS build says `_SpineWriteEntitlements` does not exist | The app references `Plugin.Maui.Spine.Widgets` or `.PushNotifications` through a `ProjectReference` without importing `Plugin.Maui.Spine.Common.targets`; a `PackageReference` imports it. |
| `Permission denied` on `spine-widgets-build.sh` | A targets file that runs the script directly instead of through `bash`. |
