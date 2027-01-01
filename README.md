# Audio Book Generator

Character profiles for books. A text model reads a book and writes a profile for each character, with the quotes that prove it;
you can also write a profile yourself. Each profile has a voice description for a speech model and a prompt for an image model.

.NET 10, Avalonia, native AOT. Windows, macOS and Linux.

## The programs that the app uses

The app does not talk to a text model or a speech model itself. It starts the programs of two other projects, which are separate
packages under the MIT license and come with the app:

| Package | For |
|---|---|
| [AiTaskCli](https://github.com/smithme-me/AiTaskCli) (`Smithme.AiTaskCli`) | Sends the questions to the text model and the lines to the speech model, and saves the API keys in the key store of the OS ([The text model](docs/user-guide.md#the-text-model)) |
| [TTS Server Manager](https://github.com/smithme-me/TTS.ServerManager) (`Smithme.TTS.ServerManager`) | Installs, starts and stops the speech servers on your computer ([The speech servers](docs/user-guide.md#the-speech-servers)) |

Keep their files beside the app: without them it cannot read a book for characters or make audio.

These programs are optional and do not come with the app:

| Program | For | Install | Without it |
|---|---|---|---|
| [Ollama](https://ollama.com) | A text model on your own computer or server. It can [share the graphics card](docs/user-guide.md#one-graphics-card-for-ollama-and-the-speech-servers) with the speech models | Yourself | Use a provider on the internet, with an API key ([The text model](docs/user-guide.md#the-text-model)) |
| [vLLM-Omni](https://github.com/vllm-project/vllm-omni) | The speech models on your own computer, with an NVIDIA graphics card, or on your own server | TTS Server Manager installs it on your computer | Use OpenRouter, with an API key ([The speech servers](docs/user-guide.md#the-speech-servers)) |
| [ffmpeg](https://ffmpeg.org) | MP3, M4A, FLAC and OPUS files, and voice samples from more types of files | Yourself ([ffmpeg](docs/user-guide.md#ffmpeg)) | The app makes WAV files, and imports only WAV files of 16 bits |

## Use

[docs/user-guide.md](docs/user-guide.md) shows the way from a book to an audiobook, with pictures, and describes each function:

1. Choose a text model and the speech servers in the settings.
2. Add books to a project: EPUB, PDF, MOBI, ODT, TXT or HTML.
3. Find the characters, correct their profiles, and give them voices.
4. Make one audio file for each chapter.

`AudioBookGenerator.CLI` cuts a book into chapter files without the app ([The command line](docs/user-guide.md#the-command-line)).

## Requirements

| Tool | Needed for |
|---|---|
| [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | The build, the tests and the publish |
| [PowerShell 7](https://learn.microsoft.com/powershell/scripting/install/installing-powershell) (`pwsh`) | `build/Check.ps1` and `publish.ps1`. The Windows PowerShell 5.1 of Windows cannot run them |
| [Git](https://git-scm.com) | `build/Check.ps1`, which reads the list of files from Git |
| The linker of the OS, as below | `publish.ps1` only, for native AOT |

- **Windows:** Visual Studio 2022 or later, or its Build Tools, with the workload "Desktop development with C++"
- **Linux:** `clang` and the zlib headers, such as `sudo apt-get install clang zlib1g-dev` on Ubuntu
- **macOS:** the Xcode Command Line Tools: `xcode-select --install`

NuGet gets all other dependencies during the build.

## Build and run

```
dotnet build AudioBookGenerator.slnx
dotnet run --project src/AudioBookGenerator.App
dotnet run --project src/AudioBookGenerator.Cli -- "book.epub"
dotnet test --solution AudioBookGenerator.slnx
dotnet format AudioBookGenerator.slnx --verify-no-changes
```

`pwsh build/Check.ps1` runs all of the checks; `-Full` also runs InspectCode, which takes some minutes
(`dotnet tool restore` installs it).

The build uses the platform project of the OS that it runs on. To build for another OS, set
`-p:AppPlatform=Windows|Mac|Linux` (`build/Platform.targets`).

### Publish

This needs the linker of the OS ([Requirements](#requirements)):

```
pwsh ./publish.ps1
```

The script publishes the app and the command line program for the OS that it runs on. Both go to
`artifacts/publish/AudioBookGenerator`; the app needs all files of that folder. Delete the folder first for a clean result.
[docs/publish.md](docs/publish.md) has the details and the release workflow.

### Coverage

```
dotnet test --solution AudioBookGenerator.slnx -- --coverage --coverage-output-format cobertura
```

## Change the code

[AGENTS.md](AGENTS.md) has the rules and links the guides.
