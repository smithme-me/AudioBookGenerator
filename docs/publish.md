# Publish

On Windows, this needs Visual Studio with the C++ tools, which have the linker:

```
pwsh ./publish.ps1
```

The script runs `dotnet publish` for the app and for the command line program. The result is in `artifacts/publish/AudioBookGenerator`,
with the same layout as the zip file of a release: the two native programs with their native libraries, the tools of AiTaskCli and the
folder `TTS.ServerManager`. The app needs all of them. Delete the folder first for a clean result, because a publish leaves old files
there. The script publishes for the OS that it runs on: native AOT does not build for another OS.

## Release

The workflow `.github/workflows/check.yml` runs the checks on Windows, Linux and macOS for each push to `main` and each pull request.
It makes no zip file and no release. A release starts only by hand, and runs the same checks first.

The workflow `.github/workflows/release.yml` makes one zip file for each of `win-x64`, `linux-x64` and `osx-arm64`. Each has all the
programs: `AudioBookGenerator.App`, `AudioBookGenerator.CLI`, the tools of AiTaskCli and the folder `TTS.ServerManager`.
Each also has `LICENSE.txt`, and `THIRD-PARTY-NOTICES.txt` with the licenses of the packages, which `packaging/New-Notices.ps1` writes.
The release fails for a package with a license that the script does not know.

1. Change `Version` in `src/Directory.Build.props`. It is the only place: the programs, the zip files and the tag get it from there.
2. Push the change to `main`.
3. On GitHub, open **Actions**, **Release**, and press **Run workflow**.

Without **publish**, the run only makes and tests the zip files, which are then on the page of the run. With it, the run also makes the
tag, such as `v1.2.3`, and a GitHub release, but only from `main`, after all checks pass, and for a version without a tag.

The programs have no signature, so Windows and macOS can warn about them or stop them.

## Rules

- The publish has no AOT or trim warning. The build already reports most of them (`IsAotCompatible`).
- JSON uses a source-generated `JsonSerializerContext`, such as `SettingsJsonContext`.
- Bindings are compiled: each view and each template has an `x:DataType`.
- Before you add a package, publish with it and start the app. A package that needs reflection can build well and fail at
  run time.
- `NuGetAudit` fails the build for a package with a known vulnerability. `nuget.config` uses nuget.org only.
