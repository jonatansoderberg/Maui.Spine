# Plugin.Maui.Spine.Versioning

The version of a .NET MAUI app, set by the build so nobody types one:

```
major.yyMMdd.revision (build id)
0.261031.412 (437245)
```

| Part | What it is |
|---|---|
| `major` | `VersionMajor`, the one part bumped by hand. `0` when not set |
| `yyMMdd` | The day of the build |
| `revision` | The commit count of `HEAD` (`git rev-list --count HEAD`) |
| `build id` | Minutes since 1 January 2026 UTC: new for every build, and it gives the build time back |

Needs no other Spine package.

## Install

```bash
dotnet add package Plugin.Maui.Spine.Versioning
```

Reference it from the app project, and take `ApplicationDisplayVersion`, `ApplicationVersion`, `Version`,
`AssemblyVersion`, `FileVersion` and `InformationalVersion` out of the project file: a value the project sets
itself wins over the package's. There is nothing to register.

```xml
<PropertyGroup>
	<VersionMajor>1</VersionMajor>   <!-- when the first real release is out; 0 until then -->
</PropertyGroup>
```

The build then sets `ApplicationDisplayVersion` (`CFBundleShortVersionString`, Android's `versionName`) to
`major.yyMMdd.revision`, `ApplicationVersion` (`CFBundleVersion`, `versionCode`) to the build id, and the assembly's
versions to match. Pin a part on the command line: `-p:BuildId=437245`, `-p:VersionRevision=412`,
`-p:VersionDate=261031`.

## In the app

```csharp
using Plugin.Maui.Spine.Versioning;

SpineAppInfo.Version            // "0.261031.412 (437245)"
SpineAppInfo.BuildDate          // 31 October 2026 13:05, local time (null when the build number is no build id)
SpineAppInfo.BuildDateText()    // "31 Oct 2026", in the current culture or the one passed in
```

## Good to know

- The revision is the commit count, so a CI checkout needs the whole history (`fetch-depth: 0`); without git it is `0`.
- An app that copied `Version.props` from the Maui.Spine repository deletes the file and its `<Import>`; the package
  carries the same file.
- The package versions the project that references it. A solution whose class libraries should carry the app's
  version references it from those as well.

[Versioning](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/versioning.md) has the reasoning,
the Windows notes and the gotchas.
