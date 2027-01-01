# Publish

On Windows, use a Visual Studio developer prompt, which has the linker:

```
dotnet publish src/AudioBookGenerator.App -r win-x64 -c Release
```

The result is one native `.exe` with its native libraries, the tools of AiTaskCli and the folder `TTS.ServerManager`, in
`src/AudioBookGenerator.App/bin/Release/net10.0/win-x64/publish`. The app needs all of them. Use
`linux-x64` or `osx-arm64` on those systems: native AOT does not build for another OS.

## Rules

- The publish has no AOT or trim warning. The build already reports most of them (`IsAotCompatible`).
- JSON uses a source-generated `JsonSerializerContext`, such as `SettingsJsonContext`.
- Bindings are compiled: each view and each template has an `x:DataType`.
- Before you add a package, publish with it and start the app. A package that needs reflection can build well and fail at
  run time.
- `NuGetAudit` fails the build for a package with a known vulnerability. `nuget.config` uses nuget.org only.
